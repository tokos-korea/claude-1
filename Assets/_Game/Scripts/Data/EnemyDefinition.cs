using UnityEngine;

namespace Dawn
{
    [CreateAssetMenu(menuName = "Dawn/Enemy")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        public EnemyKind kind;
        public string displayName;

        [Header("몸")]
        [Min(1)] public float health = 60;
        [Min(0.1f)] public float moveSpeed = 4;
        [Min(0.1f)] public float radius = 0.5f;
        [Min(0.1f)] public float modelScale = 1;
        [Range(0, 1), Tooltip("1이면 밀려나지 않음")] public float knockbackResist;
        [Min(0), Tooltip("맞았을 때 멈칫하는 시간 (초). 0이면 멈추지 않음")] public float stagger = 0.25f;
        [Min(0)] public int score = 100;
        [Min(0)] public int orbs = 3;
        [Min(0.05f)] public float spawnTime = 0.7f;

        [Header("공격")]
        [Min(0)] public float damage = 10;
        [Min(0.1f), Tooltip("이 거리 안에서 공격을 시작")] public float attackRange = 2.4f;
        [Min(0.05f), Tooltip("예고 시간 (초)")] public float windup = 0.55f;
        [Min(0.01f)] public float strike = 0.18f;
        [Min(0)] public float recover = 0.6f;
        [Min(0)] public float cooldown = 1.2f;
        [Min(0), Tooltip("원형 공격 반지름 또는 직선 공격 폭의 절반")] public float attackRadius = 1.4f;
        [Min(0)] public float dashSpeed = 12;
        [Min(0)] public float projectileSpeed = 8;
        [Min(0)] public int projectileCount = 1;

        [Header("색")]
        [ColorUsage(false, true)] public Color rim = Color.white;
    }
}
