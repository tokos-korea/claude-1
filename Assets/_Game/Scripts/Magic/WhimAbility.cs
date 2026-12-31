using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>머리 위의 별이 몇 초마다 마음대로 마법을 고른다: 별똥, 번개, 얼음, 빛.</summary>
    public sealed class WhimAbility : Ability
    {
        private static readonly Color Star = new Color(1, 0.7f, 0.95f);
        private static readonly Color Ice = new Color(0.6f, 0.9f, 1);
        private readonly HashSet<Enemy> _aimed = new HashSet<Enemy>();
        private float _left;

        public WhimAbility() : base(UpgradeKind.Whim) { }

        public override void Tick(float dt)
        {
            Vector3 home = Game.Player.Position + new Vector3(Mathf.Cos(Time.time * 2) * 0.8f, 2.5f, Mathf.Sin(Time.time * 2) * 0.8f);
            Game.Fx.Trail(home, Color.HSVToRGB(Mathf.Repeat(Time.time * 0.35f, 1), 0.45f, 1), 0.55f, 0.35f);
            _left -= dt;
            if (_left > 0 || Game.Director.State != GameState.Fighting) return;
            Enemy first = MagicSystem.Nearest(Game.Player.Position, Stats.whimRange);
            if (first == null) return;
            _left = Level.cooldown;
            Game.Fx.Sparkle(home, Star, 18);
            switch (Random.Range(0, 4))
            {
                case 0: Fall(first, false); break;
                case 1:
                    Game.Fx.Bolt(home, first.Center, StormSpell.Bolt, 0.6f);
                    Game.Magic.Blast(first.Position, Stats.whimBlast * 0.5f, Level.damage, 4, 0, StormSpell.Bolt);
                    Game.Magic.Storm.Spread(first, Level.count, Level.damage, Stats.whimRange * 0.6f);
                    Game.Audio.Play(Sfx.SpellBolt, 0.7f, 0.1f);
                    break;
                case 2: Fall(first, true); break;
                default:
                    Game.Magic.Bolts.Spray(Game.Player.Position, Level.count * 2, Level.damage * 0.6f, Star);
                    Game.Audio.Play(Sfx.Crescent, 0.8f, 0.05f);
                    break;
            }
        }

        private void Fall(Enemy target, bool ice)
        {
            _aimed.Clear();
            Color color = ice ? Ice : Star;
            for (int i = 0; i < Level.count && target != null; i++)
            {
                _aimed.Add(target);
                Vector3 at = target.Position;
                Game.Fx.Bolt(at + new Vector3(-3, 11, 3), at, color, 0.35f);
                Game.Magic.Blast(at, Stats.whimBlast, Level.damage, ice ? 0 : 8, i * 0.08f, color);
                if (ice) target.Freeze(Stats.whimFreeze);
                target = MagicSystem.Nearest(at, Stats.whimRange, _aimed);
            }
            Game.Audio.Play(ice ? Sfx.SpellIce : Sfx.SpellFire, 0.7f, 0.1f);
        }

        public override void Clear() => _left = 0;
    }
}
