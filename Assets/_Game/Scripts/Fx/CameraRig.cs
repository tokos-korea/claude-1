using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Dawn
{
    public sealed class CameraRig
    {
        private struct Pose
        {
            public Vector3 Target;
            public float Pitch, Yaw, Distance, Fov;
        }

        private enum Mode { Title, Follow, Focus, Ending }

        private readonly Transform _transform;
        private Mode _mode;
        private Pose _pose;
        private Pose _focus;
        private float _blend = 100;
        private float _focusLeft;
        private float _trauma;
        private Vector3 _kick;
        private float _zoom;
        private float _holdZoom;
        private float _holdLeft;
        private float _clock;

        public Camera Camera { get; }

        public CameraRig(Camera camera)
        {
            Camera = camera;
            _transform = camera.transform;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 600;
#if UNITY_WEBGL && !UNITY_EDITOR
            // WebGL's forward renderer may strip UberPost. Resolve directly to the canvas.
            camera.allowHDR = false;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
#else
            camera.allowHDR = true;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.Medium;
#endif
        }

        public void ShowTitle(bool cut)
        {
            _mode = Mode.Title;
            _clock = 0;
            _blend = cut ? 1000 : 1.6f;
        }

        public void Follow(float speed = 2.4f, bool cut = false)
        {
            _mode = Mode.Follow;
            _focusLeft = 0;
            _blend = cut ? 1000 : speed;
        }

        public void Focus(Vector3 target, float pitch, float yaw, float distance, float duration)
        {
            _mode = Mode.Focus;
            _focus = new Pose { Target = target, Pitch = pitch, Yaw = yaw, Distance = distance, Fov = 36 };
            _focusLeft = duration;
            _blend = 3.2f;
        }

        public void ShowEnding()
        {
            _mode = Mode.Ending;
            _clock = 0;
            _blend = 0.9f;
        }

        public void Shake(float amount) => _trauma = Mathf.Clamp01(Mathf.Max(_trauma, amount) + amount * 0.15f);
        public void Kick(Vector3 direction, float strength) => _kick += direction * (Game.Feel.kickDistance * strength);
        public void Punch(float strength) => _zoom = Mathf.Max(_zoom, Game.Feel.zoomPunch * strength);

        /// <summary>정한 시간 동안 당겨서 보여 준다.</summary>
        public void Hold(float degrees, float seconds)
        {
            _holdZoom = degrees;
            _holdLeft = seconds;
        }

        public void Tick(float rawDelta)
        {
            FeelSettings feel = Game.Feel;
            _clock += rawDelta;
            if (_mode == Mode.Focus)
            {
                _focusLeft -= rawDelta;
                if (_focusLeft <= 0) Follow();
            }

            Pose goal = Goal(feel);
            if (_mode == Mode.Follow) _blend = Mathf.MoveTowards(_blend, feel.cameraFollow, rawDelta * 3.5f);
            float t = 1 - Mathf.Exp(-_blend * rawDelta);
            _pose.Target = Vector3.Lerp(_pose.Target, goal.Target, t);
            _pose.Pitch = Mathf.Lerp(_pose.Pitch, goal.Pitch, t);
            _pose.Yaw = Mathf.LerpAngle(_pose.Yaw, goal.Yaw, t);
            _pose.Distance = Mathf.Lerp(_pose.Distance, goal.Distance, t);
            _pose.Fov = Mathf.Lerp(_pose.Fov, goal.Fov, t);
            if (_blend >= 1000) _blend = 2;

            _trauma = Mathf.Max(0, _trauma - feel.shakeDecay * rawDelta);
            _kick = Vector3.Lerp(_kick, Vector3.zero, 1 - Mathf.Exp(-13 * rawDelta));
            _holdLeft -= rawDelta;
            _zoom = Mathf.Lerp(_zoom, _holdLeft > 0 ? _holdZoom : 0, 1 - Mathf.Exp(-9 * rawDelta));

            float shake = _trauma * _trauma;
            float s = _clock * feel.shakeFrequency;
            var wobble = new Vector3(Noise(s, 1), Noise(s, 2), Noise(s, 3)) * shake;

            Quaternion rotation = Quaternion.Euler(_pose.Pitch, _pose.Yaw, 0);
            Vector3 position = _pose.Target - rotation * Vector3.forward * _pose.Distance;
            position += rotation * new Vector3(wobble.x, wobble.y, 0) * feel.shakePosition + _kick;
            _transform.SetPositionAndRotation(position, rotation * Quaternion.Euler(wobble.y * feel.shakeAngle, wobble.x * feel.shakeAngle, wobble.z * feel.shakeAngle));
            Camera.fieldOfView = _pose.Fov - _zoom;
        }

        private Pose Goal(FeelSettings feel)
        {
            Vector3 player = Game.Player.Position;
            switch (_mode)
            {
                case Mode.Title:
                    return new Pose { Target = player + new Vector3(-1.7f, 1.75f, 0), Pitch = 5 + Mathf.Sin(_clock * 0.2f), Yaw = -13 + Mathf.Sin(_clock * 0.13f) * 7, Distance = 7.6f, Fov = 42 };
                case Mode.Focus:
                    return _focus;
                case Mode.Ending:
                    float rise = Mathf.SmoothStep(0, 1, _clock / 9);
                    return new Pose { Target = player + Vector3.up * Mathf.Lerp(1.2f, 3.4f, rise), Pitch = Mathf.Lerp(16, 3, rise), Yaw = Mathf.Lerp(-24, 4, rise), Distance = Mathf.Lerp(7, 13, rise), Fov = 42 };
                default:
                    Vector3 target = player * 0.82f + Game.Player.Facing * feel.cameraLookAhead + new Vector3(0, 0.6f, 0.4f);
                    return new Pose { Target = target, Pitch = feel.cameraPitch, Yaw = 0, Distance = feel.cameraDistance, Fov = feel.cameraFov };
            }
        }

        private static float Noise(float t, float seed) => Mathf.PerlinNoise(t, seed * 17.3f) * 2 - 1;
    }
}
