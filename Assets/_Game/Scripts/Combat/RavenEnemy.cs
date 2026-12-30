using UnityEngine;

namespace Dawn
{
    /// <summary>주위를 빠르게 돌다가 긴 직선으로 내리꽂는다.</summary>
    public sealed class RavenEnemy : Enemy
    {
        private const float Altitude = 1.1f;
        private readonly float _side = Random.value < 0.5f ? -1 : 1;

        public RavenEnemy(EnemyDefinition data, Vector3 position, Transform parent) : base(data, position, parent) { }

        protected override Vector3 Steer(Vector3 to, float distance)
        {
            Vector3 toward = distance > 0.01f ? to / distance : Vector3.zero;
            float drive = Mathf.Clamp((distance - Data.attackRange * 0.72f) / 2, -1, 1);
            return (toward * drive + Vector3.Cross(Vector3.up, toward) * _side + Separation()) * Data.moveSpeed;
        }

        protected override void WindupStart()
        {
            WarnDash();
            Game.Audio.Play(Sfx.Screech, 0.45f, 0.12f);
        }

        protected override void StrikeStart()
        {
            Game.Audio.Play(Sfx.EnemyDash, 0.55f, 0.2f);
            Game.Fx.Dash(Position, Facing);
        }

        protected override void StrikeTick(float dt)
        {
            Velocity = Facing * Data.dashSpeed;
            Game.Fx.Trail(Center, Tint * 0.6f, 0.8f, 0.2f);
            HurtByDash(Data.attackRadius);
        }

        protected override void AnimateParts(float dt)
        {
            bool dive = State == Phase.Strike;
            bool windup = State == Phase.Windup;
            float goal = dive ? 0.25f : windup ? Altitude + 0.7f : State == Phase.Dead ? 0.1f : Altitude;
            Lift = Mathf.Lerp(Lift, goal + (dive ? 0 : Mathf.Sin(Clock * 3) * 0.14f), 1 - Mathf.Exp(-(dive ? 22 : 8) * dt));
            float flap = dive ? -34 : Mathf.Sin(Clock * (windup ? 26 : 13)) * 38;
            Model.LeftArm.localRotation = Quaternion.Euler(0, dive ? -28 : 0, -flap);
            Model.RightArm.localRotation = Quaternion.Euler(0, dive ? 28 : 0, flap);
            Model.Body.localRotation = Quaternion.Slerp(Model.Body.localRotation, Quaternion.Euler(dive ? 24 : windup ? -26 : State == Phase.Stagger ? -40 : 4, 0, dive ? 0 : _side * -14), 1 - Mathf.Exp(-14 * dt));
        }
    }
}
