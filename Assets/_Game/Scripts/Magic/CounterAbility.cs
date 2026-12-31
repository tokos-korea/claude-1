using UnityEngine;

namespace Dawn
{
    /// <summary>공격을 아슬아슬하게 피하면 빛이 사방으로 튀어 나가 적을 쫓는다.</summary>
    public sealed class CounterAbility : Ability
    {
        private static readonly Color Moon = new Color(0.6f, 0.85f, 1);

        public CounterAbility() : base(UpgradeKind.Counter) { }

        public override void OnPerfectDodge()
        {
            Vector3 at = Game.Player.Position;
            Game.Magic.Blast(at, Level.radius, Level.damage, 8, 0, Moon);
            Game.Magic.Bolts.Spray(at, Level.count, Level.damage, Moon);
            Game.Audio.Play(Sfx.Crescent, 0.8f, 0.05f);
        }
    }
}
