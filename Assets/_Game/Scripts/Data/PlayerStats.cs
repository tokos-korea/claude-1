using UnityEngine;
using UnityEngine.Serialization;

namespace Dawn
{
    [CreateAssetMenu(menuName = "Dawn/Player Stats")]
    public sealed class PlayerStats : ScriptableObject
    {
        [Header("몸")]
        [Min(1), Tooltip("이만큼 맞으면 쓰러진다")] public int hearts = 3;
        [Min(0), Tooltip("전투 하나를 이기면 회복하는 칸")] public int heartsPerWave = 1;
        [Min(0.1f)] public float radius = 0.45f;
        [Min(0.05f), Tooltip("공격에 맞는 몸의 크기. 보이는 몸보다 작아야 억울하지 않다")] public float hurtRadius = 0.2f;
        [Min(0), Tooltip("맞은 뒤 무적 시간 (초)")] public float hurtInvulnerable = 2;
        [Min(0)] public float hurtKnockback = 9;

        [Header("이동")]
        [Min(0.1f)] public float moveSpeed = 7.4f;
        [Min(1)] public float acceleration = 80;
        [Min(1)] public float turnSpeed = 18;
        [Range(0, 1), Tooltip("공격 중 이동 속도 비율")] public float attackMoveFactor = 0.25f;

        [Header("회피")]
        [Min(1)] public float dashSpeed = 25;
        [Min(0.05f)] public float dashDuration = 0.17f;
        [Min(0)] public float dashInvulnerable = 0.27f;
        [Min(0), Tooltip("회피를 누른 뒤 이 시간 안에 공격이 닿으면 완벽한 회피 (초). dashInvulnerable보다 짧아야 한다")] public float perfectWindow = 0.18f;
        [Min(1)] public int dashCharges = 2;
        [Min(0.05f), Tooltip("1회 충전 시간 (초)")] public float dashRecharge = 0.85f;

        [Header("공격")]
        public AttackStep[] combo = System.Array.Empty<AttackStep>();
        [Min(0), Tooltip("다음 타격으로 이어지는 시간 (초)")] public float comboWindow = 0.45f;
        [Min(0), Tooltip("미리 누른 입력을 기억하는 시간 (초)")] public float inputBuffer = 0.16f;
        [Min(0)] public float aimAssistRange = 4.8f;
        [Range(0, 180)] public float aimAssistAngle = 65;
        [Min(0), Tooltip("베면서 앞으로 나갈 때 보스 몸에서 이만큼 떨어져 멈춘다 (m). 공격하다 저절로 부딪히지 않게 한다")] public float lungeGap = 0.4f;

        [Header("새벽빛")]
        [Min(1)] public float burstMax = 100;
        [Min(0)] public float burstPerHit = 1.2f;
        [Min(0), FormerlySerializedAs("burstPerOrb"), Tooltip("쓰러뜨린 적의 light 하나마다 차는 게이지")] public float burstPerLight = 0.8f;
        [Min(0)] public float burstPerPerfectDodge = 14;
        [Min(1)] public float burstDamage = 110;
        [Min(1)] public float burstRadius = 9;
        [Min(0)] public float burstKnockback = 18;
        [Min(0.05f), Tooltip("모으는 시간 (초)")] public float burstCharge = 0.32f;
        [Min(0.05f)] public float burstRecover = 0.3f;
    }
}
