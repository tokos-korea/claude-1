using UnityEngine;

namespace Dawn
{
    [CreateAssetMenu(menuName = "Dawn/Boss Stats")]
    public sealed class BossStats : ScriptableObject
    {
        public EnemyKind kind = EnemyKind.Boss;
        public string subtitle;
        public string phaseTwoText;
        [Tooltip("1단계에서 되풀이하는 공격 순서")] public BossPattern[] phaseOne = { BossPattern.Leap };
        [Tooltip("2단계에서 되풀이하는 공격 순서")] public BossPattern[] phaseTwo = { BossPattern.Leap };
        [Range(0.1f, 0.9f), Tooltip("이 체력 비율부터 2단계")] public float phaseTwoAt = 0.5f;
        [Min(1), Tooltip("2단계 행동 속도 배율")] public float phaseTwoSpeed = 1.3f;
        [Min(0)] public float introTime = 3.2f;
        [Min(0)] public float phaseChangeTime = 1.8f;
        [Min(0)] public float deathTime = 3.4f;
        [Min(0)] public float restAfterPattern = 0.6f;

        [Header("내려치기")]
        [Min(1)] public int leaps = 1;
        [Min(1)] public float slamRadius = 4.2f;
        [Min(1)] public float slamRange = 5.5f;
        [Min(0.1f)] public float slamWindup = 0.85f;
        [Min(0)] public float slamRecover = 0.9f;
        [Min(0), Tooltip("2단계에서 플레이어 발밑에 이어지는 폭발 수")] public int eruptions = 3;
        [Min(0.5f)] public float eruptionRadius = 2.3f;
        [Min(0.1f)] public float eruptionDelay = 0.75f;
        [Min(0.05f)] public float eruptionInterval = 0.4f;

        [Header("연속 돌진")]
        [Min(1)] public int chargeCount = 3;
        [Min(1)] public float chargeSpeed = 30;
        [Min(1)] public float chargeLength = 15;
        [Min(0.1f)] public float chargeWidth = 1.7f;
        [Min(0.1f)] public float chargeWindup = 0.75f;

        [Header("원형 탄막")]
        [Min(1)] public int volleys = 4;
        [Min(1)] public int orbsPerVolley = 14;
        [Min(0.1f), Tooltip("탄이 날아갈 길을 보여 주는 시간 (초)")] public float volleyWindup = 0.65f;
        [Min(0.05f)] public float volleyInterval = 0.25f;
        [Min(1)] public float orbSpeed = 7.5f;

        [Header("퍼지는 고리")]
        [Min(1)] public int rings = 4;
        [Min(0.5f)] public float ringWidth = 3.4f;
        [Min(0.1f)] public float ringWindup = 1.05f;
        [Min(0.05f)] public float ringInterval = 0.5f;
        [Min(1)] public int ringWaves = 2;

        [Header("빛줄기")]
        [Min(1), Tooltip("보스를 지나는 직선 수")] public int beamLines = 2;
        [Min(1)] public int beamWaves = 3;
        [Min(0.1f)] public float beamWidth = 0.9f;
        [Min(0.1f)] public float beamWindup = 0.85f;
        [Min(0.05f)] public float beamInterval = 0.7f;

        [Header("쏟아지는 폭발")]
        [Min(1)] public int rainCount = 12;
        [Min(0.5f)] public float rainRadius = 2;
        [Min(0.1f)] public float rainWindup = 0.95f;
        [Min(0.02f)] public float rainInterval = 0.13f;

        [Header("균열")]
        [Min(1)] public int crackLanes = 3;
        [Min(1)] public int crackSteps = 5;
        [Range(5, 90)] public float crackAngle = 32;
        [Min(0.5f)] public float crackRadius = 1.6f;
        [Min(0.5f)] public float crackGap = 2.5f;
        [Min(0.1f)] public float crackWindup = 0.75f;
        [Min(0.02f)] public float crackInterval = 0.12f;

        [Header("소환")]
        public EnemyKind summonKind = EnemyKind.Shade;
        [Min(0)] public int summonCount = 3;
    }
}
