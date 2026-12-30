using UnityEngine;

namespace Dawn
{
    public sealed class WatcherEnemy : Enemy
    {
        private const float SpreadDegrees = 15;
        private float _spin;

        public WatcherEnemy(EnemyDefinition data, Vector3 position, Transform parent) : base(data, position, parent) { }

        protected override Vector3 Steer(Vector3 to, float distance)
        {
            Vector3 toward = distance > 0.01f ? to / distance : Vector3.zero;
            float ideal = Data.attackRange * 0.7f;
            float drive = Mathf.Clamp((distance - ideal) / 2, -1, 1);
            Vector3 around = Vector3.Cross(Vector3.up, toward) * Mathf.Sin(Clock * 0.6f);
            return (toward * drive + around * 0.7f + Separation()) * Data.moveSpeed;
        }

        protected override void WindupStart()
        {
            Warning = Game.Telegraphs.Line(Position + Facing, Facing, Data.attackRange * 0.8f, 0.24f, Data.windup);
            Game.Audio.Play(Sfx.Warn, 0.4f, 0.15f);
        }

        protected override void StrikeStart()
        {
            Warning = null;
            float start = -(Data.projectileCount - 1) * 0.5f * SpreadDegrees;
            for (int i = 0; i < Data.projectileCount; i++)
            {
                Vector3 direction = Quaternion.Euler(0, start + i * SpreadDegrees, 0) * Facing;
                Game.Projectiles.Fire(Position + direction * 0.8f, direction * Data.projectileSpeed, Data.damage);
            }
            Velocity = -Facing * 4;
            Game.Fx.Sparkle(Center + Facing * 0.6f, Tint, 8);
            Game.Audio.Play(Sfx.Shoot, 0.7f, 0.1f);
        }

        protected override void AnimateParts(float dt)
        {
            float charge = State == Phase.Windup ? 1 - Mathf.Clamp01(Timer / Data.windup) : 0;
            _spin += dt * Mathf.Lerp(60, 720, charge);
            Model.Body.localPosition = new Vector3(0, 1.35f + Mathf.Sin(Clock * 2.1f) * 0.14f, 0);
            Model.Body.localRotation = Quaternion.Euler(State == Phase.Stagger ? -28 : 9, 0, Mathf.Sin(Clock * 1.4f) * 7);
            Model.Halo.localRotation = Quaternion.Euler(18, _spin, 0);
            Model.Halo.localScale = Vector3.one * Mathf.Lerp(1, 0.72f, charge);
            if (State == Phase.Windup && Random.value < dt * 40) Game.Fx.Trail(Center + Facing * 0.55f, Tint, 0.3f + charge * 0.7f, 0.14f);
        }
    }
}
