using UnityEngine;

namespace Dawn
{
    public enum IslandStyle { Garden, BellTower, Throne }

    [CreateAssetMenu(menuName = "Dawn/Chapter")]
    public sealed class ChapterDefinition : ScriptableObject
    {
        public string title;
        public string subtitle;
        public IslandStyle style;
        public int seed = 1;
        [Range(8, 24)] public float arenaRadius = 14;
        [Range(0, 1), Tooltip("장에 들어올 때 회복하는 체력 비율")] public float healOnEnter = 0.5f;
        public SkyPalette palette = new SkyPalette();
        public WaveDefinition[] waves = System.Array.Empty<WaveDefinition>();
        public bool endsWithBoss;
    }
}
