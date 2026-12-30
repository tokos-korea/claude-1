using UnityEngine;

namespace Dawn
{
    public enum UpgradeKind { Damage, Range, Health, Speed, Dash, HealOnKill, BurstGain, Shockwave }

    [CreateAssetMenu(menuName = "Dawn/Upgrade")]
    public sealed class UpgradeDefinition : ScriptableObject
    {
        public UpgradeKind kind;
        public string title;
        [TextArea] public string description;
        [Min(0)] public float value = 0.2f;
        [Min(1)] public int maxStacks = 3;
        public Color color = Color.white;
    }
}
