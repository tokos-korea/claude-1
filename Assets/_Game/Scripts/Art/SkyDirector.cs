using UnityEngine;

namespace Dawn
{
    /// <summary>하늘, 구름바다, 해와 달, 안개를 색상표 하나로 움직인다.</summary>
    public sealed class SkyDirector
    {
        private readonly Material _sky;
        private readonly Material _clouds;
        private readonly Light _sun;
        private readonly SkyPalette _now = new SkyPalette();
        private SkyPalette _from = new SkyPalette();
        private SkyPalette _to;
        private float _time = 1;
        private float _duration = 1;

        public float Exposure => _now.exposure;
        public float Saturation => _now.saturation;

        public SkyDirector(GameConfig config, Light sun, Transform parent)
        {
            _sky = new Material(config.sky);
            _clouds = new Material(config.cloudSea);
            _sun = sun;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.82f;
            RenderSettings.skybox = _sky;
            RenderSettings.fog = false;
            RenderSettings.sun = sun;

            var plane = new GameObject("CloudSea");
            plane.transform.SetParent(parent, false);
            plane.transform.position = Vector3.down * 17;
            plane.transform.localScale = Vector3.one * 700;
            plane.AddComponent<MeshFilter>().sharedMesh = MeshKit.Quad(true);
            var renderer = plane.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _clouds;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Show(SkyPalette palette, float duration)
        {
            _from = Copy(_now, new SkyPalette());
            _to = palette;
            _duration = Mathf.Max(duration, 0.001f);
            _time = duration <= 0 ? _duration : 0;
            Tick(0);
        }

        public void Tick(float dt)
        {
            if (_to == null) return;
            _time = Mathf.Min(_time + dt, _duration);
            float t = Mathf.SmoothStep(0, 1, _time / _duration);
            Blend(_from, _to, t, _now);
            Apply();
        }

        private void Apply()
        {
            _sky.SetColor("_SkyTop", _now.top);
            _sky.SetColor("_SkyHorizon", _now.horizon);
            _sky.SetColor("_SkyCloud", _now.cloud);
            _sky.SetColor("_OrbColor", _now.orb);
            _sky.SetFloat("_OrbSize", _now.orbSize);
            _sky.SetFloat("_Eclipse", _now.eclipse);
            _sky.SetFloat("_Stars", _now.stars);
            _sky.SetFloat("_Aurora", _now.aurora);

            _clouds.SetColor("_Deep", _now.cloudDeep);
            _clouds.SetColor("_Cloud", _now.cloud);
            _clouds.SetColor("_Crest", _now.cloudCrest);
            _clouds.SetColor("_Horizon", _now.horizon);

            _sun.color = _now.light;
            _sun.intensity = _now.lightIntensity;
            _sun.transform.rotation = Quaternion.Euler(_now.lightAngles.x, _now.lightAngles.y, 0);

            Shader.SetGlobalColor("_DawnFogColor", _now.fog.linear);
            Shader.SetGlobalVector("_DawnFogParams", new Vector4(26, 95, -1.2f, 15));
            Shader.SetGlobalColor("_DawnAmbientSky", _now.ambientSky.linear);
            Shader.SetGlobalColor("_DawnAmbientGround", _now.ambientGround.linear);
        }

        private static SkyPalette Copy(SkyPalette source, SkyPalette target)
        {
            Blend(source, source, 0, target);
            return target;
        }

        private static void Blend(SkyPalette a, SkyPalette b, float t, SkyPalette o)
        {
            o.top = Color.Lerp(a.top, b.top, t);
            o.horizon = Color.Lerp(a.horizon, b.horizon, t);
            o.cloud = Color.Lerp(a.cloud, b.cloud, t);
            o.cloudDeep = Color.Lerp(a.cloudDeep, b.cloudDeep, t);
            o.cloudCrest = Color.Lerp(a.cloudCrest, b.cloudCrest, t);
            o.fog = Color.Lerp(a.fog, b.fog, t);
            o.light = Color.Lerp(a.light, b.light, t);
            o.lightIntensity = Mathf.Lerp(a.lightIntensity, b.lightIntensity, t);
            o.lightAngles = Vector2.Lerp(a.lightAngles, b.lightAngles, t);
            o.ambientSky = Color.Lerp(a.ambientSky, b.ambientSky, t);
            o.ambientGround = Color.Lerp(a.ambientGround, b.ambientGround, t);
            o.orb = Color.Lerp(a.orb, b.orb, t);
            o.orbSize = Mathf.Lerp(a.orbSize, b.orbSize, t);
            o.eclipse = Mathf.Lerp(a.eclipse, b.eclipse, t);
            o.stars = Mathf.Lerp(a.stars, b.stars, t);
            o.aurora = Mathf.Lerp(a.aurora, b.aurora, t);
            o.saturation = Mathf.Lerp(a.saturation, b.saturation, t);
            o.exposure = Mathf.Lerp(a.exposure, b.exposure, t);
        }
    }
}
