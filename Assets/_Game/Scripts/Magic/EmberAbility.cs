using UnityEngine;

namespace Dawn
{
    /// <summary>검에 맞은 적이 탄다. 2단계부터는 타는 적이 쓰러질 때 터지며 불을 옮긴다.</summary>
    public sealed class EmberAbility : Ability
    {
        private static readonly Color Fire = new Color(1, 0.5f, 0.18f);

        public EmberAbility() : base(UpgradeKind.Ember) { }

        public override void OnHit(Enemy enemy) => enemy.Ignite(Level.damage, Level.seconds);

        public override void OnKill(Enemy enemy)
        {
            if (Level.radius <= 0 || !enemy.Burning) return;
            Game.Magic.Blast(enemy.Position, Level.radius, Level.damage * Stats.emberBlast, 6, 0.1f, Fire, Level.damage, true);
        }
    }
}
