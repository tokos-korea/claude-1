using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>
    /// 보스. 공격 순서와 수치는 BossStats에서 읽는다. 각 공격을 "기다릴 시간"을 돌려주는 순서로 적고, 매 프레임 이어서 실행한다.
    /// </summary>
    public sealed partial class BossEnemy : Enemy
    {
        private enum Pose { Rest, Raise, Slam, Aim, Thrust, Cast, Reel }

        private readonly BossStats _stats;
        private readonly Color _color;
        private IEnumerator<float> _script;
        private float _wait;
        private bool _tracking = true;
        private bool _dashing;
        private Pose _pose;
        private int _pattern;
        private float _spin;
        private bool _phaseTwo;
        private bool _shielded = true;
        private float _dashTrail;
        private float _pressure;
        /// <summary>안전한 자리가 하나뿐인 공격 중에는 발밑 폭발을 멈춘다.</summary>
        private bool _calm;
        /// <summary>점프, 순간이동, 가운데로 날아가는 중. 피할 틈이 없으므로 몸에 닿아도 괜찮다.</summary>
        private bool _passing;
        private float _touchWait;
        /// <summary>플레이어가 회피로 몸에 들어왔다. 빠져나갈 때까지 닿아도 괜찮다.</summary>
        private bool _slipped;

        /// <summary>몸으로 직접 때리는 순간. 이때 패링당하면 휘청인다.</summary>
        private bool _striking;

        public bool PhaseTwo => _phaseTwo;
        /// <summary>패링당해 휘청이는 중.</summary>
        public bool Reeling => _pose == Pose.Reel;
        public BossStats Stats => _stats;
        /// <summary>지금 쓰는 공격.</summary>
        public BossPattern Pattern { get; private set; }
        public override bool Targetable => base.Targetable && !_shielded;
        public override bool UsesAttackTurn => false;
        protected override float DeathTime => _stats.deathTime;
        /// <summary>몸에 닿았다고 보는 거리.</summary>
        public float TouchReach => Radius * _stats.touchScale;
        /// <summary>지금 몸에 닿으면 다친다.</summary>
        public bool TouchHurts => Targetable && _touchWait <= 0 && _stats.touchScale > 0;
        private float Pace => _phaseTwo ? _stats.phaseTwoSpeed : 1;

        public BossEnemy(EnemyDefinition data, Vector3 position, Transform parent) : base(data, position, parent)
        {
            _stats = Game.Config.Boss(data.kind);
            _color = Tint;
        }

        public void Awaken() => _shielded = false;

        public bool Touches(Vector3 point, float radius) => CombatMath.Flat(point - Position).magnitude < TouchReach + radius;

        private void Touch(float dt)
        {
            PlayerController player = Game.Player;
            bool touching = Touches(player.Position, player.HurtRadius);
            _slipped = touching && (_slipped || player.Dodging);
            if (_shielded || _dashing || _passing)
            {
                _touchWait = _stats.touchGrace;
                return;
            }
            _touchWait -= dt;
            if (TouchHurts && touching && !_slipped)
                player.TryHurt(CombatMath.FlatDirection(player.Position - Position, Facing), true);
        }

        protected override bool HurtInDanger()
        {
            _striking = true;
            bool hit = base.HurtInDanger();
            _striking = false;
            return hit;
        }

        /// <summary>
        /// 플레이어가 공격을 튕겨냈다. 몸으로 때린 것이면 휘청이며 다음 행동이 늦어진다.
        /// 멀리서 온 공격은 이미 그려 둔 예고와 어긋나지 않게 순서를 그대로 둔다.
        /// </summary>
        public void OnParried(float stagger)
        {
            Flinch();
            if (!_striking) return;
            _dashing = false;
            Velocity = Vector3.zero;
            _pose = Pose.Reel;
            _wait += stagger * Pace;
        }

        protected override void Think(float dt)
        {
            Touch(dt);
            if (_shielded && !_phaseTwo) return;
            Vector3 to = CombatMath.Flat(Game.Player.Position - Position);
            if (_tracking) Turn(to, 7, dt);
            if (_dashing) DashTick(dt);
            Press(dt);

            _wait -= dt * Pace;
            while (_wait <= 0)
            {
                if (_script == null || !_script.MoveNext()) _script = NextPattern();
                else _wait += Mathf.Max(0.001f, _script.Current);
            }
        }

        private IEnumerator<float> NextPattern()
        {
            _pose = Pose.Rest;
            _tracking = true;
            _dashing = false;
            _calm = false;
            _passing = false;
            BossPattern[] order = _phaseTwo ? _stats.phaseTwo : _stats.phaseOne;
            Pattern = order[_pattern++ % order.Length];
            return Pattern switch
            {
                BossPattern.Leap => Leap(),
                BossPattern.Charges => Charges(),
                BossPattern.Volleys => Volleys(),
                BossPattern.Rings => Rings(),
                BossPattern.Beams => Beams(),
                BossPattern.Rain => Rain(),
                BossPattern.Cracks => Cracks(),
                BossPattern.Spiral => Spiral(),
                BossPattern.Boomerang => Boomerang(),
                BossPattern.Curtain => Curtain(),
                BossPattern.SafeLight => SafeLight(),
                BossPattern.Blink => Blink(),
                BossPattern.Chase => Chase(),
                BossPattern.Pinwheel => Pinwheel(),
                BossPattern.Checker => Checker(),
                _ => Summon()
            };
        }

        private IEnumerator<float> Rest()
        {
            _pose = Pose.Rest;
            _tracking = true;
            float left = _stats.restAfterPattern;
            while (left > 0)
            {
                Vector3 to = CombatMath.Flat(Game.Player.Position - Position);
                Velocity = to.magnitude > 3.4f ? to.normalized * Data.moveSpeed : Vector3.zero;
                left -= 0.1f;
                yield return 0.1f;
            }
            Velocity = Vector3.zero;
        }

        private IEnumerator<float> Leap()
        {
            int leaps = _stats.leaps + (_phaseTwo ? 1 : 0);
            for (int n = 0; n < leaps; n++)
            {
                Vector3 start = Position;
                Vector3 to = CombatMath.Flat(Game.Player.Position - Position);
                Vector3 landing = Game.Arena.Resolve(Position + Vector3.ClampMagnitude(to, _stats.slamRange + 3), Radius);
                float duration = _stats.slamWindup;
                Danger.Clear();
                Warn(Game.Telegraphs.Circle(landing, _stats.slamRadius, duration / Pace));
                Game.Audio.Play(Sfx.Warn, 0.9f);
                _pose = Pose.Raise;
                _tracking = false;
                _passing = true;
                const int steps = 60;
                for (int i = 1; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.25f, 0.92f, t));
                    Position = Vector3.Lerp(start, landing, travel);
                    Lift = Mathf.Sin(Mathf.Clamp01(Mathf.InverseLerp(0.15f, 1, t)) * Mathf.PI) * 3.6f;
                    yield return duration / steps;
                }
                Lift = 0;
                _passing = false;
                _pose = Pose.Slam;
                HurtInDanger();
                Game.Fx.Slam(landing, _stats.slamRadius, _color);
                Game.Camera.Shake(Mathf.Min(1, Game.Feel.slamShake * 1.3f));
                Game.Screen.Pulse(0.7f);
                Game.Audio.Play(Sfx.Slam);
                if (_phaseTwo)
                    for (int i = 0; i < _stats.eruptions; i++)
                    {
                        Game.Hazards.Add(Game.Telegraphs.Circle(Game.Player.Position, _stats.eruptionRadius, _stats.eruptionDelay), HazardStyle.Slam, _color, this);
                        yield return _stats.eruptionInterval * Pace;
                    }
                yield return n == leaps - 1 ? _stats.slamRecover : 0.3f;
            }
            IEnumerator<float> rest = Rest();
            while (rest.MoveNext()) yield return rest.Current;
        }

        private IEnumerator<float> Charges()
        {
            int count = _stats.chargeCount + (_phaseTwo ? 1 : 0);
            for (int i = 0; i < count; i++)
            {
                _pose = Pose.Aim;
                _tracking = true;
                yield return 0.24f;
                _tracking = false;
                Facing = CombatMath.FlatDirection(Game.Player.Position - Position, Facing);
                Danger.Clear();
                Warn(Game.Telegraphs.Line(Position - Facing * _stats.chargeWidth, Facing, _stats.chargeLength + _stats.chargeWidth * 2, _stats.chargeWidth, _stats.chargeWindup / Pace));
                Game.Audio.Play(Sfx.Warn, 0.7f, 0.08f);
                yield return _stats.chargeWindup;
                _pose = Pose.Thrust;
                _dashing = true;
                Struck = false;
                Game.Audio.Play(Sfx.EnemyDash);
                Game.Camera.Shake(0.3f);
                Game.Fx.Swing(Position + Vector3.up * 1.2f, Facing, 200, 4, i % 2 == 0, 0.4f, _color * 6, new Color(8, 4, 3));
                yield return _stats.chargeLength / _stats.chargeSpeed * Pace;
                _dashing = false;
                Velocity = Vector3.zero;
                yield return 0.16f;
            }
            yield return 0.5f;
            IEnumerator<float> rest = Rest();
            while (rest.MoveNext()) yield return rest.Current;
        }

        private void DashTick(float dt)
        {
            Velocity = Facing * _stats.chargeSpeed;
            _dashTrail -= dt;
            if (_dashTrail <= 0)
            {
                _dashTrail = 0.012f;
                Game.Fx.Trail(Center + Random.insideUnitSphere * 0.6f, _color * 0.7f, 1.9f, 0.3f);
            }
            HurtByDash(_stats.chargeWidth);
        }

        /// <summary>섬 가운데로 떠올라 마법을 준비한다.</summary>
        private IEnumerator<float> RiseToCenter()
        {
            _pose = Pose.Cast;
            _tracking = false;
            Vector3 start = Position;
            const float travel = 0.7f;
            _passing = true;
            // 내려앉을 자리에 서 있으면 몸에 닿는다는 것을 미리 보여 준다.
            if (_stats.touchScale > 0) Game.Telegraphs.Circle(Vector3.zero, TouchReach, travel / Pace + _stats.touchGrace);
            for (int i = 1; i <= 30; i++)
            {
                Position = Vector3.Lerp(start, Vector3.zero, Mathf.SmoothStep(0, 1, i / 30f));
                Lift = Mathf.SmoothStep(0, 0.9f, i / 30f);
                yield return travel / 30;
            }
            _passing = false;
        }

        private IEnumerator<float> Settle()
        {
            Lift = 0;
            yield return 0.4f;
            IEnumerator<float> rest = Rest();
            while (rest.MoveNext()) yield return rest.Current;
        }

        private IEnumerator<float> Volleys()
        {
            IEnumerator<float> rise = RiseToCenter();
            while (rise.MoveNext()) yield return rise.Current;
            int volleys = _stats.volleys + (_phaseTwo ? 2 : 0);
            float reach = Game.Arena.Radius + 2;
            for (int v = 0; v < volleys; v++)
            {
                float offset = v * 180f / _stats.orbsPerVolley * 0.62f;
                Vector3 center = Position;
                for (int i = 0; i < _stats.orbsPerVolley; i++)
                {
                    Vector3 direction = Quaternion.Euler(0, offset + i * 360f / _stats.orbsPerVolley, 0) * Vector3.forward;
                    Game.Telegraphs.Line(center + direction * 1.4f, direction, reach, ProjectileSystem.LaneWidth, _stats.volleyWindup / Pace);
                }
                Game.Audio.Play(Sfx.Warn, 0.45f, 0.05f);
                yield return _stats.volleyWindup;
                for (int i = 0; i < _stats.orbsPerVolley; i++)
                {
                    Vector3 direction = Quaternion.Euler(0, offset + i * 360f / _stats.orbsPerVolley, 0) * Vector3.forward;
                    Game.Projectiles.Fire(center + direction * 1.4f, direction * _stats.orbSpeed, reach, this);
                }
                Game.Fx.Ring(Position, 5, 0.35f, _color);
                Game.Camera.Shake(0.22f);
                Game.Audio.Play(Sfx.Shoot, 1, 0.06f);
                yield return _stats.volleyInterval;
            }
            IEnumerator<float> end = Settle();
            while (end.MoveNext()) yield return end.Current;
        }

        /// <summary>가운데에서 밖으로 고리가 차례로 터진다. 안쪽이 터진 뒤 그 자리로 들어가면 안전하다.</summary>
        private IEnumerator<float> Rings()
        {
            _pose = Pose.Cast;
            _tracking = false;
            Velocity = Vector3.zero;
            int waves = _stats.ringWaves + (_phaseTwo ? 1 : 0);
            for (int w = 0; w < waves; w++)
            {
                Game.Audio.Play(Sfx.Toll, 0.9f);
                Game.Camera.Shake(0.3f);
                for (int i = 0; i < _stats.rings; i++)
                {
                    float time = (_stats.ringWindup + i * _stats.ringInterval) / Pace;
                    float inner = i * _stats.ringWidth, outer = inner + _stats.ringWidth;
                    Telegraph warning = i == 0 ? Game.Telegraphs.Circle(Position, outer, time) : Game.Telegraphs.Ring(Position, inner, outer, time);
                    Game.Hazards.Add(warning, HazardStyle.Ring, _color, this);
                }
                yield return _stats.ringWindup + _stats.rings * _stats.ringInterval;
            }
            IEnumerator<float> end = Settle();
            while (end.MoveNext()) yield return end.Current;
        }

        /// <summary>보스를 지나는 직선 여러 개가 돌아가며 터진다.</summary>
        private IEnumerator<float> Beams()
        {
            IEnumerator<float> rise = RiseToCenter();
            while (rise.MoveNext()) yield return rise.Current;
            int waves = _stats.beamWaves + (_phaseTwo ? 2 : 0);
            float reach = Game.Arena.Radius + 1;
            float angle = Vector3.SignedAngle(Vector3.forward, CombatMath.FlatDirection(Game.Player.Position - Position, Facing), Vector3.up);
            for (int w = 0; w < waves; w++)
            {
                for (int i = 0; i < _stats.beamLines; i++)
                {
                    Vector3 direction = Quaternion.Euler(0, angle + i * 180f / _stats.beamLines, 0) * Vector3.forward;
                    Game.Hazards.Add(Game.Telegraphs.Line(Position - direction * reach, direction, reach * 2, _stats.beamWidth, _stats.beamWindup / Pace), HazardStyle.Beam, _color, this);
                }
                Game.Audio.Play(Sfx.Warn, 0.6f, 0.05f);
                angle += 90f / _stats.beamLines;
                yield return _stats.beamInterval;
            }
            yield return _stats.beamWindup;
            IEnumerator<float> end = Settle();
            while (end.MoveNext()) yield return end.Current;
        }

        private IEnumerator<float> Rain()
        {
            _pose = Pose.Cast;
            _tracking = false;
            Velocity = Vector3.zero;
            Game.Audio.Play(Sfx.Roar, 0.5f, 0.1f);
            yield return 0.4f;
            int count = _stats.rainCount + (_phaseTwo ? _stats.rainCount / 2 : 0);
            for (int i = 0; i < count; i++)
            {
                // 셋 중 하나는 플레이어 발밑이라 멈춰 있을 수 없다.
                Vector2 random = Random.insideUnitCircle * (Game.Arena.Radius - 1);
                Vector3 spot = i % 3 == 0 ? Game.Player.Position : new Vector3(random.x, 0, random.y);
                Game.Hazards.Add(Game.Telegraphs.Circle(spot, _stats.rainRadius, _stats.rainWindup), HazardStyle.Slam, _color, this);
                yield return _stats.rainInterval;
            }
            yield return _stats.rainWindup;
            IEnumerator<float> end = Settle();
            while (end.MoveNext()) yield return end.Current;
        }

        /// <summary>내려친 자리에서 부채꼴로 균열이 뻗어 나간다.</summary>
        private IEnumerator<float> Cracks()
        {
            int waves = _phaseTwo ? 3 : 2;
            for (int w = 0; w < waves; w++)
            {
                _pose = Pose.Raise;
                _tracking = true;
                yield return 0.35f;
                _tracking = false;
                Facing = CombatMath.FlatDirection(Game.Player.Position - Position, Facing);
                int lanes = _stats.crackLanes + (w % 2);
                for (int lane = 0; lane < lanes; lane++)
                {
                    Vector3 direction = Quaternion.Euler(0, (lane - (lanes - 1) * 0.5f) * _stats.crackAngle, 0) * Facing;
                    for (int i = 0; i < _stats.crackSteps; i++)
                    {
                        Vector3 spot = Position + direction * (Radius + _stats.crackRadius + i * _stats.crackGap);
                        if (spot.magnitude > Game.Arena.Radius + 0.5f) break;
                        Game.Hazards.Add(Game.Telegraphs.Circle(spot, _stats.crackRadius, _stats.crackWindup / Pace + i * _stats.crackInterval), HazardStyle.Slam, _color, this);
                    }
                }
                Game.Audio.Play(Sfx.Warn, 0.8f, 0.05f);
                yield return _stats.crackWindup;
                _pose = Pose.Slam;
                Game.Audio.Play(Sfx.Slam);
                Game.Camera.Shake(Game.Feel.slamShake);
                yield return 0.45f;
            }
            IEnumerator<float> end = Settle();
            while (end.MoveNext()) yield return end.Current;
        }

        private IEnumerator<float> Summon()
        {
            _pose = Pose.Cast;
            Velocity = Vector3.zero;
            Game.Audio.Play(Sfx.Roar, 0.7f);
            Game.Camera.Shake(0.45f);
            yield return 0.6f;
            for (int i = 0; i < _stats.summonCount && Game.Enemies.Count <= _stats.summonCount; i++)
            {
                Vector3 side = Quaternion.Euler(0, 360f / _stats.summonCount * i + 60, 0) * Facing;
                Game.Horde.Spawn(_stats.summonKind, Game.Arena.Resolve(Position + side * 4, 1));
                yield return 0.15f;
            }
            IEnumerator<float> rest = Rest();
            while (rest.MoveNext()) yield return rest.Current;
        }

        private IEnumerator<float> PhaseChange()
        {
            Model.SetDissolve(0);
            _pose = Pose.Cast;
            _tracking = false;
            Velocity = Vector3.zero;
            Lift = 0;
            Game.Projectiles.Clear();
            Game.Hazards.Clear();
            Game.Director.OnBossPhaseTwo(this);
            int beats = 24;
            for (int i = 0; i < beats; i++)
            {
                for (int k = 0; k < 3; k++) Game.Fx.Gather(Center, _color);
                yield return _stats.phaseChangeTime * _stats.phaseTwoSpeed / beats;
            }
            Game.Fx.Burst(Position, 7);
            Game.Camera.Shake(1);
            Game.Screen.Pulse(1.4f);
            Game.Audio.Play(Sfx.Slam);
            _shielded = false;
            _pattern = 0;
        }

        public override bool TakeHit(Hit hit)
        {
            float limit = Health.Max * _stats.phaseTwoAt;
            if (_phaseTwo || !Targetable || Health.Current - hit.Damage > limit) return base.TakeHit(hit);
            base.TakeHit(hit.WithDamage(Mathf.Max(0, Health.Current - limit)));
            _phaseTwo = true;
            _shielded = true;
            _dashing = false;
            CancelWarning();
            _script = PhaseChange();
            _wait = 0;
            return true;
        }

        public override void Freeze(float seconds) { }

        protected override void Die(Vector3 direction, bool quiet)
        {
            Lift = 0;
            Model.SetDissolve(0);
            _pose = Pose.Cast;
            Game.Hazards.Clear();
            Game.Projectiles.Clear();
            base.Die(direction, false);
        }

        protected override void AnimateParts(float dt)
        {
            float k = 1 - Mathf.Exp(-(_pose == Pose.Slam || _pose == Pose.Thrust || _pose == Pose.Reel ? 34 : 9) * dt);
            _spin += dt * (_pose == Pose.Cast ? 260 : _phaseTwo ? 70 : 28);
            float hover = Mathf.Sin(Clock * 1.7f) * 0.09f;
            float lean = _pose switch { Pose.Raise => -20, Pose.Slam => 38, Pose.Aim => -12, Pose.Thrust => 44, Pose.Cast => -14, Pose.Reel => -34, _ => 5 };
            Model.Body.localPosition = new Vector3(0, 0.38f + hover, 0);
            Model.Body.localRotation = Quaternion.Slerp(Model.Body.localRotation, Quaternion.Euler(lean, 0, Mathf.Sin(Clock * 1.1f) * 2), k);
            Model.Head.localRotation = Quaternion.Slerp(Model.Head.localRotation, Quaternion.Euler(-lean * 0.7f - 9, 0, 0), k);
            Model.Halo.localRotation = Quaternion.Euler(0, 0, _spin);
            Model.Halo.localScale = Vector3.one * (_phaseTwo ? 1.24f : 1) * (1 + 0.03f * Mathf.Sin(Clock * 5));

            Vector3 right = _pose switch
            {
                Pose.Raise => new Vector3(0.6f, 2.5f, -0.1f), Pose.Slam => new Vector3(0.35f, 0.7f, 1.1f),
                Pose.Aim => new Vector3(0.9f, 1.4f, -0.7f), Pose.Thrust => new Vector3(0.35f, 1.1f, 1.3f),
                Pose.Cast => new Vector3(1.35f, 2.15f, 0.1f), Pose.Reel => new Vector3(1.5f, 1.9f, -0.7f), _ => new Vector3(1.16f, 1.19f, 0.53f)
            };
            Vector3 left = _pose switch
            {
                Pose.Raise => new Vector3(-0.6f, 2.45f, -0.1f), Pose.Slam => new Vector3(-0.35f, 0.7f, 1.05f),
                Pose.Cast => new Vector3(-1.35f, 2.15f, 0.1f), Pose.Thrust => new Vector3(-0.9f, 1.2f, -0.4f), Pose.Reel => new Vector3(-1.45f, 1.6f, -0.6f), _ => new Vector3(-0.98f, 1.3f, 0.32f)
            };
            float glaive = _pose switch { Pose.Raise => -112, Pose.Slam => 34, Pose.Aim => 4, Pose.Thrust => -26, Pose.Cast => -92, Pose.Reel => -128, _ => -58 };
            Model.RightArm.localPosition = Vector3.Lerp(Model.RightArm.localPosition, right + Vector3.up * hover, k);
            Model.LeftArm.localPosition = Vector3.Lerp(Model.LeftArm.localPosition, left - Vector3.up * hover, k);
            Model.Weapon.localRotation = Quaternion.Slerp(Model.Weapon.localRotation, Quaternion.Euler(glaive, _pose == Pose.Rest ? 14 : 0, 0), k);
        }
    }
}
