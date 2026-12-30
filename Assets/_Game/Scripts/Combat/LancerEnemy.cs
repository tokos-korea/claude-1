using UnityEngine;

namespace Dawn
{
    public sealed class LancerEnemy : Enemy
    {
        public LancerEnemy(EnemyDefinition data, Vector3 position, Transform parent) : base(data, position, parent) { }

        protected override void WindupStart()
        {
            Warning = Game.Telegraphs.Line(Position, Facing, Data.dashSpeed * Data.strike, Data.attackRadius, Data.windup);
            Game.Audio.Play(Sfx.Warn, 0.5f, 0.05f);
        }

        protected override void StrikeStart()
        {
            Warning = null;
            Velocity = Facing * Data.dashSpeed;
            Game.Audio.Play(Sfx.EnemyDash, 0.8f, 0.08f);
            Game.Fx.Dash(Position, Facing);
        }

        protected override void StrikeTick(float dt)
        {
            Velocity = Facing * Data.dashSpeed;
            Game.Fx.Trail(Center, Tint * 0.7f, 1.1f, 0.22f);
            if (!Struck && HurtPlayerWithin(Position, Data.attackRadius)) Struck = true;
        }

        protected override void AnimateParts(float dt)
        {
            float k = 1 - Mathf.Exp(-15 * dt);
            bool windup = State == Phase.Windup;
            bool strike = State == Phase.Strike;
            float lean = windup ? -16 : strike ? 46 : State == Phase.Stagger ? -25 : 12;
            Model.Body.localRotation = Quaternion.Slerp(Model.Body.localRotation, Quaternion.Euler(lean, windup ? 20 : 0, 0), k);
            Model.Body.localPosition = new Vector3(0, 0.88f + Mathf.Sin(Clock * 2.6f) * 0.09f, 0);
            float tremble = windup ? Mathf.Sin(Clock * 70) * 0.02f : 0;
            Model.Weapon.localPosition = Vector3.Lerp(Model.Weapon.localPosition, new Vector3(0.36f + tremble, 0.08f, windup ? -0.55f : strike ? 0.5f : 0.1f), k);
            Model.Weapon.localRotation = Quaternion.Slerp(Model.Weapon.localRotation, Quaternion.Euler(windup ? 14 : strike ? -44 : -32, 0, 0), k);
            Model.Head.localRotation = Quaternion.Slerp(Model.Head.localRotation, Quaternion.Euler(-lean * 0.7f, 0, 0), k);
        }
    }
}
