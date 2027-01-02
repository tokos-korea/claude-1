using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>적의 공통 흐름: 등장 → 이동 → 예고 → 공격 → 빈틈. 종류별 차이는 하위 클래스가 채운다.</summary>
    public abstract class Enemy
    {
        protected enum Phase { Spawn, Move, Windup, Strike, Recover, Stagger, Dead }

        private static readonly Color IceColor = new Color(0.55f, 0.85f, 1);
        private static readonly Color IceFlash = new Color(0.5f, 1.15f, 1.9f);

        public readonly EnemyDefinition Data;
        protected readonly CharacterModel Model;
        protected Phase State = Phase.Spawn;
        protected float Timer;
        protected float Cooldown;
        protected Vector3 Velocity;
        /// <summary>이번 공격이 닿는 자리. 예고로 보여 준 모양과 같다.</summary>
        protected readonly List<AttackShape> Danger = new List<AttackShape>();
        protected bool Struck;
        protected float Clock;
        protected float Lift;
        private Vector3 _knock;
        private float _flash;
        private float _squash;
        private float _dissolve;
        private float _orbit;
        private readonly List<Telegraph> _warnings = new List<Telegraph>();
        private int _repeatsLeft;
        private float _frozen;
        private float _burning;
        private float _burnDamage;
        private float _burnTimer;

        public Health Health { get; }
        public EnemyKind Kind => Data.kind;
        public string Name => Data.displayName;
        public Vector3 Position { get; protected set; }
        public Vector3 Facing { get; protected set; } = Vector3.back;
        public float Radius => Data.radius;
        public Vector3 Center => Position + Vector3.up * (Model.Height * 0.5f + Lift);
        public bool Attacking => State == Phase.Windup || State == Phase.Strike;
        public virtual bool Targetable => State != Phase.Spawn && State != Phase.Dead;
        public bool Finished { get; private set; }
        public virtual bool UsesAttackTurn => true;
        public bool Frozen => _frozen > 0;
        public bool Burning => _burning > 0;
        protected static int Threat => Game.Director.Threat;
        /// <summary>지금 공격의 예고 시간. 이어지는 공격은 더 짧다.</summary>
        protected float WindupTime { get; private set; }

        protected Color Tint => new Color(Mathf.Min(1, Data.rim.r), Mathf.Min(1, Data.rim.g), Mathf.Min(1, Data.rim.b), 1);

        protected Enemy(EnemyDefinition data, Vector3 position, Transform parent)
        {
            Data = data;
            Health = new Health(data.health * (Game.Config.IsBoss(data.kind) ? 1 : Game.Director.EnemyHealth));
            Model = ModelFactory.Create(data, parent, Game.Config.toon);
            Position = position;
            Facing = CombatMath.FlatDirection(Game.Player.Position - position, Vector3.back);
            Timer = data.spawnTime;
            Cooldown = data.cooldown * Random.Range(0.2f, 0.8f);
            Clock = Random.value * 10;
            _orbit = Random.value < 0.5f ? -1 : 1;
            Model.SetDissolve(1.1f);
            Pose(0);
            Game.Fx.Spawn(position, Tint, data.modelScale);
            Game.Audio.Play(Sfx.Spawn, 0.55f, 0.15f);
        }

        public void Tick(float dt)
        {
            Clock += dt;
            _flash = Mathf.MoveTowards(_flash, 0, Game.Feel.flashDecay * dt);
            _squash = Mathf.Lerp(_squash, 0, 1 - Mathf.Exp(-11 * dt));
            _knock = Vector3.Lerp(_knock, Vector3.zero, 1 - Mathf.Exp(-7.5f * dt));

            if (State == Phase.Dead)
            {
                _dissolve += dt / DeathTime;
                Model.SetDissolve(Mathf.Clamp01(_dissolve) * 1.1f);
                Position += _knock * dt;
                Pose(dt);
                if (_dissolve >= 1) Finished = true;
                return;
            }

            if (_burning > 0) Burn(dt);
            if (State == Phase.Dead) return;
            if (_frozen > 0 && State != Phase.Spawn)
            {
                _frozen -= dt;
                if (Random.value < dt * 9) Game.Fx.Trail(Center + Random.insideUnitSphere * Radius, IceColor, 0.35f, 0.3f);
                Velocity = Vector3.zero;
                Position = Game.Arena.Resolve(Position + _knock * dt, Data.radius);
                Pose(0);
                return;
            }

            Timer -= dt;
            if (State == Phase.Spawn)
            {
                Model.SetDissolve(Mathf.Clamp01(Timer / Data.spawnTime) * 1.1f);
                if (Timer <= 0)
                {
                    State = Phase.Move;
                    Model.SetDissolve(0);
                    OnSpawned();
                }
            }
            else Think(dt);

            Position = Game.Arena.Resolve(Position + (Velocity + _knock) * dt, Data.radius);
            Pose(dt);
        }

        protected virtual float DeathTime => Game.Feel.dissolveTime;
        protected virtual void OnSpawned() { }

        protected virtual void Think(float dt)
        {
            Vector3 to = CombatMath.Flat(Game.Player.Position - Position);
            float distance = to.magnitude;
            switch (State)
            {
                case Phase.Move:
                    Cooldown -= dt;
                    Turn(to, 9, dt);
                    Velocity = Vector3.MoveTowards(Velocity, Steer(to, distance), 26 * dt);
                    if (Cooldown > 0 || distance >= Data.attackRange || !Game.Player.Alive || !Game.Horde.TryTakeTurn(this)) break;
                    _repeatsLeft = Data.Repeats(Threat) - 1;
                    BeginWindup(to, Data.windup);
                    break;
                case Phase.Windup:
                    Velocity = Vector3.MoveTowards(Velocity, Vector3.zero, 40 * dt);
                    if (Timer <= 0)
                    {
                        State = Phase.Strike;
                        Timer = Data.strike;
                        Struck = false;
                        _warnings.Clear();
                        StrikeStart();
                    }
                    break;
                case Phase.Strike:
                    StrikeTick(dt);
                    if (Timer > 0 || State != Phase.Strike) break;
                    if (_repeatsLeft > 0 && Game.Player.Alive)
                    {
                        _repeatsLeft--;
                        BeginWindup(to, Data.repeatWindup);
                        break;
                    }
                    State = Phase.Recover;
                    Timer = Data.recover;
                    Velocity *= 0.2f;
                    break;
                case Phase.Recover:
                case Phase.Stagger:
                    Velocity = Vector3.MoveTowards(Velocity, Vector3.zero, 34 * dt);
                    if (Timer > 0) break;
                    if (State == Phase.Recover) Cooldown = Data.cooldown / Game.Director.AttackRate * Random.Range(0.8f, 1.25f);
                    State = Phase.Move;
                    break;
            }
        }

        private void BeginWindup(Vector3 to, float duration)
        {
            State = Phase.Windup;
            Timer = WindupTime = duration;
            Danger.Clear();
            _warnings.Clear();
            Facing = CombatMath.FlatDirection(to, Facing);
            WindupStart();
        }

        protected void Warn(Telegraph warning)
        {
            _warnings.Add(warning);
            Danger.Add(warning.Shape);
        }

        /// <summary>돌진이 지나갈 자리 전체를 예고한다. 끝에서 몸이 닿는 거리까지 포함한다.</summary>
        protected void WarnDash()
        {
            float half = Data.attackRadius;
            Warn(Game.Telegraphs.Line(Position - Facing * half, Facing, Data.dashSpeed * Data.strike + half * 2, half, WindupTime));
        }

        /// <summary>예고한 자리 안에 플레이어가 있으면 때린다.</summary>
        protected virtual bool HurtInDanger()
        {
            PlayerController player = Game.Player;
            foreach (AttackShape shape in Danger)
                if (shape.Contains(player.Position, player.HurtRadius))
                    return player.TryHurt(shape.Kind == ShapeKind.Line ? shape.Direction : CombatMath.FlatDirection(player.Position - shape.Origin, Facing), false, this);
            return false;
        }

        /// <summary>돌진 중 몸에 닿았고, 예고한 자리 안일 때만 때린다.</summary>
        protected void HurtByDash(float reach)
        {
            if (Struck) return;
            if (CombatMath.Flat(Game.Player.Position - Position).magnitude < reach + Game.Player.HurtRadius) Struck = HurtInDanger();
        }

        protected virtual void WindupStart() { }
        protected virtual void StrikeStart() { }
        protected virtual void StrikeTick(float dt) { }
        protected abstract void AnimateParts(float dt);

        protected virtual Vector3 Steer(Vector3 to, float distance)
        {
            Vector3 toward = distance > 0.01f ? to / distance : Vector3.zero;
            Vector3 around = Vector3.Cross(Vector3.up, toward) * _orbit;
            float hold = Data.attackRange * 0.72f;
            Vector3 wish = distance > hold ? toward + around * 0.22f : around * 0.6f - toward * 0.25f;
            return (wish + Separation()) * Data.moveSpeed;
        }

        protected Vector3 Separation()
        {
            Vector3 push = Vector3.zero;
            for (int i = 0; i < Game.Enemies.Count; i++)
            {
                Enemy other = Game.Enemies[i];
                if (other == this) continue;
                Vector3 away = CombatMath.Flat(Position - other.Position);
                float min = Radius + other.Radius + 0.55f;
                float distance = away.magnitude;
                if (distance < min && distance > 0.001f) push += away / distance * (1 - distance / min) * 2.2f;
            }
            return push;
        }

        protected void Turn(Vector3 to, float speed, float dt)
        {
            if (to.sqrMagnitude < 0.001f) return;
            Facing = Vector3.Slerp(Facing, to.normalized, 1 - Mathf.Exp(-speed * dt)).normalized;
        }

        /// <returns>막히지 않고 피해가 들어갔으면 true.</returns>
        public virtual bool TakeHit(Hit hit)
        {
            if (!Targetable) return false;
            float dealt = Health.Damage(hit.Damage);
            if (!hit.Light) Game.Run.RegisterHit();
            _flash = hit.Light ? Mathf.Max(_flash, 0.6f) : 1;
            _squash = Game.Feel.hitSquash * (hit.Heavy ? 1.3f : hit.Light ? 0.4f : 1);
            if (hit.Knockback > 0) _knock = hit.Direction * (hit.Knockback * (1 - Data.knockbackResist));
            Vector3 point = Center - hit.Direction * Radius * 0.5f;
            if (!Health.Dead && Game.Magic.Execute.Finish(this)) Health.Damage(Health.Current);
            if (!hit.Light) Game.Fx.Hit(point, hit.Direction, Tint, hit.Heavy, Health.Dead);
            else if (!Health.Dead || !Game.Fx.Lean) Game.Fx.Sparkle(point, Tint, 4);
            Game.Ui.Numbers.Damage(Center + Vector3.up * 0.7f, dealt, hit.Heavy);

            if (Health.Dead)
            {
                Die(hit.Direction, hit.Light);
                return true;
            }
            if (hit.Light || Data.stagger <= 0 || State == Phase.Strike) return true;
            Stagger(Data.stagger * (hit.Heavy ? 1.5f : 1));
            return true;
        }

        /// <summary>피해 없이 움찔한다.</summary>
        protected void Flinch()
        {
            _flash = 1;
            _squash = Game.Feel.hitSquash * 1.3f;
        }

        protected void Stagger(float seconds)
        {
            CancelWarning();
            State = Phase.Stagger;
            Timer = seconds;
        }

        /// <summary>얼리면 하던 공격이 취소된다. 보스는 얼지 않는다.</summary>
        public virtual void Freeze(float seconds)
        {
            if (!Targetable) return;
            _frozen = Mathf.Max(_frozen, seconds);
            CancelWarning();
            Lift = 0;
            State = Phase.Move;
            Cooldown = Data.cooldown / Game.Director.AttackRate * Random.Range(0.6f, 1f);
        }

        public void Thaw() => _frozen = 0;

        public void Ignite(float damagePerSecond, float seconds)
        {
            if (!Targetable) return;
            if (_burning <= 0) _burnTimer = Game.Config.magic.burnTick;
            _burning = Mathf.Max(_burning, seconds);
            _burnDamage = Mathf.Max(_burnDamage, damagePerSecond);
        }

        private void Burn(float dt)
        {
            _burning -= dt;
            _burnTimer -= dt;
            if (Random.value < dt * 16) Game.Fx.Flame(Center + Vector3.down * 0.3f + Random.insideUnitSphere * Radius * 0.7f, 0.75f);
            if (_burnTimer > 0) return;
            _burnTimer += Game.Config.magic.burnTick;
            TakeHit(Hit.Touch(_burnDamage * Game.Config.magic.burnTick, Vector3.zero));
        }

        /// <summary>소용돌이에 끌려간다. 무거운 적은 덜 끌린다.</summary>
        public void Pull(Vector3 center, float speed, float dt)
        {
            if (!Targetable || State == Phase.Strike) return;
            Vector3 to = CombatMath.Flat(center - Position);
            Position += Vector3.ClampMagnitude(to, speed * (1 - Data.knockbackResist) * dt);
        }

        protected void CancelWarning()
        {
            foreach (Telegraph warning in _warnings) warning.Cancel();
            _warnings.Clear();
            Danger.Clear();
            _repeatsLeft = 0;
        }

        protected virtual void Die(Vector3 direction, bool quiet)
        {
            CancelWarning();
            State = Phase.Dead;
            Velocity = Vector3.zero;
            _knock *= 1.25f;
            _dissolve = 0;
            Game.Fx.Death(Center, direction, Tint, Data.modelScale);
            Game.Player.GainLight(Data.light);
            if (!quiet) Game.Time.HitStop(Game.Feel.killHitStop, Game.Feel.hitStopScale);
            Game.Camera.Shake(Game.Feel.killShake * (quiet ? 0.4f : 1));
            Game.Audio.Play(Sfx.Death, 0.9f, 0.14f);
            Game.Run.RegisterKill(Data.score);
            Game.Magic.OnKill(this);
            Game.Director.OnEnemyKilled(this);
        }

        /// <summary>장을 다시 시작할 때 점수 없이 치운다.</summary>
        public void Remove()
        {
            CancelWarning();
            Finished = true;
        }

        private void Pose(float dt)
        {
            Transform root = Model.Root;
            float rise = State == Phase.Spawn ? -Mathf.Clamp01(Timer / Data.spawnTime) * Model.Height * 0.7f : 0;
            Vector3 jitter = _flash > 0.3f ? new Vector3(Mathf.Sin(Clock * 90), 0, Mathf.Cos(Clock * 77)) * (0.06f * _flash) : Vector3.zero;
            root.position = Position + Vector3.up * (rise + Lift) + jitter;
            root.rotation = Quaternion.LookRotation(Facing);
            float s = Data.modelScale;
            root.localScale = new Vector3(s * (1 + _squash * 0.6f), s * (1 - _squash * 0.7f), s * (1 + _squash * 0.6f));
            bool ice = _frozen > 0 && State != Phase.Dead;
            Model.SetFlash(ice ? Mathf.Max(0.75f, _flash * _flash) : _flash * _flash, ice && _flash < 0.5f ? IceFlash : (Color?)null);
            AnimateParts(dt);
        }

        public void Destroy() => Model.Destroy();
    }
}
