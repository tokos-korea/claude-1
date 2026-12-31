using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>번개가 적에서 적으로 튄다.</summary>
    public sealed class StormSpell : Spell
    {
        private sealed class Chain
        {
            public readonly HashSet<Enemy> Visited = new HashSet<Enemy>();
            public Vector3 From;
            public float Damage, Hop, Timer;
            public int Left;
        }

        public static readonly Color Bolt = new Color(0.65f, 0.75f, 1);
        private readonly List<Chain> _chains = new List<Chain>();

        public StormSpell() : base(UpgradeKind.Storm) { }

        public override bool Running => Owned || _chains.Count > 0;

        protected override void Cast(Vector3 aim)
        {
            Game.Audio.Play(Sfx.SpellBolt);
            Game.Camera.Shake(0.4f);
            Game.Screen.Flash(0.25f);
            Vector3 hand = Game.Player.Position + Vector3.up * 1.5f;
            Enemy first = MagicSystem.Nearest(aim, Stats.stormFirstRange);
            if (first == null)
            {
                Game.Fx.Bolt(hand, aim, Bolt, 0.5f);
                Game.Fx.Blast(aim, 1.2f, Bolt);
                return;
            }
            var chain = new Chain { From = hand, Damage = Level.damage, Hop = Mathf.Max(Level.radius, Stats.stormFirstRange), Left = Level.count };
            Strike(chain, first);
            chain.Hop = Level.radius;
            _chains.Add(chain);
        }

        /// <summary>다른 능력이 이 적에게서 번개를 이어 갈 때 쓴다.</summary>
        public void Spread(Enemy from, int count, float damage, float hop)
        {
            var chain = new Chain { From = from.Center, Damage = damage, Hop = hop, Left = count, Timer = Stats.stormHop };
            chain.Visited.Add(from);
            _chains.Add(chain);
        }

        private static void Strike(Chain chain, Enemy enemy)
        {
            chain.Visited.Add(enemy);
            chain.Left--;
            chain.Timer = Stats.stormHop;
            Vector3 at = enemy.Center;
            Game.Fx.Bolt(chain.From, at, Bolt, 0.42f);
            Game.Fx.Sparkle(at, Bolt, 9);
            Game.Fx.Light(at, Bolt, 14);
            Vector3 direction = CombatMath.FlatDirection(at - chain.From, Vector3.forward);
            chain.From = at;
            enemy.TakeHit(Hit.Spell(chain.Damage, direction, Stats.stormKnockback));
        }

        public override void Tick(float dt)
        {
            for (int i = _chains.Count - 1; i >= 0; i--)
            {
                Chain chain = _chains[i];
                chain.Timer -= dt;
                if (chain.Timer > 0) continue;
                Enemy next = chain.Left > 0 ? MagicSystem.Nearest(chain.From, chain.Hop, chain.Visited) : null;
                if (next == null) _chains.RemoveAt(i);
                else
                {
                    Game.Audio.Play(Sfx.Zap, 0.5f, 0.2f);
                    Strike(chain, next);
                }
            }
        }

        public override void Clear() => _chains.Clear();
    }
}
