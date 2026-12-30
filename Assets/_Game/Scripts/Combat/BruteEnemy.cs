using UnityEngine;

namespace Dawn
{
    public sealed class BruteEnemy : Enemy
    {
        public BruteEnemy(EnemyDefinition data, Vector3 position, Transform parent) : base(data, position, parent) { }

        protected override void WindupStart()
        {
            Warning = Game.Telegraphs.Circle(Position + Facing * (Data.attackRange * 0.55f), Data.attackRadius, Data.windup);
            Game.Audio.Play(Sfx.Warn, 0.7f, 0.02f);
        }

        protected override void StrikeStart()
        {
            Vector3 center = Warning != null ? Warning.Origin : Position;
            Warning = null;
            HurtPlayerWithin(center, Data.attackRadius);
            Game.Fx.Slam(center, Data.attackRadius, new Color(1, 0.5f, 0.24f));
            Game.Camera.Shake(Game.Feel.slamShake);
            Game.Audio.Play(Sfx.Slam, 1, 0.06f);
        }

        protected override void AnimateParts(float dt)
        {
            float charge = State == Phase.Windup ? CombatMath.EaseOut(1 - Timer / Data.windup) : 0;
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
