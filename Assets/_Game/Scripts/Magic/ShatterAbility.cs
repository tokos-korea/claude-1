using UnityEngine;

namespace Dawn
{
    /// <summary>합체: 서리꽃 + 초승달. 언 적을 베면 얼음이 터져 주위까지 다친다.</summary>
    public sealed class ShatterAbility : Ability
    {
        private static readonly Color Ice = new Color(0.6f, 0.92f, 1);

        public ShatterAbility() : base(UpgradeKind.Shatter) { }

        public override void OnHit(Enemy enemy)
        {
            if (!enemy.Frozen) return;
            enemy.Thaw();
            Game.Fx.Debris(enemy.Center, Vector3.up, Ice, 14, 11);
            Game.Magic.Blast(enemy.Position, Level.radius, Level.damage, 9, 0.03f, Ice);
            Game.Audio.Play(Sfx.SpellIce, 0.6f, 0.15f);
        }
    }
}
