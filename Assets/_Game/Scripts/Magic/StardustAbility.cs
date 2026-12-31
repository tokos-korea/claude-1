using UnityEngine;

namespace Dawn
{
    /// <summary>쓰러진 적에게서 별 count개가 나와 다른 적에게 날아간다.</summary>
    public sealed class StardustAbility : Ability
    {
        private static readonly Color Star = new Color(1, 0.8f, 0.5f);

        public StardustAbility() : base(UpgradeKind.Stardust) { }

        public override void OnKill(Enemy enemy)
        {
            Game.Magic.Bolts.Spray(enemy.Position, Level.count, Level.damage, Star);
            Game.Audio.Play(Sfx.Crescent, 0.3f, 0.25f);
        }
    }
}
