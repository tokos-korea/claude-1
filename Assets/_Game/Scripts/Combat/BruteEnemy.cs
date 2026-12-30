using UnityEngine;

namespace Dawn
{
    public sealed class BruteEnemy : Enemy
    {
        private static readonly Color SlamColor = new Color(1, 0.5f, 0.24f);

        public BruteEnemy(EnemyDefinition data, Vector3 position, Transform parent) : base(data, position, parent) { }

        protected override void WindupStart()
        {
            Warn(Game.Telegraphs.Circle(Position + Facing * (Data.attackRange * 0.55f), Data.attackRadius, WindupTime));
            Game.Audio.Play(Sfx.Warn, 0.7f, 0.02f);
        }

        protected override void StrikeStart()
        {
            Vector3 center = Danger[0].Origin;
            HurtInDanger();
            Game.Fx.Slam(center, Data.attackRadius, SlamColor);
            Game.Camera.Shake(Game.Feel.slamShake);
            Game.Audio.Play(Sfx.Slam, 1, 0.06f);
            // 위험한 섬에서는 내려친 자리에서 균열이 플레이어 쪽으로 번진다.
            float size = Data.attackRadius * 0.5f;
            for (int i = 0; i < Data.Amount(Threat); i++)
                Game.Hazards.Add(Game.Telegraphs.Circle(center + Facing * (Data.attackRadius + size * (0.6f + i * 1.7f)), size, Data.repeatWindup + i * 0.16f), HazardStyle.Slam, SlamColor);
        }

        protected override void AnimateParts(float dt)
        {
            float charge = State == Phase.Windup ? CombatMath.EaseOut(1 - Timer / WindupTime) : 0;
            bool down = State == Phase.Strike || State == Phase.Recover;
            float k = 1 - Mathf.Exp(-(down ? 45 : 12) * dt);
            float walk = State == Phase.Move ? Mathf.Sin(Clock * 4.4f) : 0;
            Model.Body.localPosition = Vector3.Lerp(Model.Body.localPosition, new Vector3(0, 1.05f + Mathf.Abs(walk) * 0.13f + charge * 0.24f - (down ? 0.32f : 0), down ? 0.2f : 0), k);
            Model.Body.localRotation = Quaternion.Slerp(Model.Body.localRotation, Quaternion.Euler(down ? 34 : -charge * 26, 0, walk * 6), k);
            float arm = down ? -58 : -charge * 172;
            Model.LeftArm.localRotation = Quaternion.Slerp(Model.LeftArm.localRotation, Quaternion.Euler(arm + walk * 24, 0, 0), k);
            Model.RightArm.localRotation = Quaternion.Slerp(Model.RightArm.localRotation, Quaternion.Euler(arm - walk * 24, 0, 0), k);
        }
    }
}
