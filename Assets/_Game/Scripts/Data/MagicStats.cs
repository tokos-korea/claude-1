using UnityEngine;

namespace Dawn
{
    /// <summary>단계와 관계없이 고정된 마법 수치. 단계별 수치는 UpgradeDefinition에 있다.</summary>
    [CreateAssetMenu(menuName = "Dawn/Magic Stats")]
    public sealed class MagicStats : ScriptableObject
    {
        public UpgradeKind startingSpell = UpgradeKind.Meteor;
        [Min(1), Tooltip("커서 쪽으로 마법이 닿는 최대 거리")] public float castRange = 9;
        [Min(0.02f), Tooltip("시전 동작 (초)")] public float castTime = 0.2f;
        [Min(0), Tooltip("마법 하나를 쓴 뒤 다음 마법까지 (초)")] public float spellGap = 0.35f;

        [Header("유성")]
        [Min(0.1f)] public float meteorFall = 0.5f;
        [Min(0)] public float meteorInterval = 0.13f;
        [Min(0)] public float meteorSpread = 2.7f;
        [Min(0)] public float meteorKnockback = 12;

        [Header("번개")]
        [Min(0)] public float stormKnockback = 4;
        [Min(0.01f), Tooltip("다음 적으로 튀는 간격 (초)")] public float stormHop = 0.06f;
        [Min(1)] public float stormFirstRange = 11;

        [Header("소용돌이")]
        [Min(0), Tooltip("끌어당기는 속도 (m/s)")] public float vortexPull = 8;
        [Min(0)] public float vortexKnockback = 15;

        [Header("초승달")]
        [Min(1)] public float crescentSpeed = 21;
        [Min(1)] public float crescentReach = 12;
        [Range(1, 45)] public float crescentSpread = 17;
        [Min(0)] public float crescentKnockback = 6;

        [Header("불씨")]
        [Min(0.1f)] public float burnTick = 0.5f;
        [Min(0), Tooltip("타는 적이 쓰러질 때 폭발 피해 (초당 피해의 배수)")] public float emberBlast = 2.5f;

        [Header("잔상")]
        [Min(0.05f)] public float afterimageDelay = 0.3f;
        [Min(0)] public float afterimageGap = 0.14f;
        [Min(0)] public float afterimageKnockback = 9;

        [Header("맴도는 불꽃")]
        [Min(1), Tooltip("도/초")] public float orbitSpeed = 190;
        [Min(0.1f)] public float orbitSize = 0.55f;
        [Min(0.05f), Tooltip("같은 적을 다시 때리기까지 (초)")] public float orbitHitGap = 0.4f;

        [Header("빛의 검")]
        [Min(1)] public float swordSpeed = 26;
        [Min(1)] public float swordRange = 13;
        [Min(0)] public float swordKnockback = 3;

        [Header("방패")]
        [Min(0)] public float shieldKnockback = 20;
        [Min(0), Tooltip("막은 뒤 무적 (초)")] public float shieldInvulnerable = 0.8f;

        [Header("화면")]
        [Range(0, 1)] public float blastShake = 0.3f;
        [Min(0)] public float blastHitStop = 0.04f;
    }
}
