using UnityEngine;
using UnityEngine.Rendering;

namespace Dawn
{
    [CreateAssetMenu(menuName = "Dawn/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        public PlayerStats player;
        public MagicStats magic;
        public BossStats[] bosses = System.Array.Empty<BossStats>();
        public FeelSettings feel;
        public ChatSettings chat;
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

        public BossStats Boss(EnemyKind kind)
        {
            foreach (BossStats boss in bosses)
                if (boss.kind == kind) return boss;
            throw new System.ArgumentException($"{kind} 보스 데이터가 없습니다.");
        }

        public bool IsBoss(EnemyKind kind)
        {
            foreach (BossStats boss in bosses)
                if (boss.kind == kind) return true;
            return false;
        }

        public UpgradeDefinition Upgrade(UpgradeKind kind)
        {
            foreach (UpgradeDefinition upgrade in upgrades)
                if (upgrade.kind == kind) return upgrade;
            throw new System.ArgumentException($"{kind} 능력 데이터가 없습니다.");
        }

        public EnemyDefinition Enemy(EnemyKind kind)
        {
            foreach (EnemyDefinition enemy in enemies)
                if (enemy.kind == kind) return enemy;
            throw new System.ArgumentException($"{kind} 적 데이터가 없습니다.");
        }
    }
}
