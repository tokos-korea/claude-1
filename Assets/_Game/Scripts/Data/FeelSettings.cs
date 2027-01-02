using UnityEngine;

namespace Dawn
{
    [CreateAssetMenu(menuName = "Dawn/Feel Settings")]
    public sealed class FeelSettings : ScriptableObject
    {
        [Header("시간")]
        [Range(0, 1), Tooltip("타격 정지 중 시간 배율")] public float hitStopScale = 0.03f;
        [Min(0)] public float killHitStop = 0.09f;
        [Range(0.05f, 1)] public float lastKillScale = 0.18f;
        [Min(0)] public float lastKillTime = 1.1f;
        [Range(0.05f, 1)] public float perfectDodgeScale = 0.3f;
        [Min(0)] public float perfectDodgeTime = 0.55f;
        [Min(0)] public float hurtHitStop = 0.1f;

        [Header("패링")]
        [Min(0)] public float parryHitStop = 0.16f;
        [Range(0.05f, 1)] public float parrySlowScale = 0.42f;
        [Min(0)] public float parrySlowTime = 0.66f;
        [Range(0, 1)] public float parryShake = 0.75f;
        [Range(0, 15), Tooltip("느려진 동안 화각이 줄어드는 정도")] public float parryZoom = 5;
        [Range(0, 0.6f), Tooltip("튕겨낸 순간 화면이 하얘지는 정도")] public float parryFlash = 0.45f;
        [Range(0, 1), Tooltip("느려진 동안 색이 빠지는 정도")] public float parryDrain = 0.6f;
        [Min(0)] public float parryFinishStop = 0.13f;

        [Header("카메라")]
        [Range(20, 80)] public float cameraPitch = 51;
        [Min(1)] public float cameraDistance = 21;
        [Range(10, 90)] public float cameraFov = 34;
        [Min(0.1f)] public float cameraFollow = 6;
        [Min(0)] public float cameraLookAhead = 1.6f;
        [Min(0)] public float shakePosition = 0.75f;
        [Min(0)] public float shakeAngle = 2.2f;
        [Min(0.1f)] public float shakeDecay = 2.1f;
        [Min(1)] public float shakeFrequency = 26;
        [Min(0)] public float kickDistance = 0.45f;
        [Range(0, 1)] public float killShake = 0.35f;
        [Range(0, 1)] public float hurtShake = 0.6f;
        [Range(0, 1)] public float slamShake = 0.55f;
        [Range(0, 1)] public float burstShake = 0.95f;
        [Range(0, 15), Tooltip("강한 타격 때 화각이 줄어드는 정도")] public float zoomPunch = 2.2f;

        [Header("플레이어의 빛")]
        [Min(0)] public float playerLight = 15;
        [Min(1)] public float playerLightRange = 11;
        [Min(1), Tooltip("너무 낮으면 머리가 하얗게 타버린다")] public float playerLightHeight = 4.3f;
        [ColorUsage(false)] public Color playerLightColor = new Color(1, 0.76f, 0.48f);

        [Header("화면 효과")]
        [Range(0, 3)] public float bloom = 0.85f;
        [Range(0, 2)] public float bloomThreshold = 1.05f;
        [Range(0, 1)] public float vignette = 0.3f;
        [Range(0, 1)] public float hurtVignette = 0.52f;
        [Range(0, 1)] public float hitAberration = 0.35f;
        public Color hurtColor = new Color(0.7f, 0.04f, 0.05f);

        [Header("맞은 뒤 무적")]
        [Range(0.1f, 1), Tooltip("낮을수록 더 비친다")] public float guardAlpha = 0.45f;
        [Range(0, 1), Tooltip("하얗게 되는 정도")] public float guardWhite = 0.7f;
        [ColorUsage(false, true)] public Color guardColor = new Color(1.5f, 1.6f, 1.8f);
        [Min(0), Tooltip("끝나기 전 이 시간 동안 깜빡여서 알려 준다 (초)")] public float guardEnding = 0.5f;
        [Min(1), Tooltip("끝날 때 1초에 깜빡이는 횟수")] public float guardBlinks = 8;

        [Header("적")]
        [Min(0.1f)] public float flashDecay = 9;
        [Min(0)] public float hitSquash = 0.34f;
        [Min(0.1f)] public float dissolveTime = 0.45f;

        [Header("점수")]
        [Min(0.1f), Tooltip("연속 타격이 끊기는 시간 (초)")] public float chainWindow = 2.6f;
        [Min(1)] public int hitsPerMultiplier = 10;
        [Min(1)] public int maxMultiplier = 5;

        [Header("소리")]
        [Range(0, 1)] public float sfxVolume = 0.75f;
        [Range(0, 1)] public float musicVolume = 0.42f;

        [Header("성능")]
        [Range(0.5f, 1)] public float minRenderScale = 0.6f;
        [Range(0.5f, 1)] public float maxRenderScale = 0.9f;
        [Min(1), Tooltip("이보다 느리면 렌더링 해상도를 낮춤 (ms)")] public float slowFrame = 18.5f;

        [Header("공정함")]
        [Range(0, 1), Tooltip("플레이어 주위에 예고 없는 자리가 이 비율보다 적으면 다른 적은 공격을 시작하지 않고 기다린다")] public float safeShare = 0.5f;
        [Min(0.1f), Tooltip("주위를 살피는 거리. 걸어서 이만큼 걸리는 곳까지 (초)")] public float safeWalk = 0.5f;
    }
}
