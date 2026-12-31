using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>불꽃이 주위를 돌며 닿는 적을 태운다.</summary>
    public sealed class OrbitAbility : Ability
    {
        private static readonly Color Fire = new Color(1, 0.62f, 0.28f);
        private readonly Dictionary<Enemy, float> _touched = new Dictionary<Enemy, float>();
        private readonly List<Transform> _flames = new List<Transform>();
        private readonly PropPool _pool;
        private float _angle;
        private float _clock;

        public OrbitAbility(GameConfig config, Transform root) : base(UpgradeKind.Orbit) =>
            _pool = new PropPool("Orbit", new MeshKit(305)
                .Crystal(0.21f, 0.39f, 0.23f, 6, ModelFactory.Rgb("#FF841B", 0.46f), ModelFactory.Rgb("#FFE387", 0.42f))
                .At(new Vector3(0.11f, 0.18f, 0), new Vector3(0, 0, -19))
                .Crystal(0.088f, 0.29f, 0.13f, 4, ModelFactory.Rgb("#FF6214", 0.36f)).Build("Flame"), config.toon, root);

        public override void Tick(float dt)
        {
            while (_flames.Count < Level.count) _flames.Add(_pool.Take());
            _clock += dt;
            _angle += Stats.orbitSpeed * dt;
            for (int i = 0; i < _flames.Count; i++)
            {
                Vector3 offset = Quaternion.Euler(0, _angle + 360f / _flames.Count * i, 0) * Vector3.forward * Level.radius;
                Vector3 p = Game.Player.Position + offset + Vector3.up * (0.8f + Mathf.Sin(_clock * 4 + i * 2) * 0.12f);
                _flames[i].SetPositionAndRotation(p, Quaternion.Euler(0, _clock * 300, 0));
                Game.Fx.Trail(p, Fire * 0.7f, 0.8f, 0.24f);
                if (Game.Director.State != GameState.Fighting) continue;
                for (int k = Game.Enemies.Count - 1; k >= 0; k--)
                {
                    if (k >= Game.Enemies.Count) continue;
                    Enemy enemy = Game.Enemies[k];
                    if (!enemy.Targetable || CombatMath.Flat(enemy.Position - p).magnitude > Stats.orbitSize + enemy.Radius) continue;
                    if (_touched.TryGetValue(enemy, out float last) && _clock - last < Stats.orbitHitGap) continue;
                    _touched[enemy] = _clock;
                    enemy.TakeHit(Hit.Touch(Level.damage, CombatMath.FlatDirection(enemy.Position - Game.Player.Position, offset)));
                }
            }
        }

        public override void OnKill(Enemy enemy) => _touched.Remove(enemy);

        public override void Clear()
        {
            _touched.Clear();
            _flames.Clear();
            _pool.ReturnAll();
        }
    }
}
