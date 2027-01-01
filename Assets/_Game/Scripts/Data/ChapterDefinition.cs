using UnityEngine;

namespace Dawn
{
    public enum IslandStyle { Garden, BellTower, Throne, Dunes, Frost, Grove }

    [CreateAssetMenu(menuName = "Dawn/Chapter")]
    public sealed class ChapterDefinition : ScriptableObject
    {
        public string title;
        public string subtitle;
        public IslandStyle style;
        public int seed = 1;
        [Range(8, 24)] public float arenaRadius = 14;
        [Min(1), Tooltip("바닥 함정 예고 시간(초)")] public float trapWarning = 1.55f;
        [Min(3), Tooltip("바닥 함정이 다시 충전되는 시간(초)")] public float trapRecovery = 7;
        [Range(1, 2.5f), Tooltip("기본 함정 반경")] public float trapRadius = 1.65f;
        [Range(1, 3), Tooltip("적의 공격 패턴 단계")] public int threat = 1;
        [Min(1), Tooltip("동시에 공격할 수 있는 적 수")] public int maxAttackers = 4;
        [Min(0.5f), Tooltip("공격 빈도. 2면 쉬는 시간이 절반이 된다")] public float attackRate = 1;
        [Min(1), Tooltip("보스가 아닌 적의 체력 배수. 능력이 쌓인 뒤에도 공격할 틈을 준다")] public float enemyHealth = 1;
        public SkyPalette palette = new SkyPalette();
        public WaveDefinition[] waves = System.Array.Empty<WaveDefinition>();
        [Min(0), Tooltip("이만큼 이긴 뒤에 쓰러지면 섬의 처음이 아니라 여기서 다시 시작한다")] public int checkpoint = 3;
        public bool endsWithBoss;
        public EnemyKind boss = EnemyKind.Boss;
    }
}
