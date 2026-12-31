using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>벤 적에게 별이 새겨지고, 세 번째 베기에 모두 터진다. count는 한 번에 새기는 수다.</summary>
    public sealed class MarkAbility : Ability
    {
        private struct Mark
        {
            public Enemy Enemy;
            public Transform Star;
            public int Count;
        }

        private static readonly Color Star = new Color(1, 0.72f, 0.9f);
        private readonly List<Mark> _marks = new List<Mark>();
        private readonly PropPool _stars;

        public MarkAbility(GameConfig config, Transform root) : base(UpgradeKind.Mark)
        {
            var kit = new MeshKit(310) { Variation = 0 };
            for (int i = 0; i < 3; i++) kit.At(Vector3.zero, new Vector3(0, 0, i * 60)).Crystal(0.1f, 0.42f, 0.42f, 4, new Color(1, 0.72f, 0.9f, 1));
            _stars = new PropPool("Marks", kit.Build("Mark"), config.toon, root);
        }

        public override void OnHit(Enemy enemy)
        {
            if (enemy.Health.Dead) return;
            Game.Fx.Sparkle(enemy.Center + Vector3.up * 0.8f, Star, 4);
            for (int i = 0; i < _marks.Count; i++)
            {
                if (_marks[i].Enemy != enemy) continue;
                Mark mark = _marks[i];
                mark.Count += Level.count;
                _marks[i] = mark;
                return;
            }
            _marks.Add(new Mark { Enemy = enemy, Star = _stars.Take(), Count = Level.count });
        }

        public override void OnHeavySwing(Vector3 origin, Vector3 direction)
        {
            if (_marks.Count == 0) return;
            for (int i = _marks.Count - 1; i >= 0; i--)
            {
                Mark mark = _marks[i];
                PropPool.Return(mark.Star);
                Game.Magic.Blast(mark.Enemy.Position, Level.radius, Level.damage * mark.Count, Stats.markKnockback, Stats.markDelay, Star);
            }
            _marks.Clear();
            Game.Audio.Play(Sfx.Perfect, 0.5f, 0.1f);
        }

        public override void Tick(float dt)
        {
            Quaternion face = Game.Camera.Camera.transform.rotation;
            for (int i = _marks.Count - 1; i >= 0; i--)
            {
                Mark mark = _marks[i];
                if (mark.Enemy.Health.Dead || mark.Enemy.Finished)
                {
                    PropPool.Return(mark.Star);
                    _marks.RemoveAt(i);
                    continue;
                }
                mark.Star.SetPositionAndRotation(mark.Enemy.Center + Vector3.up * 1.15f, face * Quaternion.Euler(0, 0, Time.time * 140));
                mark.Star.localScale = Vector3.one * Mathf.Min(1.7f, 0.6f + mark.Count * 0.2f);
            }
        }

        public override void Clear()
        {
            _marks.Clear();
            _stars.ReturnAll();
        }
    }
}
