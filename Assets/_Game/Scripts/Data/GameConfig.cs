using UnityEngine;
using UnityEngine.Rendering;

namespace Dawn
{
    [CreateAssetMenu(menuName = "Dawn/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        public PlayerStats player;
        public BossStats boss;
        public FeelSettings feel;
        public EnemyDefinition[] enemies = System.Array.Empty<EnemyDefinition>();
        public ChapterDefinition[] chapters = System.Array.Empty<ChapterDefinition>();
        public UpgradeDefinition[] upgrades = System.Array.Empty<UpgradeDefinition>();
        public SkyPalette endingPalette = new SkyPalette();

        [Header("재질")]
        public Material toon;
        public Material grass;
        public Material glowSolid;
        public Material glowDisc;
        public Material glowRing;
        public Material glowSpark;
        public Material glowBeam;
        public Material slash;
        public Material telegraph;
        public Material sky;
        public Material cloudSea;
        public VolumeProfile volume;

        public EnemyDefinition Enemy(EnemyKind kind)
        {
            foreach (EnemyDefinition enemy in enemies)
                if (enemy.kind == kind) return enemy;
            throw new System.ArgumentException($"{kind} 적 데이터가 없습니다.");
        }
    }
}
