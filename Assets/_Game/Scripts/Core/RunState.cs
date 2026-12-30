using System;
using System.Collections.Generic;

namespace Dawn
{
    /// <summary>한 판 동안 변하는 값. 원본 ScriptableObject는 건드리지 않는다.</summary>
    public sealed class RunState
    {
        private readonly Dictionary<UpgradeKind, int> _stacks = new Dictionary<UpgradeKind, int>();
        private readonly Dictionary<UpgradeKind, float> _values = new Dictionary<UpgradeKind, float>();
        private readonly FeelSettings _feel;
        private float _chainTimer;

        public int Score { get; private set; }
        public int Chain { get; private set; }
        public int BestChain { get; private set; }
        public int Kills { get; private set; }
        public int Deaths { get; set; }
        public int PerfectDodges { get; set; }
        public float PlayTime { get; set; }

        public RunState(FeelSettings feel) => _feel = feel;

        public int Multiplier => Math.Min(_feel.maxMultiplier, 1 + Chain / _feel.hitsPerMultiplier);
        public float ChainRatio => Chain == 0 ? 0 : _chainTimer / _feel.chainWindow;

        public float DamageFactor => 1 + Value(UpgradeKind.Damage);
        public float RangeFactor => 1 + Value(UpgradeKind.Range);
        public float SpeedFactor => 1 + Value(UpgradeKind.Speed);
        public float BurstFactor => 1 + Value(UpgradeKind.BurstGain);
        public float HealOnKill => Value(UpgradeKind.HealOnKill);
        public float Shockwave => Value(UpgradeKind.Shockwave);
        public int ExtraDashes => (int)Value(UpgradeKind.Dash);

        public int Stacks(UpgradeKind kind) => _stacks.TryGetValue(kind, out int n) ? n : 0;
        private float Value(UpgradeKind kind) => _values.TryGetValue(kind, out float v) ? v : 0;

        public void Take(UpgradeDefinition upgrade)
        {
            _stacks[upgrade.kind] = Stacks(upgrade.kind) + 1;
            _values[upgrade.kind] = Value(upgrade.kind) + upgrade.value;
        }

        public List<UpgradeDefinition> Offer(IReadOnlyList<UpgradeDefinition> pool, int count, Random random)
        {
            var open = new List<UpgradeDefinition>();
            foreach (UpgradeDefinition upgrade in pool)
                if (Stacks(upgrade.kind) < upgrade.maxStacks) open.Add(upgrade);

            for (int i = open.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (open[i], open[j]) = (open[j], open[i]);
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
