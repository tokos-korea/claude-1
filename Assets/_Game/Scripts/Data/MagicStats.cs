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
        [Range(1, 3), Tooltip("가질 수 있는 마법 수. 얻은 순서대로 Q, E, R")] public int maxSpells = 3;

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

        [Header("새벽 광선")]
        [Min(1)] public float rayLength = 15;
        [Min(0.02f), Tooltip("피해가 들어가는 간격 (초)")] public float rayTick = 0.12f;
        [Min(1), Tooltip("커서를 따라 도는 속도 (도/초)")] public float rayTurn = 150;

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

        [Header("회오리 검")]
        [Min(0.02f), Tooltip("한 바퀴 도는 간격 (초)")] public float whirlGap = 0.17f;
        [Min(0)] public float whirlKnockback = 3;

        [Header("별의 낙인")]
        [Min(0)] public float markDelay = 0.12f;
        [Min(0)] public float markKnockback = 6;

        [Header("스스로 날아가는 빛")]
        [Min(1)] public float boltSpeed = 24;
        [Min(1), Tooltip("적 쪽으로 꺾는 속도 (도/초)")] public float boltTurn = 620;
        [Min(1)] public float boltRange = 15;
        [Min(0.1f)] public float boltLife = 1.5f;
        [Min(0)] public float boltKnockback = 3;
        [Min(1), Tooltip("한 번에 되받아치는 최대 수")] public int reflectLimit = 16;

        [Header("두 번째 새벽")]
        [Min(0.1f), Tooltip("새벽빛이 다시 터지기까지 (초)")] public float echoDelay = 0.6f;

        [Header("한낮")]
        [Min(0.1f), Tooltip("칼날 크기 (m)")] public float noonBlade = 1.2f;

        [Header("땅에 뜬 해")]
        [Min(0), Tooltip("끌어당기는 속도 (m/s)")] public float sunPull = 2.5f;

        [Header("꺼지지 않는 불씨")]
        [Min(0), Tooltip("되살아난 뒤 무적 (초)")] public float phoenixGuard = 2.4f;
        [Min(0)] public float phoenixKnockback = 20;

        [Header("겹친 주문")]
        [Min(0.05f), Tooltip("한 번 더 나가기까지 (초)")] public float overcastDelay = 0.5f;

        [Header("변덕쟁이 별")]
        [Min(1)] public float whimRange = 12;
        [Min(0), Tooltip("얼리는 시간 (초)")] public float whimFreeze = 1.6f;
        [Min(0.1f)] public float whimBlast = 2.2f;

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
