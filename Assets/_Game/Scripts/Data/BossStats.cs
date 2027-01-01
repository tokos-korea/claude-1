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

        [Header("몸에 닿으면 다침")]
        [Range(0, 1), Tooltip("몸 크기에서 닿으면 다치는 비율. 0이면 닿아도 다치지 않음")] public float touchScale = 0.9f;
        [Min(0), Tooltip("돌진, 점프, 순간이동이 끝난 뒤 닿아도 괜찮은 시간 (초)")] public float touchGrace = 0.5f;

        [Header("압박")]
        [Min(0), Tooltip("다른 공격을 하는 동안에도 이 간격마다 플레이어 발밑이 터진다 (초). 0이면 쓰지 않음")] public float pressureInterval;
        [Min(0.5f)] public float pressureRadius = 1.9f;
        [Min(0.1f)] public float pressureWindup = 0.8f;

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

        [Header("나선 탄막")]
        [Min(1)] public int spiralArms = 3;
        [Min(1), Tooltip("팔 하나가 쏘는 탄 수")] public int spiralShots = 26;
        [Range(3, 45), Tooltip("한 발마다 돌아가는 각도")] public float spiralStep = 13;
        [Min(0.05f)] public float spiralInterval = 0.17f;

        [Header("되돌아오는 칼날")]
        [Min(1)] public int boomerangWaves = 2;
        [Min(1)] public int boomerangLanes = 7;
        [Range(5, 60), Tooltip("칼날 사이의 각도")] public float boomerangAngle = 17;
        [Min(1)] public float boomerangSpeed = 15;
        [Min(0.1f)] public float boomerangWindup = 0.6f;

        [Header("좁은 틈")]
        [Min(1)] public int curtainWaves = 3;
        [Min(0.8f), Tooltip("안전한 틈의 폭 절반")] public float curtainGap = 1.6f;
        [Min(0), Tooltip("플레이어에게서 틈의 가운데까지 거리")] public float curtainShift = 3.6f;
        [Min(0.1f)] public float curtainWindup = 1;
        [Min(0.05f)] public float curtainInterval = 1.15f;

        [Header("하나뿐인 빛")]
        [Min(1)] public int safeWaves = 3;
        [Min(1), Tooltip("안전한 원의 반지름")] public float safeRadius = 2.3f;
        [Min(0), Tooltip("플레이어에게서 안전한 원까지 거리")] public float safeStep = 5;
        [Min(0.1f)] public float safeWindup = 1.15f;

        [Header("순간이동 베기")]
        [Min(1)] public int blinks = 3;
        [Min(1)] public float blinkRadius = 2.7f;
        [Min(0.1f)] public float blinkWindup = 0.85f;
        [Min(0), Tooltip("벤 자리에서 뻗는 빛줄기 수")] public int blinkRays = 4;

        [Header("쫓아오는 가시")]
        [Min(1)] public int chaseHeads = 2;
        [Min(1)] public int chaseSteps = 16;
        [Min(0.5f)] public float chaseRadius = 1.4f;
        [Min(0.5f), Tooltip("한 걸음의 거리")] public float chaseGap = 1.9f;
        [Range(5, 90), Tooltip("한 걸음마다 플레이어 쪽으로 꺾는 최대 각도")] public float chaseTurn = 38;
        [Min(0.1f)] public float chaseWindup = 0.7f;
        [Min(0.05f)] public float chaseInterval = 0.2f;

        [Header("도는 빛")]
        [Min(1)] public int pinArms = 3;
        [Min(1)] public int pinSteps = 30;
        [Range(2, 30), Tooltip("한 번에 돌아가는 각도")] public float pinStep = 8;
        [Min(0.1f)] public float pinWidth = 0.75f;
        [Min(0.1f)] public float pinWindup = 0.8f;
        [Min(0.05f)] public float pinInterval = 0.18f;

        [Header("번갈아 터지는 바닥")]
        [Min(1)] public int checkerBeats = 4;
        [Min(1)] public float checkerSpacing = 4;
        [Min(0.5f)] public float checkerRadius = 1.9f;
        [Min(0.1f)] public float checkerWindup = 0.85f;
        [Min(0.05f)] public float checkerInterval = 0.95f;

        [Header("소환")]
        public EnemyKind summonKind = EnemyKind.Shade;
        [Min(0)] public int summonCount = 3;
    }
}
