using UnityEngine;

namespace Dawn
{
    /// <summary>회피한 자리에 남은 잔상이 터진다.</summary>
    public sealed class AfterimageAbility : Ability
    {
        private static readonly Color Pale = new Color(0.5f, 0.78f, 1);

        public AfterimageAbility() : base(UpgradeKind.Afterimage) { }

        public override void OnDashEnd(Vector3 from, Vector3 to)
        {
            for (int i = 0; i < Level.count; i++)
            {
                Vector3 at = Level.count == 1 ? from : Vector3.Lerp(from, to, i / (Level.count - 1f));
                float delay = Stats.afterimageDelay + i * Stats.afterimageGap;
                Game.Fx.Ring(at, Level.radius * 1.6f, delay, Pale * 0.6f);
                Game.Fx.Statue(at, Quaternion.LookRotation(CombatMath.FlatDirection(to - from, Vector3.forward)), Pale, delay);
                Game.Magic.Blast(at, Level.radius, Level.damage, Stats.afterimageKnockback, delay, Pale);
            }
        }
    }
}
