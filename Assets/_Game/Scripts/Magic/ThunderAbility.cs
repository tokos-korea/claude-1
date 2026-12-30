using UnityEngine;

namespace Dawn
{
    /// <summary>검으로 여러 번 맞히면 하늘에서 벼락이 떨어진다. count는 필요한 타격 수다.</summary>
    public sealed class ThunderAbility : Ability
    {
        private int _hits;

        public ThunderAbility() : base(UpgradeKind.Thunder) { }

        public override void OnHit(Enemy enemy)
        {
            if (++_hits < Level.count) return;
            _hits = 0;
            Vector3 at = enemy.Position;
            Game.Fx.Bolt(at + new Vector3(Random.Range(-2f, 2f), 14, 3), at, StormSpell.Bolt, 0.9f);
            Game.Fx.Bolt(at + new Vector3(Random.Range(-1f, 1f), 14, 3), at, Color.white, 0.4f);
            Game.Magic.Blast(at, Level.radius, Level.damage, Stats.stormKnockback, 0.02f, StormSpell.Bolt);
            Game.Audio.Play(Sfx.SpellBolt, 0.7f, 0.1f);
        }

        public override void Clear() => _hits = 0;
    }
}
