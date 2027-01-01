using UnityEngine;

namespace Dawn
{
    [CreateAssetMenu(menuName = "Dawn/Upgrade")]
    public sealed class UpgradeDefinition : ScriptableObject
    {
        public UpgradeKind kind;
        public UpgradeSlot slot;
        public string title;
        [TextArea] public string description;
        public Color color = Color.white;
        [Tooltip("켜면 카드에 나오지 않는다")] public bool locked;
        public UpgradeLevel[] levels = System.Array.Empty<UpgradeLevel>();

        [Header("카드에 적는 이름 (비우면 표시하지 않음)")]
        public string countName;
        public string countUnit = "개";
        public string damageName = "피해";
        public string radiusName = "범위";
        public string secondsName;
        public string cooldownName = "재사용";
        public string percentName;

        [Header("합체 조건")]
        public UpgradeKind needsA;
        public UpgradeKind needsB;
        [Min(0), Tooltip("두 능력이 이 단계 이상이어야 카드에 나온다. 0이면 조건 없음")] public int needsLevel;

        public int MaxLevel => levels.Length;
    }
}
