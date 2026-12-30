using UnityEngine;

namespace Dawn
{
    /// <summary>타격 정지, 느린 화면, 일시정지를 한곳에서 섞어 Time.timeScale을 정한다.</summary>
    public sealed class TimeDirector
    {
        private float _stopLeft;
        private float _stopScale = 1;
        private float _slowLeft;
        private float _slowDuration;
        private float _slowScale = 1;

        public bool Paused { get; set; }
        public float Scale { get; private set; } = 1;

        /// <summary>멈춤과 관계없이 흐르는 시간. 자동 검사에서는 고정 간격을 따른다.</summary>
        public static float RawDelta =>
            Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        public void HitStop(float duration, float scale)
        {
            if (duration <= _stopLeft) return;
            _stopLeft = duration;
            _stopScale = scale;
        }

        public void SlowMotion(float scale, float duration)
        {
            _slowScale = scale;
            _slowDuration = duration;
            _slowLeft = duration;
        }

        public void Clear()
        {
            _stopLeft = 0;
            _slowLeft = 0;
        }

        public void Tick(float rawDelta)
        {
            if (Paused)
            {
                Scale = 0;
            }
            else
            {
                Scale = 1;
                if (_slowLeft > 0)
                {
                    _slowLeft -= rawDelta;
                    float t = Mathf.Clamp01(1 - _slowLeft / _slowDuration);
                    Scale = Mathf.Lerp(_slowScale, 1, Mathf.SmoothStep(0, 1, (t - 0.6f) / 0.4f));
                }
                if (_stopLeft > 0)
                {
                    _stopLeft -= rawDelta;
                    Scale = Mathf.Min(Scale, _stopScale);
                }
            }
            Time.timeScale = Scale;
        }
    }
}
