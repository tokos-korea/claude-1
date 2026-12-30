using UnityEngine;

namespace Dawn
{
    /// <summary>움직이지 않고 여러 방향으로 빛줄기를 쏜다. 방치하면 설 자리가 줄어든다.</summary>
    public sealed class ObeliskEnemy : Enemy
    {
        private static readonly Color Ray = new Color(1, 0.4f, 0.75f);
        private float _angle;

        public override bool UsesAttackTurn => false;

        public ObeliskEnemy(EnemyDefinition data, Vector3 position, Transform parent) : base(data, position, parent) { }

        protected override Vector3 Steer(Vector3 to, float distance) => Vector3.zero;

        protected override void WindupStart()
        {
            int count = Data.Amount(Threat);
            for (int i = 0; i < count; i++)
            {
                Vector3 direction = Quaternion.Euler(0, 360f / count * i, 0) * Facing;
                Warn(Game.Telegraphs.Line(Position + direction * Radius, direction, Data.attackRange, Data.attackRadius, WindupTime));
            }
            Game.Audio.Play(Sfx.Warn, 0.4f, 0.02f);
        }

        protected override void StrikeStart()
        {
            HurtInDanger();
            foreach (AttackShape ray in Danger) Game.Fx.Beam(ray.Origin, ray.Direction, ray.Length, ray.Radius * 2, Ray);
            Game.Camera.Shake(0.2f);
            Game.Audio.Play(Sfx.Shoot, 0.9f, 0.05f);
        }

        protected override void AnimateParts(float dt)
        {
            float charge = State == Phase.Windup ? 1 - Mathf.Clamp01(Timer / WindupTime) : 0;
            _angle += dt * Mathf.Lerp(30, 520, charge);
            Model.Head.localPosition = new Vector3(0, 2.25f + Mathf.Sin(Clock * 1.8f) * 0.1f + charge * 0.2f, 0);
            Model.Head.localRotation = Quaternion.Euler(0, _angle, 0);
            Model.Halo.localRotation = Quaternion.Euler(0, -_angle * 0.4f, 0);
        }
    }
}
