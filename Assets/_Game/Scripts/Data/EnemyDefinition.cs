using UnityEngine;
using UnityEngine.Serialization;

namespace Dawn
{
    [CreateAssetMenu(menuName = "Dawn/Enemy")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        public EnemyKind kind;
        public string displayName;

        [Header("몸")]
        [Min(1)] public float health = 60;
        [Min(0)] public float moveSpeed = 4;
        [Min(0.1f)] public float radius = 0.5f;
        [Min(0.1f)] public float modelScale = 1;
        [Range(0, 1), Tooltip("1이면 밀려나지 않음")] public float knockbackResist;
        [Min(0), Tooltip("맞았을 때 멈칫하는 시간 (초). 0이면 멈추지 않음")] public float stagger = 0.25f;
        [Min(0)] public int score = 100;
        [Min(0), FormerlySerializedAs("orbs"), Tooltip("쓰러뜨리면 차는 새벽빛. 실제 게이지는 여기에 burstPerLight를 곱한다")] public int light = 3;
        [Min(0.05f)] public float spawnTime = 0.7f;

        [Header("공격")]
        [Min(0.1f), Tooltip("이 거리 안에서 공격을 시작")] public float attackRange = 2.4f;
        [Min(0.05f), Tooltip("예고 시간 (초)")] public float windup = 0.55f;
        [Min(0.01f)] public float strike = 0.18f;
        [Min(0)] public float recover = 0.6f;
        [Min(0)] public float cooldown = 1.2f;
        [Min(0), Tooltip("원형 공격 반지름 또는 직선 공격 폭의 절반")] public float attackRadius = 1.4f;
        [Min(0)] public float dashSpeed = 12;
        [Min(0)] public float projectileSpeed = 8;
        [Min(0), Tooltip("터질 때 옆의 적이 받는 피해")] public float blastDamage;

        [Header("섬의 위험도 1·2·3에 따른 변화")]
        [Min(0), Tooltip("이 종류가 동시에 공격할 수 있는 수. 0이면 제한 없음. 예고가 겹쳐 설 자리가 없어지는 것을 막는다")] public int maxTogether;
        [Tooltip("쉬지 않고 이어서 공격하는 횟수")] public int[] repeats = { 1 };
        [Min(0.05f), Tooltip("이어지는 공격의 예고 시간 (초)")] public float repeatWindup = 0.45f;
        [Tooltip("한 번에 나가는 탄, 원, 빛줄기, 균열의 수")] public int[] amounts = { 1 };

        [Header("색")]
        [ColorUsage(false, true)] public Color rim = Color.white;

        public int Repeats(int threat) => Pick(repeats, threat);
        public int Amount(int threat) => Pick(amounts, threat);
        private static int Pick(int[] values, int threat) => values.Length == 0 ? 0 : values[Mathf.Clamp(threat - 1, 0, values.Length - 1)];
    }
}
