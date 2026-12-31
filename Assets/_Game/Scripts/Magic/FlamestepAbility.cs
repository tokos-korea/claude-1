using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>회피한 길에 불이 남는다. 불이 겹쳐도 적은 한 번만 덴다.</summary>
    public sealed class FlamestepAbility : Ability
    {
        private struct Step
        {
            public Vector3 At;
            public float Left;
        }

        private static readonly Color Fire = new Color(1, 0.45f, 0.14f);
        private readonly List<Step> _steps = new List<Step>();
        private float _timer;

        public FlamestepAbility() : base(UpgradeKind.Flamestep) { }

        public override void OnDashTick(Vector3 position, bool first)
        {
            if (!first && _steps.Count > 0 && (position - _steps[_steps.Count - 1].At).magnitude < Level.radius * 0.8f) return;
            _steps.Add(new Step { At = position, Left = Level.seconds });
        }

        public override void Tick(float dt)
        {
            for (int i = _steps.Count - 1; i >= 0; i--)
            {
                Step step = _steps[i];
                step.Left -= dt;
                if (step.Left <= 0)
                {
                    _steps.RemoveAt(i);
                    continue;
                }
                _steps[i] = step;
                if (Random.value > dt * 34) continue;
                Vector2 c = Random.insideUnitCircle * Level.radius * 0.8f;
                Game.Fx.Flame(step.At + new Vector3(c.x, 0.1f, c.y), 0.75f);
            }
            _timer -= dt;
            if (_timer > 0) return;
            _timer = Stats.burnTick;
            foreach (Step step in _steps) Game.Fx.Glow(step.At, Level.radius * 2.3f, Stats.burnTick * 1.7f, Fire * 0.3f);
            for (int i = Game.Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Game.Enemies.Count) continue;
                Enemy enemy = Game.Enemies[i];
                if (enemy.Targetable && Inside(enemy)) enemy.TakeHit(Hit.Touch(Level.damage * Stats.burnTick, Vector3.zero));
            }
        }

        private bool Inside(Enemy enemy)
        {
            foreach (Step step in _steps)
                if (CombatMath.Flat(enemy.Position - step.At).magnitude <= Level.radius + enemy.Radius) return true;
            return false;
        }

        public override void Clear() => _steps.Clear();
    }
}
