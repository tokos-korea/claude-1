using UnityEngine;

namespace Dawn
{
    public sealed class ShadeEnemy : Enemy
    {
        public ShadeEnemy(EnemyDefinition data, Vector3 position, Transform parent) : base(data, position, parent) { }

        protected override void WindupStart() =>
            Warning = Game.Telegraphs.Circle(Position + Facing * (Data.attackRange * 0.72f), Data.attackRadius, Data.windup);

        protected override void StrikeStart()
        {
            Velocity = Facing * Data.dashSpeed;
            Game.Audio.Play(Sfx.EnemySwing, 0.6f, 0.12f);
            Game.Fx.Swing(Position + Facing * 0.7f + Vector3.up * 0.6f, Facing, 130, Data.attackRange * 0.75f, Random.value < 0.5f, 0.24f, new Color(4, 0.8f, 1.4f), new Color(5, 2, 3));
            if (Warning != null) HurtPlayerWithin(Warning.Origin, Data.attackRadius);
            Warning = null;
        }

        protected override void StrikeTick(float dt) => Velocity = Vector3.MoveTowards(Velocity, Vector3.zero, Data.dashSpeed / Data.strike * dt);

        protected override void AnimateParts(float dt)
        {
            float k = 1 - Mathf.Exp(-18 * dt);
            float lean = State == Phase.Windup ? -30 : State == Phase.Strike ? 34 : State == Phase.Stagger ? -22 : 10;
            float reach = State == Phase.Windup ? -0.28f : State == Phase.Strike ? 0.5f : 0;
            float hop = State == Phase.Move ? Mathf.Abs(Mathf.Sin(Clock * 8)) * 0.17f : 0;
            Model.Body.localRotation = Quaternion.Slerp(Model.Body.localRotation, Quaternion.Euler(lean, 0, Mathf.Sin(Clock * 8) * 5), k);
            Model.Body.localPosition = Vector3.Lerp(Model.Body.localPosition, new Vector3(0, 0.55f + hop, 0), k);
            float swing = State == Phase.Move ? Mathf.Sin(Clock * 8) * 0.14f : 0;
            Model.LeftArm.localPosition = Vector3.Lerp(Model.LeftArm.localPosition, new Vector3(-0.5f, -0.06f - reach * 0.2f, 0.18f + reach + swing), k);
            Model.RightArm.localPosition = Vector3.Lerp(Model.RightArm.localPosition, new Vector3(0.5f, -0.06f - reach * 0.2f, 0.18f + reach - swing), k);
        }
    }
}
