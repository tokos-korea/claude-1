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
        private float _chainTimer;

        public int Score { get; private set; }
        public int Chain { get; private set; }
        public int BestChain { get; private set; }
        public int Kills { get; private set; }
        public int Deaths { get; set; }
        public int HurtCount { get; set; }
        public int PerfectDodges { get; set; }
        public float PlayTime { get; set; }

        public RunState(FeelSettings feel) => _feel = feel;

        public int Multiplier => Math.Min(_feel.maxMultiplier, 1 + Chain / _feel.hitsPerMultiplier);
        public float ChainRatio => Chain == 0 ? 0 : _chainTimer / _feel.chainWindow;

        /// <summary>얻은 순서대로 늘어놓은 능력.</summary>
        public IReadOnlyList<UpgradeDefinition> Owned => _owned;
        public int Level(UpgradeKind kind) => _levels.TryGetValue(kind, out int n) ? n : 0;

        /// <summary>지금 단계의 수치. 없으면 null.</summary>
        public UpgradeLevel Current(UpgradeKind kind)
        {
            foreach (UpgradeDefinition upgrade in _owned)
                if (upgrade.kind == kind) return upgrade.levels[_levels[kind] - 1];
            return null;
        }

        public void Take(UpgradeDefinition upgrade)
        {
            int level = Level(upgrade.kind);
            if (level >= upgrade.MaxLevel) return;
            if (level == 0) _owned.Add(upgrade);
            _levels[upgrade.kind] = level + 1;
        }

        public bool CanTake(UpgradeDefinition upgrade) =>
            Level(upgrade.kind) < upgrade.MaxLevel &&
            (upgrade.needsLevel <= 0 || (Level(upgrade.needsA) >= upgrade.needsLevel && Level(upgrade.needsB) >= upgrade.needsLevel));

        /// <summary>겹치지 않게 고른다. 조건을 채운 합체 능력은 처음 한 번 반드시 나온다.</summary>
        public List<UpgradeDefinition> Offer(IReadOnlyList<UpgradeDefinition> pool, int count, Random random)
        {
            var open = new List<UpgradeDefinition>();
            foreach (UpgradeDefinition upgrade in pool)
                if (CanTake(upgrade)) open.Add(upgrade);

            for (int i = open.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (open[i], open[j]) = (open[j], open[i]);
            }
            int fusion = open.FindIndex(u => u.needsLevel > 0 && Level(u.kind) == 0);
            if (fusion >= count)
            {
                UpgradeDefinition moved = open[fusion];
                open.RemoveAt(fusion);
                open.Insert(0, moved);
            }
            if (open.Count > count) open.RemoveRange(count, open.Count - count);
            return open;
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
