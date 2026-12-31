using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>가까운 적 쪽으로 꺾어 날아가는 빛. 적이 없으면 곧게 날아가다 사라진다.</summary>
    public sealed class LightBolts
    {
        private struct Bolt
        {
            public Transform Item;
            public Vector3 Position, Direction;
            public Color Color;
            public float Damage, Left;
        }

        private readonly List<Bolt> _bolts = new List<Bolt>();
        private readonly MagicStats _stats;
        private readonly PropPool _pool;

        public LightBolts(GameConfig config, Transform root)
        {
            _stats = config.magic;
            _pool = new PropPool("LightBolts", new MeshKit(308) { Variation = 0 }
                .At(Vector3.zero, new Vector3(90, 0, 0)).Crystal(0.11f, 0.5f, 0.3f, 4, new Color(1, 0.95f, 0.8f, 1)).Build("LightBolt"), config.toon, root);
        }

        public void Fire(Vector3 from, Vector3 direction, float damage, Color color)
        {
            from.y = 0.9f;
            _bolts.Add(new Bolt { Item = _pool.Take(), Position = from, Direction = CombatMath.FlatDirection(direction, Vector3.forward), Damage = damage, Color = color, Left = _stats.boltLife });
        }

        /// <summary>사방으로 고르게 퍼뜨린다.</summary>
        public void Spray(Vector3 from, int count, float damage, Color color)
        {
            float start = Random.value * 360;
            for (int i = 0; i < count; i++) Fire(from, Quaternion.Euler(0, start + i * 360f / count, 0) * Vector3.forward, damage, color);
        }

        public void Tick(float dt)
        {
            for (int i = _bolts.Count - 1; i >= 0; i--)
            {
                Bolt bolt = _bolts[i];
                bolt.Left -= dt;
                Enemy target = MagicSystem.Nearest(bolt.Position, _stats.boltRange);
                if (target != null)
                {
                    Vector3 to = CombatMath.Flat(target.Position - bolt.Position);
                    bolt.Direction = Vector3.RotateTowards(bolt.Direction, to.normalized, _stats.boltTurn * Mathf.Deg2Rad * dt, 0);
                    if (to.magnitude < target.Radius + _stats.boltSpeed * dt)
                    {
                        Remove(i);
                        target.TakeHit(Hit.Spell(bolt.Damage, bolt.Direction, _stats.boltKnockback));
                        Game.Audio.Play(Sfx.Hit, 0.35f, 0.25f);
                        continue;
                    }
                }
                if (bolt.Left <= 0)
                {
                    Game.Fx.Sparkle(bolt.Position, bolt.Color, 3);
                    Remove(i);
                    continue;
                }
                bolt.Position += bolt.Direction * (_stats.boltSpeed * dt);
                bolt.Item.SetPositionAndRotation(bolt.Position, Quaternion.LookRotation(bolt.Direction));
                Game.Fx.Trail(bolt.Position, bolt.Color * 0.7f, 0.42f, 0.16f);
                _bolts[i] = bolt;
            }
        }

        private void Remove(int index)
        {
            PropPool.Return(_bolts[index].Item);
            _bolts.RemoveAt(index);
        }

        public void Clear()
        {
            _bolts.Clear();
            _pool.ReturnAll();
        }
    }
}
