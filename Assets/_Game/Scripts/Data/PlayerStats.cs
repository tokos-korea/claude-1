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

        [Header("패링 (보스에게만)")]
        [Min(0.05f), Tooltip("누른 뒤 이 시간 안에 보스의 공격이 닿으면 성공 (초). perfectWindow보다 짧아야 한다")] public float parryWindow = 0.12f;
        [Min(0), Tooltip("빗나갔을 때 굳어 있는 시간 (초). 마구 누르지 못하게 한다")] public float parryMiss = 0.38f;
        [Min(0), Tooltip("뒤로 물러나는 거리 (m)")] public float parryBackDistance = 4.6f;
        [Min(0.05f), Tooltip("공중제비 시간 (초)")] public float parryBackTime = 0.34f;
        [Min(0), Tooltip("공중제비 높이 (m)")] public float parryHop = 1.5f;
        [Min(0), Tooltip("베기 전에 칼을 거두는 시간 (초)")] public float parryStance = 0.12f;
        [Min(1), Tooltip("날리는 검격 수")] public int parryCuts = 3;
        [Min(0.02f), Tooltip("검격 사이 시간 (초)")] public float parryCutGap = 0.09f;
        [Min(0), Tooltip("베면서 가까운 탄을 지우는 거리 (m)")] public float parryCutRange = 5;
        [Min(1), Tooltip("검격이 날아가는 속도 (m/초)")] public float parryWaveSpeed = 46;
        [Min(0.5f)] public float parryWaveSize = 2.6f;
        [Min(0), Tooltip("검격 전체의 기본 피해")] public float parryDamage = 160;
        [Range(0, 0.1f), Tooltip("보스 최대 체력의 이 비율만큼 피해를 더한다")] public float parryBossShare = 0.015f;
        [Range(0, 1), Tooltip("전체 피해 중 마지막에 한꺼번에 터지는 비율")] public float parryFinishShare = 0.55f;
        [Min(0.02f), Tooltip("마지막 검격이 닿고 터지기까지 (초)")] public float parryFinishDelay = 0.16f;
        [Min(1)] public int parryFinishLines = 6;
        [Min(1), Tooltip("베인 자국의 길이 (m)")] public float parryLineLength = 7;
        [Min(0), Tooltip("몸으로 때린 보스가 휘청이는 시간 (초)")] public float parryStagger = 0.9f;
        [Min(0), Tooltip("검격을 다 날린 뒤에도 무적인 시간 (초)")] public float parryGuard = 0.35f;
        [Min(0), Tooltip("보스가 없을 때 안내 글자를 다시 띄우는 간격 (초)")] public float parryHintGap = 1.5f;
        [Min(0), Tooltip("보스전을 시작할 때 조작 안내를 보여 주는 시간 (초)")] public float parryHintTime = 10;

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
        [Min(0)] public float burstPerParry = 20;
        [Min(1)] public float burstDamage = 110;
        [Min(1)] public float burstRadius = 9;
        [Min(0)] public float burstKnockback = 18;
        [Min(0.05f), Tooltip("모으는 시간 (초)")] public float burstCharge = 0.32f;
        [Min(0.05f)] public float burstRecover = 0.3f;
    }
}
