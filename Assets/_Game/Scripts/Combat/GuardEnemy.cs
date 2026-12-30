using UnityEngine;

namespace Dawn
{
    /// <summary>앞을 방패로 막는다. 옆이나 뒤, 마무리 일격, 마법이 통한다.</summary>
    public sealed class GuardEnemy : Enemy
    {
        private const float BlockAngle = 65;
        private const float TurnSpeed = 2.6f;
        private const float BreakTime = 1.3f;
        private float _broken;
        private float _recoil;

        private bool Guarding => _broken <= 0 && !Frozen && State != Phase.Strike && State != Phase.Recover;

        public GuardEnemy(EnemyDefinition data, Vector3 position, Transform parent) : base(data, position, parent) { }

        protected override Vector3 Steer(Vector3 to, float distance)
        {
            // 천천히 돌아서므로 옆으로 돌아 들어갈 틈이 생긴다.
            Vector3 forward = distance > Data.attackRange * 0.75f ? Facing : Vector3.zero;
            return (forward + Separation()) * Data.moveSpeed;
        }

        protected override void Think(float dt)
        {
            _broken -= dt;
            Vector3 before = Facing;
            base.Think(dt);
            if (State != Phase.Move) return;
            Facing = before;
            Turn(CombatMath.Flat(Game.Player.Position - Position), TurnSpeed, dt);
        }

        protected override void WindupStart()
        {
            WarnDash();
            Game.Audio.Play(Sfx.Warn, 0.45f, 0.05f);
        }

        protected override void StrikeStart()
        {
            Game.Audio.Play(Sfx.EnemySwing, 0.9f, 0.05f);
            Game.Fx.Swing(Position + Vector3.up * 0.7f, Facing, 110, Data.attackRadius * 2.4f, false, 0.25f, new Color(4, 1.6f, 0.6f), new Color(5, 3, 2));
        }

        protected override void StrikeTick(float dt)
        {
            Velocity = Facing * Data.dashSpeed;
            HurtByDash(Data.attackRadius);
        }

        public override bool TakeHit(Hit hit)
        {
            if (Targetable && Guarding && !hit.Magic && Vector3.Angle(Facing, -hit.Direction) < BlockAngle)
            {
                if (!hit.Heavy)
                {
                    _recoil = 1;
                    Game.Fx.Sparkle(Center + Facing * 0.6f, new Color(1, 0.85f, 0.5f), 10);
                    Game.Audio.Play(Sfx.Block, 0.8f, 0.1f);
                    return false;
                }
                _broken = BreakTime;
                Game.Audio.Play(Sfx.Block, 1, 0.02f);
                Game.Fx.Debris(Center + Facing * 0.6f, hit.Direction, Tint, 12, 9);
                Game.Ui.Numbers.Text(Center + Vector3.up * 1.2f, "방패 깨짐", new Color(1, 0.85f, 0.5f), 30);
                bool landed = base.TakeHit(hit);
                if (!Health.Dead) Stagger(BreakTime);
                return landed;
            }
            return base.TakeHit(hit);
        }

        protected override void AnimateParts(float dt)
        {
            _recoil = Mathf.MoveTowards(_recoil, 0, dt * 5);
            float k = 1 - Mathf.Exp(-16 * dt);
            bool windup = State == Phase.Windup, strike = State == Phase.Strike;
            bool open = _broken > 0 || State == Phase.Recover;
            float walk = State == Phase.Move ? Mathf.Sin(Clock * 6) : 0;
            Model.Body.localPosition = new Vector3(0, 0.8f + Mathf.Abs(walk) * 0.06f, 0);
            Model.Body.localRotation = Quaternion.Slerp(Model.Body.localRotation, Quaternion.Euler(windup ? -14 : strike ? 24 : open ? -10 : 4, windup ? 24 : 0, walk * 3), k);
            Vector3 shield = open ? new Vector3(-0.75f, -0.35f, 0.1f) : new Vector3(windup ? 0.1f : 0, 0, (windup ? 0.3f : strike ? 0.85f : 0.58f) - _recoil * 0.2f);
            Model.LeftArm.localPosition = Vector3.Lerp(Model.LeftArm.localPosition, shield, k);
            Model.LeftArm.localRotation = Quaternion.Slerp(Model.LeftArm.localRotation, Quaternion.Euler(open ? 40 : 0, open ? -70 : 0, 0), k);
        }
    }
}
