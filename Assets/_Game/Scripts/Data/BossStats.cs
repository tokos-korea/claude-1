using UnityEngine;

namespace Dawn
{
    [CreateAssetMenu(menuName = "Dawn/Boss Stats")]
    public sealed class BossStats : ScriptableObject
    {
        [Range(0.1f, 0.9f), Tooltip("이 체력 비율부터 2단계")] public float phaseTwoAt = 0.5f;
        [Min(1), Tooltip("2단계 행동 속도 배율")] public float phaseTwoSpeed = 1.3f;
        [Min(0)] public float introTime = 3.2f;
        [Min(0)] public float phaseChangeTime = 1.8f;
        [Min(0)] public float deathTime = 3.4f;

        [Header("내려치기")]
        [Min(1)] public float slamRadius = 4.2f;
        [Min(1)] public float slamRange = 5.5f;
        [Min(0.1f)] public float slamWindup = 0.85f;
        [Min(0)] public float slamRecover = 1.1f;
        [Min(0), Tooltip("2단계에서 플레이어 발밑에 이어지는 폭발 수")] public int eruptions = 3;
        [Min(0.5f)] public float eruptionRadius = 2.3f;
        [Min(0.1f)] public float eruptionDelay = 0.7f;
        [Min(0.05f)] public float eruptionInterval = 0.4f;

        [Header("연속 돌진")]
        [Min(1)] public int chargeCount = 3;
        [Min(1)] public float chargeSpeed = 30;
        [Min(1)] public float chargeLength = 15;
        [Min(0.1f)] public float chargeWidth = 1.7f;
        [Min(0.1f)] public float chargeWindup = 0.6f;

        [Header("원형 탄막")]
        [Min(1)] public int volleys = 4;
        [Min(1)] public int orbsPerVolley = 14;
        [Min(0.05f)] public float volleyInterval = 0.5f;
        [Min(1)] public float orbSpeed = 6.5f;
        [Min(0)] public float orbDamage = 11;

        [Header("소환")]
        [Min(0)] public int summonCount = 3;
        [Min(0)] public float restAfterPattern = 0.9f;
    }
}
