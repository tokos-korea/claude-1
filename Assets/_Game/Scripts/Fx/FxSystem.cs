using UnityEngine;
using UnityEngine.Rendering;

namespace Dawn
{
    /// <summary>불꽃, 파편, 베기 궤적, 잔상, 순간 조명. 모두 미리 만들어 두고 재사용한다.</summary>
    public sealed class FxSystem
    {
        private sealed class Slash
        {
            public GameObject Object;
            public MeshFilter Filter;
            public Material Material;
            public float Time, Duration;
        }

        private sealed class Ghost
        {
            public GameObject Object;
            public MeshFilter[] Parts;
            public Transform[] Transforms;
            public Material Material;
            public float Time;
            public Color Color;
        }

        private const float GhostLife = 0.32f;
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int CoreId = Shader.PropertyToID("_CoreColor");

        private readonly ParticleSystem _sparks;
        private readonly ParticleSystem _glow;
        private readonly ParticleSystem _debris;
        private readonly ParticleSystem _rings;
        private readonly ParticleSystem _pools;
        private readonly ParticleSystem _flames;
        private readonly ParticleSystem _dust;
        private readonly ParticleSystem _motes;
        private readonly Slash[] _slashes = new Slash[8];
        private readonly Ghost[] _ghosts = new Ghost[10];
        private readonly System.Collections.Generic.Dictionary<int, Mesh> _arcs = new System.Collections.Generic.Dictionary<int, Mesh>();
        private readonly Light _light;
        private readonly Transform _root;
        private float _lightPower;
        private int _nextSlash;
        private int _nextGhost;

        public FxSystem(GameConfig config, Transform parent)
        {
            _root = new GameObject("Fx").transform;
            _root.SetParent(parent, false);
            _sparks = Create("Sparks", config.glowSpark, 1200, 6, 0, ParticleSystemRenderMode.Stretch);
            _glow = Create("Glow", config.glowDisc, 900, 2.5f, 0, ParticleSystemRenderMode.Billboard);
            _debris = Create("Debris", config.toon, 500, 0.6f, 2.6f, ParticleSystemRenderMode.Mesh);
            _rings = Create("Rings", config.glowRing, 60, 0, 0, ParticleSystemRenderMode.HorizontalBillboard);
            _pools = Create("Pools", config.glowDisc, 20, 0, 0, ParticleSystemRenderMode.HorizontalBillboard);
            _flames = Create("Flames", config.glowDisc, 900, 0, -0.35f, ParticleSystemRenderMode.Billboard);
            _dust = Create("Dust", config.glowDisc, 400, 3.2f, -0.02f, ParticleSystemRenderMode.Billboard);
            _motes = Create("Motes", config.glowDisc, 260, 0, -0.012f, ParticleSystemRenderMode.Billboard);

            var renderer = _sparks.GetComponent<ParticleSystemRenderer>();
            renderer.velocityScale = 0.045f;
            renderer.lengthScale = 1.4f;
            renderer = _debris.GetComponent<ParticleSystemRenderer>();
            renderer.mesh = new MeshKit(3).Crystal(0.5f, 0.8f, 0.6f, 4, Color.white).Build("Shard");
            renderer.enableGPUInstancing = false;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            Grow(_rings, 0.12f, 1);
            Grow(_dust, 0.5f, 1.5f);
            Shrink(_sparks);
            Shrink(_glow);
            Shrink(_debris);
            Shrink(_flames);
            ParticleSystem.CollisionModule collision = _debris.collision;
            collision.enabled = false;

            for (int i = 0; i < _slashes.Length; i++)
            {
                var slash = new Slash { Object = new GameObject("Slash"), Material = new Material(config.slash) };
                slash.Object.transform.SetParent(_root, false);
                slash.Filter = slash.Object.AddComponent<MeshFilter>();
                var r = slash.Object.AddComponent<MeshRenderer>();
                r.sharedMaterial = slash.Material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                slash.Object.SetActive(false);
                _slashes[i] = slash;
            }
            for (int i = 0; i < _ghosts.Length; i++)
            {
                var ghost = new Ghost { Object = new GameObject("Ghost"), Material = new Material(config.glowSolid), Parts = new MeshFilter[3], Transforms = new Transform[3] };
                ghost.Object.transform.SetParent(_root, false);
                for (int k = 0; k < 3; k++)
                {
                    var part = new GameObject("Part");
                    part.transform.SetParent(ghost.Object.transform, false);
                    ghost.Parts[k] = part.AddComponent<MeshFilter>();
                    ghost.Transforms[k] = part.transform;
                    var r = part.AddComponent<MeshRenderer>();
                    r.sharedMaterial = ghost.Material;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
                ghost.Object.SetActive(false);
                _ghosts[i] = ghost;
            }
            _light = new GameObject("HitLight").AddComponent<Light>();
            _light.transform.SetParent(_root, false);
            _light.type = LightType.Point;
            _light.range = 9;
            _light.shadows = LightShadows.None;
            _light.enabled = false;
        }

        private ParticleSystem Create(string name, Material material, int max, float drag, float gravity, ParticleSystemRenderMode mode)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            main.startSpeed = 0;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            if (drag > 0)
            {
                ParticleSystem.LimitVelocityOverLifetimeModule limit = system.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.limit = 1000;
                limit.drag = drag;
                limit.multiplyDragByParticleSize = false;
                limit.multiplyDragByParticleVelocity = false;
            }
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = mode != ParticleSystemRenderMode.Mesh;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.9f, 0.35f), new GradientAlphaKey(0, 1) });
            color.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = mode;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.maxParticleSize = 20;
            system.Play();
            return system;
        }

        private static void Grow(ParticleSystem system, float from, float to)
        {
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, from, 0, 3), new Keyframe(1, to, 0, 0)));
        }

        private static void Shrink(ParticleSystem system)
        {
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.4f, 0.8f), new Keyframe(1, 0)));
        }

        private static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, float size, float life, Color color)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startLifetime = life,
                startColor = color,
                applyShapeToPosition = false
            };
            system.Emit(p, 1);
        }

        public void Hit(Vector3 position, Vector3 direction, Color color, bool heavy)
        {
            int count = heavy ? 26 : 13;
            for (int i = 0; i < count; i++)
            {
                Vector3 spread = Quaternion.Euler(Random.Range(-38f, 14f), Random.Range(-46f, 46f), 0) * Vector3.forward;
                Vector3 velocity = Quaternion.LookRotation(direction) * spread * Random.Range(7f, heavy ? 27f : 19f);
                Emit(_sparks, position, velocity, Random.Range(0.1f, 0.2f), Random.Range(0.16f, 0.42f), Color.Lerp(new Color(1, 0.86f, 0.6f), color, Random.value * 0.5f));
            }
            Emit(_glow, position, Vector3.zero, heavy ? 2.7f : 1.7f, 0.1f, new Color(1, 0.8f, 0.5f, 0.55f));
            Emit(_glow, position, Vector3.zero, heavy ? 1f : 0.65f, 0.06f, Color.white);
            if (heavy) Ring(position, 4.4f, 0.26f, new Color(1, 0.8f, 0.5f, 0.8f));
            Debris(position, direction, color, heavy ? 7 : 3, 7);
            Light(position, new Color(1, 0.78f, 0.45f), heavy ? 20 : 9);
        }

        public void Debris(Vector3 position, Vector3 direction, Color color, int count, float speed)
        {
            Color body = Color.Lerp(new Color(0.16f, 0.13f, 0.27f), color, 0.32f);
            body.a = 0.32f;
            for (int i = 0; i < count; i++)
            {
                Vector3 velocity = (direction * 0.6f + Random.insideUnitSphere + Vector3.up * 0.9f) * speed * Random.Range(0.4f, 1f);
                var p = new ParticleSystem.EmitParams
                {
                    position = position + Random.insideUnitSphere * 0.25f,
                    velocity = velocity,
                    startSize = Random.Range(0.12f, 0.34f),
                    startLifetime = Random.Range(0.4f, 0.85f),
                    startColor = body,
                    rotation3D = Random.insideUnitSphere * 180,
                    angularVelocity3D = Random.insideUnitSphere * 720
                };
                _debris.Emit(p, 1);
            }
        }

        public void Death(Vector3 position, Vector3 direction, Color color, float scale)
        {
            Debris(position, direction, color, Mathf.RoundToInt(13 * scale), 10);
            for (int i = 0; i < 18 * scale; i++)
                Emit(_sparks, position, (Random.onUnitSphere + Vector3.up * 0.3f + direction * 0.5f) * Random.Range(4f, 15f), Random.Range(0.1f, 0.22f), Random.Range(0.25f, 0.6f), color);
            for (int i = 0; i < 6; i++)
                Emit(_glow, position + Random.insideUnitSphere * 0.4f * scale, Random.insideUnitSphere * 2 + Vector3.up, Random.Range(0.7f, 1.6f) * scale, Random.Range(0.2f, 0.45f), color * 0.7f);
            Ring(position, 5.5f * scale, 0.34f, color);
            Light(position, color, 22);
        }

        public void Ring(Vector3 position, float size, float life, Color color)
        {
            position.y = Mathf.Max(0.12f, position.y * 0.3f);
            Emit(_rings, position, Vector3.zero, size, life, color);
        }

        public void Slam(Vector3 position, float radius, Color color)
        {
            Ring(position, radius * 2.5f, 0.42f, color);
            Ring(position, radius * 1.6f, 0.3f, Color.white * 0.8f);
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Emit(_dust, position + d * radius * 0.55f + Vector3.up * 0.2f, d * Random.Range(4f, 8f) + Vector3.up * Random.Range(0.4f, 1.6f), Random.Range(1f, 2.1f), Random.Range(0.35f, 0.75f), new Color(color.r, color.g, color.b, 0.16f));
                Emit(_sparks, position + d * 0.3f + Vector3.up * 0.2f, d * Random.Range(6f, 16f) + Vector3.up * Random.Range(2f, 9f), 0.16f, Random.Range(0.25f, 0.5f), color);
            }
            Debris(position + Vector3.up * 0.2f, Vector3.up * 0.8f, color, 13, 9);
            Light(position + Vector3.up, color, 30);
        }

        public void Dash(Vector3 position, Vector3 direction)
        {
            for (int i = 0; i < 9; i++)
                Emit(_dust, position + Vector3.up * 0.25f + Random.insideUnitSphere * 0.25f, -direction * Random.Range(1f, 5f) + Random.insideUnitSphere, Random.Range(0.5f, 1.1f), Random.Range(0.25f, 0.5f), new Color(1, 0.8f, 0.55f, 0.16f));
            for (int i = 0; i < 8; i++)
                Emit(_sparks, position + Vector3.up * Random.Range(0.2f, 1.4f), -direction * Random.Range(5f, 14f), 0.1f, 0.25f, new Color(1, 0.76f, 0.4f));
        }

        public void Spawn(Vector3 position, Color color, float scale)
        {
            Ring(position, 3.4f * scale, 0.5f, color);
            for (int i = 0; i < 12; i++)
            {
                Vector2 c = Random.insideUnitCircle * scale * 0.8f;
                Emit(_flames, position + new Vector3(c.x, 0.1f, c.y), Vector3.up * Random.Range(1.5f, 5f), Random.Range(0.35f, 0.9f), Random.Range(0.3f, 0.7f), color * 0.8f);
            }
        }

        public void Gather(Vector3 position, Color color)
        {
            Vector3 d = Random.onUnitSphere;
            d.y = Mathf.Abs(d.y) * 0.6f;
            float r = Random.Range(2.5f, 5f);
            Emit(_sparks, position + d * r, -d * (r / 0.24f), 0.14f, 0.24f, color);
        }

        public void Burst(Vector3 position, float radius)
        {
            var gold = new Color(1, 0.78f, 0.42f);
            Ring(position, radius * 2.3f, 0.6f, gold);
            Ring(position, radius * 1.7f, 0.42f, Color.white);
            Ring(position, radius * 1f, 0.3f, gold);
            // 큰 빌보드는 바닥에 잘린 선이 보이므로 바닥에 눕힌 빛을 쓴다.
            Emit(_pools, position + Vector3.up * 0.15f, Vector3.zero, radius * 2.6f, 0.4f, new Color(1, 0.6f, 0.25f, 0.42f));
            Emit(_glow, position + new Vector3(0, 2, -1.2f), Vector3.zero, 2.6f, 0.12f, new Color(1, 0.75f, 0.4f, 0.6f));
            for (int i = 0; i < 110; i++)
            {
                float a = Random.value * Mathf.PI * 2;
                var d = new Vector3(Mathf.Cos(a), Random.Range(0.02f, 0.4f), Mathf.Sin(a));
                Emit(_sparks, position + Vector3.up * 0.7f + d * Random.Range(1.2f, 2.6f), d * Random.Range(12f, 44f), Random.Range(0.12f, 0.28f), Random.Range(0.3f, 0.8f), Color.Lerp(gold, Color.white, Random.value * 0.5f));
            }
            Light(position + Vector3.up * 2.4f, gold, 42);
        }

        public void Trail(Vector3 position, Color color, float size, float life) =>
            Emit(_glow, position + Random.insideUnitSphere * 0.06f, Random.insideUnitSphere * 0.4f, size, life, color);

        public void Sparkle(Vector3 position, Color color, int count)
        {
            for (int i = 0; i < count; i++)
                Emit(_sparks, position, (Random.onUnitSphere + Vector3.up * 0.4f) * Random.Range(2f, 7f), 0.1f, Random.Range(0.2f, 0.4f), color);
            Emit(_glow, position, Vector3.zero, 1, 0.12f, color);
        }

        public void Flame(Vector3 position, float power)
        {
            Vector2 c = Random.insideUnitCircle * 0.24f;
            Emit(_flames, position + new Vector3(c.x, 0, c.y), new Vector3(Random.Range(-0.2f, 0.4f), Random.Range(0.9f, 2f) * power, Random.Range(-0.3f, 0.1f)),
                Random.Range(0.55f, 0.95f) * power, Random.Range(0.35f, 0.7f), Color.Lerp(new Color(1, 0.42f, 0.12f, 0.6f), new Color(1, 0.72f, 0.3f, 0.6f), Random.value));
            if (Random.value < 0.12f)
                Emit(_sparks, position, new Vector3(Random.Range(-0.6f, 1.2f), Random.Range(2f, 4f), Random.Range(-0.6f, 0.6f)), 0.07f, Random.Range(0.5f, 1.1f), new Color(1, 0.6f, 0.25f));
        }

        public void Swing(Vector3 position, Vector3 direction, float arc, float range, bool mirrored, float duration, Color color, Color core, float tilt = 0)
        {
            Slash slash = _slashes[_nextSlash];
            _nextSlash = (_nextSlash + 1) % _slashes.Length;
            slash.Filter.sharedMesh = Arc(arc);
            slash.Material.SetColor(ColorId, color);
            slash.Material.SetColor(CoreId, core);
            Transform t = slash.Object.transform;
            t.position = position;
            t.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0, 0, tilt);
            t.localScale = new Vector3(mirrored ? -range : range, range, range);
            slash.Time = 0;
            slash.Duration = duration;
            slash.Material.SetFloat(ProgressId, 0);
            slash.Object.SetActive(true);
        }

        private Mesh Arc(float degrees)
        {
            int key = Mathf.RoundToInt(degrees);
            if (!_arcs.TryGetValue(key, out Mesh mesh)) _arcs[key] = mesh = MeshKit.SlashArc(degrees, 0.45f, 1);
            return mesh;
        }

        public void Afterimage(CharacterModel model, Color color)
        {
            Ghost ghost = _ghosts[_nextGhost];
            _nextGhost = (_nextGhost + 1) % _ghosts.Length;
            Copy(model.Body, ghost, 0);
            Copy(model.Head, ghost, 1);
            Copy(model.Weapon, ghost, 2);
            ghost.Time = 0;
            ghost.Color = color;
            ghost.Material.SetColor(ColorId, color);
            ghost.Object.SetActive(true);
        }

        private static void Copy(Transform source, Ghost ghost, int index)
        {
            MeshFilter filter = source.GetComponentInChildren<MeshFilter>();
            ghost.Parts[index].sharedMesh = filter.sharedMesh;
            ghost.Transforms[index].SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
            ghost.Transforms[index].localScale = filter.transform.lossyScale;
        }

        public void Light(Vector3 position, Color color, float power)
        {
            if (power < _lightPower) return;
            _light.transform.position = position + new Vector3(0, 1.2f, -0.6f);
            _light.color = color;
            _lightPower = power;
        }

        public void Tick(float dt, float raw)
        {
            foreach (Slash slash in _slashes)
            {
                if (!slash.Object.activeSelf) continue;
                slash.Time += dt;
                float t = slash.Time / slash.Duration;
                if (t >= 1) slash.Object.SetActive(false);
                else slash.Material.SetFloat(ProgressId, t);
            }
            foreach (Ghost ghost in _ghosts)
            {
                if (!ghost.Object.activeSelf) continue;
                ghost.Time += dt;
                float t = ghost.Time / GhostLife;
                if (t >= 1) ghost.Object.SetActive(false);
                else ghost.Material.SetColor(ColorId, ghost.Color * ((1 - t) * (1 - t)));
            }
            _lightPower = Mathf.Lerp(_lightPower, 0, 1 - Mathf.Exp(-14 * raw));
            _light.enabled = _lightPower > 0.2f;
            _light.intensity = _lightPower;

            if (Random.value < dt * 26)
            {
                Vector3 around = Game.Player.Position + new Vector3(Random.Range(-17f, 17f), Random.Range(0.2f, 5f), Random.Range(-10f, 14f));
                Color accent = Game.Director.Accent;
                Emit(_motes, around, new Vector3(Random.Range(0.1f, 0.7f), Random.Range(0.05f, 0.35f), Random.Range(-0.4f, 0.1f)), Random.Range(0.07f, 0.17f), Random.Range(3f, 6f), accent);
            }
        }
    }
}
