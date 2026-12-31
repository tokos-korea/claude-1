using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>마무리 일격이 날아가는 초승달을 만든다.</summary>
    public sealed class CrescentAbility : Ability
    {
        private sealed class Moon
        {
            public readonly HashSet<Enemy> Hit = new HashSet<Enemy>();
            public Transform Item;
            public Vector3 Position, Direction;
            public float Travel, Radius, Damage;
        }

        private static readonly Color Gold = new Color(1, 0.8f, 0.42f);
        private readonly List<Moon> _moons = new List<Moon>();
        private readonly PropPool _pool;

        public CrescentAbility(GameConfig config, Transform root) : base(UpgradeKind.Crescent)
        {
            var kit = new MeshKit(304) { Variation = 0 };
            for (int i = 0; i < 12; i++)
            {
                // 가운데가 두껍고 끝이 가는 초승달
                float a = 22 + i * 136f / 12, b = a + 136f / 12;
                float thick = Mathf.Sin((i + 0.5f) / 12 * Mathf.PI);
                kit.At(new Vector3(0, 0, -0.55f)).FlatRing(1 - 0.42f * thick, 1, 1, new Color(1, 0.82f, 0.5f, 1), a, b);
            }
            _pool = new PropPool("Crescents", kit.Build("Crescent"), config.toon, root);
        }

        public override void OnHeavySwing(Vector3 origin, Vector3 direction)
        {
            int count = Level.count;
            for (int i = 0; i < count; i++)
                Launch(origin, Quaternion.Euler(0, (i - (count - 1) * 0.5f) * Stats.crescentSpread, 0) * direction, Level.radius, Level.damage);
            Game.Audio.Play(Sfx.Crescent, 0.7f, 0.08f);
        }

        public override bool Running => _moons.Count > 0;

        /// <summary>다른 능력이 같은 칼날을 날릴 때도 쓴다.</summary>
        public void Launch(Vector3 origin, Vector3 direction, float radius, float damage)
        {
            Transform item = _pool.Take();
            item.localScale = Vector3.one * radius;
            _moons.Add(new Moon { Item = item, Position = origin + direction * 0.8f, Direction = direction, Radius = radius, Damage = damage });
        }

        public override void Tick(float dt)
        {
            for (int i = _moons.Count - 1; i >= 0; i--)
            {
                Moon moon = _moons[i];
                float step = Stats.crescentSpeed * dt;
                moon.Position += moon.Direction * step;
                moon.Travel += step;
                moon.Item.SetPositionAndRotation(moon.Position + Vector3.up * 0.85f, Quaternion.LookRotation(moon.Direction));
                Vector3 side = Vector3.Cross(Vector3.up, moon.Direction) * (moon.Radius * 0.7f);
                Game.Fx.Trail(moon.Position + side + Vector3.up * 0.85f, Gold * 0.6f, 0.5f, 0.16f);
                Game.Fx.Trail(moon.Position - side + Vector3.up * 0.85f, Gold * 0.6f, 0.5f, 0.16f);
                for (int k = Game.Enemies.Count - 1; k >= 0; k--)
                {
                    if (k >= Game.Enemies.Count) continue;
                    Enemy enemy = Game.Enemies[k];
                    if (!enemy.Targetable || moon.Hit.Contains(enemy)) continue;
                    if (CombatMath.Flat(enemy.Position - moon.Position).magnitude > moon.Radius * 0.85f + enemy.Radius) continue;
                    moon.Hit.Add(enemy);
                    enemy.TakeHit(Hit.Spell(moon.Damage, moon.Direction, Stats.crescentKnockback));
                    Game.Audio.Play(Sfx.Hit, 0.5f, 0.15f);
                }
                if (moon.Travel < Stats.crescentReach) continue;
                PropPool.Return(moon.Item);
                Game.Fx.Sparkle(moon.Position + Vector3.up * 0.85f, Gold, 6);
                _moons.RemoveAt(i);
            }
        }

        public override void Clear()
        {
            _moons.Clear();
            _pool.ReturnAll();
        }
    }
}
