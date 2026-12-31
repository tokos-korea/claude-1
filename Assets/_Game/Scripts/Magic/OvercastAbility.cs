using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>마법을 count번 쓸 때마다 같은 마법이 한 번 더 나간다. 재사용이 빨라지는 효과는 MagicSystem이 계산한다.</summary>
    public sealed class OvercastAbility : Ability
    {
        private struct Pending
        {
            public Spell Spell;
            public Vector3 Aim;
            public float Left;
        }

        private static readonly Color Ink = new Color(0.8f, 0.7f, 1);
        private readonly List<Pending> _pending = new List<Pending>();
        private int _casts;

        public OvercastAbility() : base(UpgradeKind.Overcast) { }

        public override void OnCast(Spell spell, Vector3 aim)
        {
            if (++_casts < Level.count) return;
            _casts = 0;
            _pending.Add(new Pending { Spell = spell, Aim = aim, Left = Stats.overcastDelay });
            Game.Fx.Ring(Game.Player.Position, 3.5f, Stats.overcastDelay, Ink);
        }

        public override void Tick(float dt)
        {
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                Pending pending = _pending[i];
                pending.Left -= dt;
                _pending[i] = pending;
                if (pending.Left > 0) continue;
                _pending.RemoveAt(i);
                Game.Ui.Numbers.Text(Game.Player.Position + Vector3.up * 2.4f, "한 번 더", Ink, 34);
                pending.Spell.Repeat(pending.Aim);
            }
        }

        public override void Clear()
        {
            _pending.Clear();
            _casts = 0;
        }
    }
}
