using UnityEngine;

namespace Dawn
{
    /// <summary>체력이 percent% 아래로 떨어진 적은 바로 쓰러지며 터진다. 보스에게는 통하지 않는다.</summary>
    public sealed class ExecuteAbility : Ability
    {
        private static readonly Color Dusk = new Color(1, 0.5f, 0.75f);

        public ExecuteAbility() : base(UpgradeKind.Execute) { }

        /// <returns>끝낼 수 있으면 true. 쓰러뜨리는 일은 부른 쪽이 한다.</returns>
        public bool Finish(Enemy enemy)
        {
            if (!Owned || enemy.Health.Ratio * 100 > Level.percent || Game.Config.IsBoss(enemy.Kind)) return false;
            Game.Magic.Blast(enemy.Position, Level.radius, Level.damage, 7, 0.08f, Dusk, killed: true);
            return true;
        }
    }
}
