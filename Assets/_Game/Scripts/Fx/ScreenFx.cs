using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Dawn
{
    /// <summary>블룸, 비네트 같은 화면 효과와 자동 해상도 조절.</summary>
    public sealed class ScreenFx
    {
        private readonly VolumeProfile _profile;
        private readonly Bloom _bloom;
        private readonly Vignette _vignette;
        private readonly ChromaticAberration _aberration;
        private readonly ColorAdjustments _color;
        private readonly LensDistortion _lens;
        private readonly UniversalRenderPipelineAsset _pipeline;
        private readonly float _originalScale;
        private float _hurt;
        private float _pulse;
        private float _flash;
        private float _gray;
        private float _drain;
        private float _drainLeft;
        private float _average = 12;
        private float _scaleWait = 4;

        /// <summary>쓰러졌을 때처럼 색을 빼는 정도 (0~1).</summary>
        public float GrayGoal { get; set; }
        /// <summary>체력이 낮을 때 유지되는 붉은 기운 (0~1).</summary>
        public float Danger { get; set; }
        public float AverageFrameMs => _average;
        public float RenderScale => _pipeline != null ? _pipeline.renderScale : 1;

        public ScreenFx(GameConfig config, Transform parent)
        {
            _profile = Object.Instantiate(config.volume);
            var volume = new GameObject("ScreenFx").AddComponent<Volume>();
            volume.transform.SetParent(parent, false);
            volume.isGlobal = true;
            volume.priority = 10;
            volume.sharedProfile = _profile;
            _profile.TryGet(out _bloom);
            _profile.TryGet(out _vignette);
            _profile.TryGet(out _aberration);
            _profile.TryGet(out _color);
            _profile.TryGet(out _lens);
            _bloom.threshold.value = config.feel.bloomThreshold;

            _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_pipeline == null) return;
            _originalScale = _pipeline.renderScale;
            _pipeline.renderScale = config.feel.maxRenderScale;
        }

        public void Hurt() => _hurt = 1;
        public void Pulse(float strength) => _pulse = Mathf.Max(_pulse, strength);
        public void Flash(float strength) => _flash = Mathf.Max(_flash, strength);

        /// <summary>정한 시간 동안 색을 뺀다.</summary>
        public void Drain(float strength, float seconds)
        {
            _drain = strength;
            _drainLeft = seconds;
        }

        public void Tick(float raw)
        {
            FeelSettings feel = Game.Feel;
            _hurt = Mathf.MoveTowards(_hurt, 0, raw * 1.7f);
            _pulse = Mathf.Lerp(_pulse, 0, 1 - Mathf.Exp(-9 * raw));
            _flash = Mathf.Lerp(_flash, 0, 1 - Mathf.Exp(-6 * raw));
            _gray = Mathf.MoveTowards(_gray, GrayGoal, raw * 1.4f);

            _drainLeft -= raw;
            if (_drainLeft <= 0) _drain = Mathf.MoveTowards(_drain, 0, raw * 4);

            float beat = Danger * (0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5.5f));
            float red = Mathf.Max(_hurt, beat * 0.6f);
            _vignette.intensity.value = Mathf.Lerp(feel.vignette, feel.hurtVignette, red);
            _vignette.color.value = Color.Lerp(Color.black, feel.hurtColor, red);
            _aberration.intensity.value = Mathf.Clamp01(_pulse * feel.hitAberration + _hurt * 0.4f);
            _lens.intensity.value = -_pulse * 0.13f;
            _bloom.intensity.value = feel.bloom * (1 + _flash * 1.5f);
            _color.postExposure.value = Game.Sky.Exposure + _flash * 1.1f;
            _color.saturation.value = Mathf.Lerp(Game.Sky.Saturation, -88, Mathf.Max(_gray, _drain));
            AdaptResolution(raw, feel);
        }

        private void AdaptResolution(float raw, FeelSettings feel)
        {
            if (_pipeline == null || Time.captureDeltaTime > 0) return;
            _average = Mathf.Lerp(_average, Time.unscaledDeltaTime * 1000, 0.04f);
            _scaleWait -= raw;
            if (_scaleWait > 0) return;
            float scale = _pipeline.renderScale;
            if (_average > feel.slowFrame && scale > feel.minRenderScale)
            {
                _pipeline.renderScale = Mathf.Max(feel.minRenderScale, scale - 0.1f);
                _scaleWait = 3;
            }
            else _scaleWait = 0.5f;
        }

        public void Dispose()
        {
            if (_pipeline != null) _pipeline.renderScale = _originalScale;
            Object.Destroy(_profile);
        }
    }
}
