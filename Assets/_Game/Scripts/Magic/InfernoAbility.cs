using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>합체: 유성 + 불씨. 유성이 떨어진 자리가 불바다가 된다.</summary>
    public sealed class InfernoAbility : Ability
    {
        private struct Pool
        {
            public Vector3 Center;
            public float Left, Tick;
        }

        private static readonly Color Fire = new Color(1, 0.42f, 0.12f);
        private readonly List<Pool> _pools = new List<Pool>();

        public InfernoAbility() : base(UpgradeKind.Inferno) { }

        public void Ignite(Vector3 at) => _pools.Add(new Pool { Center = at, Left = Level.seconds });

        public override void Tick(float dt)
        {
            for (int i = _pools.Count - 1; i >= 0; i--)
            {
                Pool pool = _pools[i];
                pool.Left -= dt;
                pool.Tick -= dt;
                for (int k = 0; k < 2; k++)
                {
                    Vector2 c = Random.insideUnitCircle * Level.radius;
                    Game.Fx.Flame(pool.Center + new Vector3(c.x, 0.1f, c.y), 0.9f);
                }
                if (pool.Tick <= 0)
                {
                    pool.Tick = Stats.burnTick;
                    Game.Fx.Glow(pool.Center, Level.radius * 2.4f, Stats.burnTick * 1.8f, Fire * 0.35f);
                    Burn(pool.Center);
                }
                if (pool.Left <= 0) _pools.RemoveAt(i);
                else _pools[i] = pool;
            }
        }

        private void Burn(Vector3 center)
        {
            for (int i = Game.Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Game.Enemies.Count) continue;
                Enemy enemy = Game.Enemies[i];
                if (!enemy.Targetable || CombatMath.Flat(enemy.Position - center).magnitude > Level.radius + enemy.Radius) continue;
                enemy.Ignite(Level.damage, 1);
                enemy.TakeHit(Hit.Touch(Level.damage * Stats.burnTick, Vector3.zero));
            }
        }

        public override void Clear() => _pools.Clear();
    }
}
