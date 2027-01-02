using System;
using System.Collections.Generic;

namespace Dawn
{
    /// <summary>한 판 동안 변하는 값. 원본 ScriptableObject는 건드리지 않는다.</summary>
    public sealed class RunState
    {
        private readonly Dictionary<UpgradeKind, int> _levels = new Dictionary<UpgradeKind, int>();
        private readonly List<UpgradeDefinition> _owned = new List<UpgradeDefinition>();
        private readonly FeelSettings _feel;
        private readonly int _maxSpells;
        private float _chainTimer;

        public int Score { get; private set; }
        public int Chain { get; private set; }
        public int BestChain { get; private set; }
        public int Kills { get; private set; }
        public int Deaths { get; set; }
        public int HurtCount { get; set; }
        public int PerfectDodges { get; set; }
        public int Parries { get; set; }
        public float PlayTime { get; set; }

        public RunState(FeelSettings feel, int maxSpells)
        {
            _feel = feel;
            _maxSpells = maxSpells;
        }

        public int Multiplier => Math.Min(_feel.maxMultiplier, 1 + Chain / _feel.hitsPerMultiplier);
        public float ChainRatio => Chain == 0 ? 0 : _chainTimer / _feel.chainWindow;

        /// <summary>얻은 순서대로 늘어놓은 능력.</summary>
        public IReadOnlyList<UpgradeDefinition> Owned => _owned;
        public int Level(UpgradeKind kind) => _levels.TryGetValue(kind, out int n) ? n : 0;

        public int SpellCount
        {
            get
            {
                int count = 0;
                foreach (UpgradeDefinition upgrade in _owned)
                    if (upgrade.slot == UpgradeSlot.Spell) count++;
                return count;
            }
        }

        /// <summary>slot번째로 얻은 마법. 칸이 비었으면 null.</summary>
        public UpgradeDefinition SpellAt(int slot)
        {
            foreach (UpgradeDefinition upgrade in _owned)
                if (upgrade.slot == UpgradeSlot.Spell && slot-- == 0) return upgrade;
            return null;
        }

        /// <summary>이 마법을 쓰는 칸. 아직 없으면 얻었을 때 들어갈 칸.</summary>
        public int SpellSlot(UpgradeKind kind)
        {
            int slot = 0;
            foreach (UpgradeDefinition upgrade in _owned)
            {
                if (upgrade.slot != UpgradeSlot.Spell) continue;
                if (upgrade.kind == kind) return slot;
                slot++;
            }
            return slot;
        }

        /// <summary>지금 단계의 수치. 없으면 null.</summary>
        public UpgradeLevel Current(UpgradeKind kind)
        {
            foreach (UpgradeDefinition upgrade in _owned)
                if (upgrade.kind == kind) return upgrade.levels[_levels[kind] - 1];
            return null;
        }

        /// <summary>능력을 더한 평타의 길이, 각도, 피해.</summary>
        public float SwordRange(AttackStep step) => step.range * (1 + (Current(UpgradeKind.Reach)?.percent ?? 0) / 100);

        public float SwordArc(AttackStep step) => Math.Min(360, step.arc + (Current(UpgradeKind.Reach)?.count ?? 0));

        public float SwordDamage(AttackStep step) => step.damage * (1 + (Current(UpgradeKind.Edge)?.percent ?? 0) / 100);

        public void Take(UpgradeDefinition upgrade)
        {
            int level = Level(upgrade.kind);
            if (level >= upgrade.MaxLevel || !HasRoom(upgrade)) return;
            if (level == 0) _owned.Add(upgrade);
            _levels[upgrade.kind] = level + 1;
        }

        private bool HasRoom(UpgradeDefinition upgrade) =>
            upgrade.slot != UpgradeSlot.Spell || Level(upgrade.kind) > 0 || SpellCount < _maxSpells;

        public bool CanTake(UpgradeDefinition upgrade) =>
            !upgrade.locked && Level(upgrade.kind) < upgrade.MaxLevel && HasRoom(upgrade) &&
            (upgrade.needsLevel <= 0 || (Level(upgrade.needsA) >= upgrade.needsLevel && Level(upgrade.needsB) >= upgrade.needsLevel));

        /// <summary>
        /// 겹치지 않게 고른다. 조건을 채운 합체 능력은 처음 한 번 반드시 나온다.
        /// 종류가 많아도 단계를 올릴 수 있게, 이미 가진 능력도 하나는 나온다.
        /// </summary>
        public List<UpgradeDefinition> Offer(IReadOnlyList<UpgradeDefinition> pool, int count, Random random)
        {
            var open = new List<UpgradeDefinition>();
            foreach (UpgradeDefinition upgrade in pool)
                if (CanTake(upgrade)) open.Add(upgrade);

            Shuffle(open, random);

            var offer = new List<UpgradeDefinition>();
            Move(open, offer, u => u.needsLevel > 0 && Level(u.kind) == 0);
            Move(open, offer, u => Level(u.kind) > 0);
            while (offer.Count < count && open.Count > 0) Move(open, offer, u => true);
            Shuffle(offer, random);
            return offer;
        }

        private static void Move(List<UpgradeDefinition> from, List<UpgradeDefinition> to, Predicate<UpgradeDefinition> match)
        {
            int index = from.FindIndex(match);
            if (index < 0) return;
            to.Add(from[index]);
            from.RemoveAt(index);
        }

        private static void Shuffle(List<UpgradeDefinition> items, Random random)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }

        public void RegisterHit()
        {
            Chain++;
            BestChain = Math.Max(BestChain, Chain);
            _chainTimer = _feel.chainWindow;
        }

        public int RegisterKill(int baseScore)
        {
            int gained = baseScore * Multiplier;
            Kills++;
            Score += gained;
            return gained;
        }

        public void BreakChain()
        {
            Chain = 0;
            _chainTimer = 0;
        }

        public void Tick(float dt)
        {
            PlayTime += dt;
            if (Chain == 0) return;
            _chainTimer -= dt;
            if (_chainTimer <= 0) BreakChain();
        }
    }
}
