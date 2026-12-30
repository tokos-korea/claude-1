using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>주위의 적과 탄을 얼린다.</summary>
    public sealed class FrostSpell : Spell
    {
        private struct Spike
        {
            public Transform Item;
            public float Time, Life, Size;
        }

        private static readonly Color Ice = new Color(0.55f, 0.88f, 1);
        private readonly List<Spike> _spikes = new List<Spike>();
        private readonly PropPool _pool;

        public FrostSpell(GameConfig config, Transform root) : base(UpgradeKind.Frost) =>
            _pool = new PropPool("Ice", new MeshKit(302).Crystal(0.24f, 1.5f, 0.2f, 5, new Color(0.2f, 0.5f, 0.85f, 0.06f), new Color(0.4f, 0.75f, 1, 0.16f)).Build("Ice"), config.toon, root);

        protected override void Cast(Vector3 aim)
        {
            Vector3 center = Game.Player.Position;
            float radius = Level.radius;
            Game.Fx.Wave(center, 0, radius, Ice);
            Game.Fx.Blast(center, radius, Ice);
            Game.Camera.Shake(0.45f);
            Game.Screen.Pulse(0.5f);
            Game.Audio.Play(Sfx.SpellIce);
            Game.Projectiles.Cut(center, Vector3.forward, radius, 360);
            int count = Mathf.RoundToInt(radius * 5);
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2;
                float r = radius * Random.Range(0.55f, 0.98f);
                Transform item = _pool.Take();
                item.SetPositionAndRotation(center + new Vector3(Mathf.Cos(a) * r, -0.1f, Mathf.Sin(a) * r), Quaternion.Euler(Mathf.Sin(a) * 28, Random.Range(0, 360), -Mathf.Cos(a) * 28));
                item.localScale = Vector3.zero;
                _spikes.Add(new Spike { Item = item, Life = Level.seconds * Random.Range(0.7f, 1), Size = Random.Range(0.4f, 0.8f) });
            }
            for (int i = Game.Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Game.Enemies.Count) continue;
                Enemy enemy = Game.Enemies[i];
                Vector3 to = CombatMath.Flat(enemy.Position - center);
                if (!enemy.Targetable || to.magnitude > radius + enemy.Radius) continue;
                enemy.TakeHit(Hit.Spell(Level.damage, CombatMath.FlatDirection(to, Vector3.forward), 0));
                enemy.Freeze(Level.seconds);
            }
        }

        public override void Tick(float dt)
        {
            for (int i = _spikes.Count - 1; i >= 0; i--)
            {
                Spike spike = _spikes[i];
                spike.Time += dt;
                if (spike.Time >= spike.Life)
                {
                    PropPool.Return(spike.Item);
                    _spikes.RemoveAt(i);
                    continue;
                }
                spike.Item.localScale = Vector3.one * (spike.Size * CombatMath.EaseOut(spike.Time * 9) * Mathf.Clamp01((spike.Life - spike.Time) * 5));
                _spikes[i] = spike;
            }
        }

        public override void Clear()
        {
            _spikes.Clear();
            _pool.ReturnAll();
        }
    }
}
