using UnityEngine;

namespace Dawn
{
    /// <summary>멀리서 플레이어 발밑과 달아날 길에 폭발을 심는다.</summary>
    public sealed class HexerEnemy : Enemy
    {
        private static readonly Color Curse = new Color(0.8f, 0.45f, 1);

        public HexerEnemy(EnemyDefinition data, Vector3 position, Transform parent) : base(data, position, parent) { }

        protected override Vector3 Steer(Vector3 to, float distance)
        {
            Vector3 toward = distance > 0.01f ? to / distance : Vector3.zero;
            float drive = Mathf.Clamp((distance - Data.attackRange * 0.68f) / 2, -1, 1);
            return (toward * drive + Vector3.Cross(Vector3.up, toward) * (Mathf.Sin(Clock * 0.5f) * 0.6f) + Separation()) * Data.moveSpeed;
        }

        protected override void WindupStart()
        {
            int count = Data.Amount(Threat);
            float spin = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = i == 0 ? Vector3.zero : Quaternion.Euler(0, spin + 360f / (count - 1) * i, 0) * Vector3.forward * (Data.attackRadius * 2.15f);
                Vector3 spot = Vector3.ClampMagnitude(CombatMath.Flat(Game.Player.Position + offset), Game.Arena.Radius);
                Warn(Game.Telegraphs.Circle(spot, Data.attackRadius, WindupTime));
            }
            Game.Audio.Play(Sfx.Warn, 0.5f, 0.2f);
        }

        protected override void StrikeStart()
        {
            HurtInDanger();
            foreach (AttackShape shape in Danger) Game.Fx.Slam(shape.Origin, shape.Radius, Curse);
            Game.Camera.Shake(0.28f);
            Game.Audio.Play(Sfx.Slam, 0.6f, 0.15f);
        }

        protected override void AnimateParts(float dt)
        {
            bool cast = State == Phase.Windup;
            float k = 1 - Mathf.Exp(-12 * dt);
            Model.Body.localPosition = new Vector3(0, 0.62f + Mathf.Sin(Clock * 2) * 0.1f + (cast ? 0.22f : 0), 0);
            Model.Body.localRotation = Quaternion.Slerp(Model.Body.localRotation, Quaternion.Euler(cast ? -12 : State == Phase.Stagger ? -26 : 6, 0, Mathf.Sin(Clock * 1.3f) * 4), k);
            Model.Halo.localRotation = Quaternion.Euler(12, Clock * (cast ? 320 : 50), 0);
            Model.LeftArm.localPosition = Vector3.Lerp(Model.LeftArm.localPosition, cast ? new Vector3(-0.55f, 0.95f, 0.15f) : new Vector3(-0.48f, 0.2f, 0.25f), k);
            Model.RightArm.localPosition = Vector3.Lerp(Model.RightArm.localPosition, cast ? new Vector3(0.55f, 0.95f, 0.15f) : new Vector3(0.48f, 0.2f, 0.25f), k);
            if (cast && Random.value < dt * 30) Game.Fx.Gather(Center + Vector3.up * 0.6f, Curse);
        }
    }
}
