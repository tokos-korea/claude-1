using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>
    /// 월식. 각 공격을 "기다릴 시간"을 돌려주는 순서로 적고, 매 프레임 이어서 실행한다.
    /// </summary>
    public sealed class BossEnemy : Enemy
    {
        private enum Pose { Rest, Raise, Slam, Aim, Thrust, Cast }

        private readonly BossStats _stats;
        private readonly List<Telegraph> _eruptions = new List<Telegraph>();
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

        public bool PhaseTwo => _phaseTwo;
        public override bool Targetable => base.Targetable && !_shielded;
        public override bool UsesAttackTurn => false;
        protected override float DeathTime => _stats.deathTime;
        private float Pace => _phaseTwo ? _stats.phaseTwoSpeed : 1;

        public BossEnemy(EnemyDefinition data, Vector3 position, Transform parent) : base(data, position, parent)
        {
            _stats = Game.Config.boss;
        }

        public void Awaken() => _shielded = false;

        protected override void Think(float dt)
        {
            TickEruptions();
            if (_shielded && !_phaseTwo) return;
            Vector3 to = CombatMath.Flat(Game.Player.Position - Position);
            if (_tracking) Turn(to, 7, dt);
            if (_dashing) DashTick(dt);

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
            int pick = _pattern++ % 4;
            return pick switch
            {
                0 => Leap(),
                1 => Charges(),
                2 => Volleys(),
                _ => _phaseTwo ? Summon() : Leap()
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
            int leaps = _phaseTwo ? 2 : 1;
            for (int n = 0; n < leaps; n++)
            {
                Vector3 start = Position;
                Vector3 to = CombatMath.Flat(Game.Player.Position - Position);
                Vector3 landing = Game.Arena.Resolve(Position + Vector3.ClampMagnitude(to, _stats.slamRange + 3), Radius);
                float duration = _stats.slamWindup;
                Warning = Game.Telegraphs.Circle(landing, _stats.slamRadius, duration / Pace);
                Game.Audio.Play(Sfx.Warn, 0.9f);
                _pose = Pose.Raise;
                _tracking = false;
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
                Warning = null;
                _pose = Pose.Slam;
                HurtPlayerWithin(landing, _stats.slamRadius);
                Game.Fx.Slam(landing, _stats.slamRadius, new Color(1, 0.35f, 0.25f));
                Game.Camera.Shake(Mathf.Min(1, Game.Feel.slamShake * 1.3f));
                Game.Screen.Pulse(0.7f);
                Game.Audio.Play(Sfx.Slam);
                if (_phaseTwo)
                    for (int i = 0; i < _stats.eruptions; i++)
                    {
                        _eruptions.Add(Game.Telegraphs.Circle(Game.Player.Position, _stats.eruptionRadius, _stats.eruptionDelay));
                        yield return _stats.eruptionInterval * Pace;
                    }
                yield return n == leaps - 1 ? _stats.slamRecover : 0.3f;
            }
            IEnumerator<float> rest = Rest();
            while (rest.MoveNext()) yield return rest.Current;
        }

        private void TickEruptions()
        {
            for (int i = _eruptions.Count - 1; i >= 0; i--)
            {
                Telegraph item = _eruptions[i];
                if (item.Active) continue;
                _eruptions.RemoveAt(i);
                if (item.Left > 0.02f) continue;
                HurtPlayerWithin(item.Origin, item.Radius);
                Game.Fx.Slam(item.Origin, item.Radius, new Color(1, 0.4f, 0.3f));
                Game.Camera.Shake(0.3f);
                Game.Audio.Play(Sfx.Slam, 0.55f, 0.15f);
            }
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
                Warning = Game.Telegraphs.Line(Position, Facing, _stats.chargeLength, _stats.chargeWidth, _stats.chargeWindup / Pace);
                Game.Audio.Play(Sfx.Warn, 0.7f, 0.08f);
                yield return _stats.chargeWindup;
                Warning = null;
                _pose = Pose.Thrust;
                _dashing = true;
                Struck = false;
                Game.Audio.Play(Sfx.EnemyDash);
                Game.Camera.Shake(0.3f);
                Game.Fx.Swing(Position + Vector3.up * 1.2f, Facing, 200, 4, i % 2 == 0, 0.4f, new Color(6, 1.1f, 0.9f), new Color(8, 4, 3));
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
                Game.Fx.Trail(Center + Random.insideUnitSphere * 0.6f, new Color(1, 0.3f, 0.25f) * 0.7f, 1.9f, 0.3f);
            }
            if (!Struck && HurtPlayerWithin(Position, _stats.chargeWidth)) Struck = true;
        }

        private IEnumerator<float> Volleys()
        {
            _pose = Pose.Cast;
            _tracking = false;
            Vector3 start = Position;
            for (int i = 1; i <= 30; i++)
            {
                Position = Vector3.Lerp(start, Vector3.zero, Mathf.SmoothStep(0, 1, i / 30f));
                Lift = Mathf.SmoothStep(0, 0.9f, i / 30f);
                yield return 0.8f / 30;
            }
            int volleys = _stats.volleys + (_phaseTwo ? 2 : 0);
            for (int v = 0; v < volleys; v++)
            {
                float offset = v * 180f / _stats.orbsPerVolley * 0.62f;
                for (int i = 0; i < _stats.orbsPerVolley; i++)
                {
                    Vector3 direction = Quaternion.Euler(0, offset + i * 360f / _stats.orbsPerVolley, 0) * Vector3.forward;
                    Game.Projectiles.Fire(Position + direction * 1.4f, direction * _stats.orbSpeed, _stats.orbDamage);
                }
                Game.Fx.Ring(Position, 5, 0.35f, new Color(1, 0.4f, 0.5f));
                Game.Camera.Shake(0.22f);
                Game.Audio.Play(Sfx.Shoot, 1, 0.06f);
                yield return _stats.volleyInterval;
            }
            Lift = 0;
            yield return 0.6f;
            IEnumerator<float> rest = Rest();
            while (rest.MoveNext()) yield return rest.Current;
        }

        private IEnumerator<float> Summon()
        {
            _pose = Pose.Cast;
            Game.Audio.Play(Sfx.Roar, 0.7f);
            Game.Camera.Shake(0.45f);
            yield return 0.6f;
            for (int i = 0; i < _stats.summonCount && Game.Enemies.Count <= _stats.summonCount; i++)
            {
                Vector3 side = Quaternion.Euler(0, 360f / _stats.summonCount * i + 60, 0) * Facing;
                Game.Horde.Spawn(EnemyKind.Shade, Game.Arena.Resolve(Position + side * 4, 1));
                yield return 0.15f;
            }
            IEnumerator<float> rest = Rest();
            while (rest.MoveNext()) yield return rest.Current;
        }

        private IEnumerator<float> PhaseChange()
        {
            _pose = Pose.Cast;
            _tracking = false;
            Velocity = Vector3.zero;
            Lift = 0;
            Game.Projectiles.Clear();
            Game.Director.OnBossPhaseTwo(this);
            int beats = 24;
            for (int i = 0; i < beats; i++)
            {
                for (int k = 0; k < 3; k++) Game.Fx.Gather(Center, new Color(1, 0.35f, 0.25f));
                yield return _stats.phaseChangeTime * _stats.phaseTwoSpeed / beats;
            }
            Game.Fx.Burst(Position, 7);
            Game.Camera.Shake(1);
            Game.Screen.Pulse(1.4f);
            Game.Audio.Play(Sfx.Slam);
            _shielded = false;
            _pattern = 1;
        }

        public override void TakeHit(float damage, Vector3 direction, float knockback, bool heavy)
        {
            if (!_phaseTwo && Health.Current - damage <= Health.Max * _stats.phaseTwoAt)
            {
                base.TakeHit(Mathf.Max(0, Health.Current - Health.Max * _stats.phaseTwoAt), direction, knockback, heavy);
                _phaseTwo = true;
                _shielded = true;
                _dashing = false;
                CancelWarning();
                _script = PhaseChange();
                _wait = 0;
                return;
            }
            base.TakeHit(damage, direction, knockback, heavy);
        }

        protected override void Die(Vector3 direction)
        {
            Lift = 0;
            _pose = Pose.Cast;
            foreach (Telegraph item in _eruptions) item.Cancel();
            _eruptions.Clear();
            Game.Projectiles.Clear();
            base.Die(direction);
        }

        protected override void AnimateParts(float dt)
        {
            float k = 1 - Mathf.Exp(-(_pose == Pose.Slam || _pose == Pose.Thrust ? 34 : 9) * dt);
            _spin += dt * (_pose == Pose.Cast ? 260 : _phaseTwo ? 70 : 28);
            float hover = Mathf.Sin(Clock * 1.7f) * 0.09f;
            float lean = _pose switch { Pose.Raise => -20, Pose.Slam => 38, Pose.Aim => -12, Pose.Thrust => 44, Pose.Cast => -14, _ => 5 };
            Model.Body.localPosition = new Vector3(0, 0.38f + hover, 0);
            Model.Body.localRotation = Quaternion.Slerp(Model.Body.localRotation, Quaternion.Euler(lean, 0, Mathf.Sin(Clock * 1.1f) * 2), k);
            Model.Head.localRotation = Quaternion.Slerp(Model.Head.localRotation, Quaternion.Euler(-lean * 0.7f, 0, 0), k);
            Model.Halo.localRotation = Quaternion.Euler(0, 0, _spin);
            Model.Halo.localScale = Vector3.one * (_phaseTwo ? 1.24f : 1) * (1 + 0.03f * Mathf.Sin(Clock * 5));

            Vector3 right = _pose switch
            {
                Pose.Raise => new Vector3(0.6f, 2.5f, -0.1f), Pose.Slam => new Vector3(0.35f, 0.7f, 1.1f),
                Pose.Aim => new Vector3(0.9f, 1.4f, -0.7f), Pose.Thrust => new Vector3(0.35f, 1.1f, 1.3f),
                Pose.Cast => new Vector3(1.35f, 2.15f, 0.1f), _ => new Vector3(0.98f, 1.3f, 0.32f)
            };
            Vector3 left = _pose switch
            {
                Pose.Raise => new Vector3(-0.6f, 2.45f, -0.1f), Pose.Slam => new Vector3(-0.35f, 0.7f, 1.05f),
                Pose.Cast => new Vector3(-1.35f, 2.15f, 0.1f), Pose.Thrust => new Vector3(-0.9f, 1.2f, -0.4f), _ => new Vector3(-0.98f, 1.3f, 0.32f)
            };
            float glaive = _pose switch { Pose.Raise => -112, Pose.Slam => 34, Pose.Aim => 4, Pose.Thrust => -26, Pose.Cast => -92, _ => -58 };
            Model.RightArm.localPosition = Vector3.Lerp(Model.RightArm.localPosition, right + Vector3.up * hover, k);
            Model.LeftArm.localPosition = Vector3.Lerp(Model.LeftArm.localPosition, left - Vector3.up * hover, k);
            Model.Weapon.localRotation = Quaternion.Slerp(Model.Weapon.localRotation, Quaternion.Euler(glaive, _pose == Pose.Rest ? 14 : 0, 0), k);
        }
    }
}
