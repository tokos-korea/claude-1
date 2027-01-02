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
            public float Time, Life;
            public Color Color;
        }

        private sealed class Streak
        {
            public LineRenderer Line;
            public float Time, Life, Width;
            public Color Color;
        }

        private const float GhostLife = 0.32f;
        private const string LeanKey = "dawn.lean";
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
        private readonly Ghost[] _ghosts = new Ghost[16];
        private readonly Streak[] _streaks = new Streak[48];
        private readonly Vector3[] _boltPoints = new Vector3[9];
        private readonly System.Collections.Generic.Dictionary<int, Mesh> _arcs = new System.Collections.Generic.Dictionary<int, Mesh>();
        private readonly Light _light;
        private readonly Transform _root;
        private float _lightPower;
        private int _nextSlash;
        private int _nextGhost;
        private int _nextStreak;
        private bool _lean = PlayerPrefs.GetInt(LeanKey, 0) == 1;

        /// <summary>최적화 모드. 켜면 적이 쓰러질 때 파편과 불꽃이 튀지 않는다. 다음에 켜도 남는다.</summary>
        public bool Lean
        {
            get => _lean;
            set => PlayerPrefs.SetInt(LeanKey, (_lean = value) ? 1 : 0);
        }

        public FxSystem(GameConfig config, Transform parent)
        {
            _root = new GameObject("Fx").transform;
            _root.SetParent(parent, false);
            _sparks = Create("Sparks", config.glowSpark, 1200, 6, 0, ParticleSystemRenderMode.Stretch);
            _glow = Create("Glow", config.glowDisc, 900, 2.5f, 0, ParticleSystemRenderMode.Billboard);
            _debris = Create("Debris", config.toon, 500, 0.6f, 2.6f, ParticleSystemRenderMode.Mesh);
            _rings = Create("Rings", config.glowRing, 200, 0, 0, ParticleSystemRenderMode.HorizontalBillboard);
            _pools = Create("Pools", config.glowDisc, 80, 0, 0, ParticleSystemRenderMode.HorizontalBillboard);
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
            for (int i = 0; i < _streaks.Length; i++)
            {
                var line = new GameObject("Streak").AddComponent<LineRenderer>();
                line.transform.SetParent(_root, false);
                line.sharedMaterial = config.glowSpark;
                line.useWorldSpace = true;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.numCornerVertices = 2;
                line.enabled = false;
                _streaks[i] = new Streak { Line = line };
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

        public void Hit(Vector3 position, Vector3 direction, Color color, bool heavy, bool killed)
        {
            int count = _lean && killed ? 0 : heavy ? 26 : 13;
            for (int i = 0; i < count; i++)
            {
                Vector3 spread = Quaternion.Euler(Random.Range(-38f, 14f), Random.Range(-46f, 46f), 0) * Vector3.forward;
                Vector3 velocity = Quaternion.LookRotation(direction) * spread * Random.Range(7f, heavy ? 27f : 19f);
                Emit(_sparks, position, velocity, Random.Range(0.1f, 0.2f), Random.Range(0.16f, 0.42f), Color.Lerp(new Color(1, 0.86f, 0.6f), color, Random.value * 0.5f));
            }
            Emit(_glow, position, Vector3.zero, heavy ? 2.7f : 1.7f, 0.1f, new Color(1, 0.8f, 0.5f, 0.55f));
            Emit(_glow, position, Vector3.zero, heavy ? 1f : 0.65f, 0.06f, Color.white);
            if (heavy) Ring(position, 4.4f, 0.26f, new Color(1, 0.8f, 0.5f, 0.8f));
            // 앞선 타격의 파편이 공중에 남아 쓰러질 때 나온 것처럼 보이므로, 최적화 모드에서는 매번 뺀다.
            if (!_lean) Debris(position, direction, color, heavy ? 7 : 3, 7);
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
            Ring(position, 5.5f * scale, 0.34f, color);
            Light(position, color, 22);
            if (_lean) return;
            Debris(position, direction, color, Mathf.RoundToInt(13 * scale), 10);
            for (int i = 0; i < 18 * scale; i++)
                Emit(_sparks, position, (Random.onUnitSphere + Vector3.up * 0.3f + direction * 0.5f) * Random.Range(4f, 15f), Random.Range(0.1f, 0.22f), Random.Range(0.25f, 0.6f), color);
            for (int i = 0; i < 6; i++)
                Emit(_glow, position + Random.insideUnitSphere * 0.4f * scale, Random.insideUnitSphere * 2 + Vector3.up, Random.Range(0.7f, 1.6f) * scale, Random.Range(0.2f, 0.45f), color * 0.7f);
        }

        public void Ring(Vector3 position, float size, float life, Color color)
        {
            position.y = Mathf.Max(0.12f, position.y * 0.3f);
            Emit(_rings, position, Vector3.zero, size, life, color);
        }

        /// <param name="killed">적이 쓰러지며 터지는 것이면 true.</param>
        public void Slam(Vector3 position, float radius, Color color, bool killed = false)
        {
            bool pieces = !_lean || !killed;
            Ring(position, radius * 2.5f, 0.42f, color);
            Ring(position, radius * 1.6f, 0.3f, Color.white * 0.8f);
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Emit(_dust, position + d * radius * 0.55f + Vector3.up * 0.2f, d * Random.Range(4f, 8f) + Vector3.up * Random.Range(0.4f, 1.6f), Random.Range(1f, 2.1f), Random.Range(0.35f, 0.75f), new Color(color.r, color.g, color.b, 0.16f));
                if (pieces) Emit(_sparks, position + d * 0.3f + Vector3.up * 0.2f, d * Random.Range(6f, 16f) + Vector3.up * Random.Range(2f, 9f), 0.16f, Random.Range(0.25f, 0.5f), color);
            }
            if (pieces) Debris(position + Vector3.up * 0.2f, Vector3.up * 0.8f, color, 13, 9);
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

        /// <param name="killed">보스가 쓰러진 마무리이면 true.</param>
        public void Burst(Vector3 position, float radius, bool killed = false)
        {
            var gold = new Color(1, 0.78f, 0.42f);
            Ring(position, radius * 2.3f, 0.6f, gold);
            Ring(position, radius * 1.7f, 0.42f, Color.white);
            Ring(position, radius * 1f, 0.3f, gold);
            // 큰 빌보드는 바닥에 잘린 선이 보이므로 바닥에 눕힌 빛을 쓴다.
            Emit(_pools, position + Vector3.up * 0.15f, Vector3.zero, radius * 2.6f, 0.4f, new Color(1, 0.6f, 0.25f, 0.42f));
            Emit(_glow, position + new Vector3(0, 2, -1.2f), Vector3.zero, 2.6f, 0.12f, new Color(1, 0.75f, 0.4f, 0.6f));
            int count = _lean && killed ? 0 : 110;
            for (int i = 0; i < count; i++)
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
            ghost.Life = GhostLife;
            ghost.Color = color;
            ghost.Material.SetColor(ColorId, color);
            ghost.Object.SetActive(true);
        }

        /// <summary>그 자리에 서 있는 잔상. life초 뒤에 사라진다.</summary>
        public void Statue(Vector3 position, Quaternion rotation, Color color, float life)
        {
            Transform root = Game.Player.Model.Root;
            int index = _nextGhost;
            Afterimage(Game.Player.Model, color);
            Ghost ghost = _ghosts[index];
            ghost.Life = life;
            foreach (Transform part in ghost.Transforms)
            {
                Vector3 local = root.InverseTransformPoint(part.position);
                Quaternion turn = Quaternion.Inverse(root.rotation) * part.rotation;
                part.SetPositionAndRotation(position + rotation * local, rotation * turn);
            }
        }

        private Streak TakeStreak(Color color, float width, float life, int points)
        {
            Streak streak = _streaks[_nextStreak];
            _nextStreak = (_nextStreak + 1) % _streaks.Length;
            streak.Time = 0;
            streak.Life = life;
            streak.Width = width;
            streak.Color = color;
            streak.Line.positionCount = points;
            streak.Line.widthMultiplier = width;
            streak.Line.startColor = streak.Line.endColor = color;
            streak.Line.enabled = true;
            return streak;
        }

        /// <summary>꺾인 번개.</summary>
        public void Bolt(Vector3 from, Vector3 to, Color color, float width)
        {
            Vector3 along = to - from;
            float bend = Mathf.Min(1.1f, along.magnitude * 0.13f);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < _boltPoints.Length; i++)
                {
                    float t = i / (_boltPoints.Length - 1f);
                    // 빛은 끝에서 옅어지므로 조금 길게 긋는다.
                    _boltPoints[i] = from + along * Mathf.Lerp(-0.12f, 1.12f, t);
                    if (i > 1 && i < _boltPoints.Length - 2) _boltPoints[i] += Random.insideUnitSphere * bend;
                }
                Streak streak = TakeStreak(pass == 0 ? color : Color.white, pass == 0 ? width * 1.7f : width * 0.6f, pass == 0 ? 0.24f : 0.16f, _boltPoints.Length);
                streak.Line.SetPositions(_boltPoints);
            }
        }

        /// <summary>바닥을 가르는 곧은 빛줄기.</summary>
        public void Beam(Vector3 origin, Vector3 direction, float length, float width, Color color)
        {
            Vector3 from = origin + Vector3.up * 0.5f - direction * (length * 0.12f), to = origin + direction * (length * 1.12f) + Vector3.up * 0.5f;
            for (int pass = 0; pass < 2; pass++)
            {
                Streak streak = TakeStreak(pass == 0 ? color : Color.white, width * (pass == 0 ? 1.9f : 0.7f), pass == 0 ? 0.36f : 0.22f, 2);
                streak.Line.SetPosition(0, from);
                streak.Line.SetPosition(1, to);
            }
            for (int i = 0; i < 16; i++)
                Emit(_sparks, origin + direction * Random.Range(0, length) + Vector3.up * 0.4f, Vector3.up * Random.Range(2f, 8f) + Random.insideUnitSphere * 3, 0.14f, Random.Range(0.2f, 0.45f), color);
        }

        /// <summary>칼날이 번뜩이는 작은 빛.</summary>
        public void Glint(Vector3 position, Color color)
        {
            Emit(_glow, position, Vector3.zero, 1.3f, 0.12f, color);
            Cut(position, 24, 2.2f, 0.07f, 0.14f, color);
        }

        /// <summary>화면에 곧게 그어지는 베인 자국. angle은 화면 가로에서 기운 각도.</summary>
        public void Cut(Vector3 center, float angle, float length, float width, float life, Color color)
        {
            Transform view = Game.Camera.Camera.transform;
            Vector3 along = Quaternion.AngleAxis(angle, view.forward) * view.right * (length * 0.5f);
            // 몸에 가리지 않게 화면 쪽으로 당긴다.
            center -= view.forward * 2;
            for (int pass = 0; pass < 2; pass++)
            {
                Streak streak = TakeStreak(pass == 0 ? color : Color.white, width * (pass == 0 ? 2.6f : 1), life * (pass == 0 ? 1 : 0.8f), 2);
                streak.Line.SetPosition(0, center - along);
                streak.Line.SetPosition(1, center + along);
            }
        }

        /// <summary>칼끼리 부딪힌 순간. 바로 시간이 멈추므로 불꽃을 이미 퍼진 모양으로 뿌린다.</summary>
        public void Parry(Vector3 contact, Vector3 direction)
        {
            var steel = new Color(0.62f, 0.88f, 1);
            Cut(contact, 0, 9, 0.2f, 0.2f, steel);
            Cut(contact, 90, 6, 0.17f, 0.18f, steel);
            Cut(contact, 38, 4, 0.1f, 0.14f, steel);
            Cut(contact, -38, 4, 0.1f, 0.14f, steel);
            Emit(_glow, contact, Vector3.zero, 3.4f, 0.14f, new Color(0.7f, 0.9f, 1, 0.6f));
            Emit(_glow, contact, Vector3.zero, 1.5f, 0.09f, Color.white);
            Ring(contact, 8, 0.34f, steel);
            Ring(contact, 4.6f, 0.24f, Color.white);
            Vector3 side = Vector3.Cross(Vector3.up, direction);
            for (int i = 0; i < 54; i++)
            {
                Vector3 fan = side * ((i % 2 == 0 ? 1 : -1) * Random.Range(0.35f, 1f)) - direction * Random.Range(0.1f, 0.8f) + Vector3.up * Random.Range(-0.1f, 0.9f);
                Vector3 velocity = fan.normalized * Random.Range(9f, 30f);
                Emit(_sparks, contact + velocity * Random.Range(0.01f, 0.06f), velocity, Random.Range(0.1f, 0.24f), Random.Range(0.22f, 0.55f),
                    Color.Lerp(new Color(1, 0.84f, 0.5f), Color.white, Random.value * 0.7f));
            }
            Light(contact, steel, 34);
        }

        /// <summary>안쪽 반지름에서 바깥 반지름까지 퍼지는 물결.</summary>
        public void Wave(Vector3 center, float inner, float outer, Color color)
        {
            Ring(center, outer * 2.1f, 0.4f, color);
            float middle = (inner + outer) / 2;
            int count = Mathf.Clamp(Mathf.RoundToInt(middle * 6), 12, 60);
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 p = center + d * Random.Range(Mathf.Max(0.3f, inner), outer);
                Emit(_dust, p + Vector3.up * 0.2f, d * 3 + Vector3.up * Random.Range(1f, 2.6f), Random.Range(1f, 1.9f), Random.Range(0.3f, 0.6f), new Color(color.r, color.g, color.b, 0.18f));
                Emit(_sparks, p + Vector3.up * 0.2f, d * 3 + Vector3.up * Random.Range(4f, 11f), 0.15f, Random.Range(0.25f, 0.5f), color);
            }
            Light(center + Vector3.up, color, 26);
        }

        /// <summary>플레이어 마법이 터질 때.</summary>
        /// <param name="killed">쓰러진 적이 터지는 것이면 true.</param>
        public void Blast(Vector3 center, float radius, Color color, bool killed = false)
        {
            Ring(center, radius * 2.4f, 0.4f, color);
            Ring(center, radius * 1.5f, 0.28f, Color.white * 0.8f);
            Glow(center, radius * 2.6f, 0.32f, new Color(color.r, color.g, color.b, 0.5f));
            Emit(_glow, center + Vector3.up * 0.8f, Vector3.zero, Mathf.Min(3, radius * 1.2f), 0.12f, new Color(color.r, color.g, color.b, 0.6f));
            int count = _lean && killed ? 0 : Mathf.Clamp(Mathf.RoundToInt(radius * 11), 14, 48);
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2;
                var d = new Vector3(Mathf.Cos(a), Random.Range(0.15f, 1.1f), Mathf.Sin(a));
                Emit(_sparks, center + Vector3.up * 0.3f + d * 0.4f, d * Random.Range(5f, 9f + radius * 3), Random.Range(0.11f, 0.24f), Random.Range(0.25f, 0.6f), Color.Lerp(color, Color.white, Random.value * 0.4f));
            }
            Light(center + Vector3.up * 1.5f, color, 14 + radius * 4);
        }

        /// <summary>바닥에 눕힌 빛.</summary>
        public void Glow(Vector3 center, float size, float life, Color color) => Emit(_pools, center + Vector3.up * 0.14f, Vector3.zero, size, life, color);

        /// <summary>가운데로 휘말려 드는 빛.</summary>
        public void Swirl(Vector3 center, float radius, Color color)
        {
            float a = Random.value * Mathf.PI * 2;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            float r = radius * Random.Range(0.6f, 1f);
            Vector3 speed = (-d * 1.5f + Vector3.Cross(Vector3.up, d) * 1.2f).normalized * (r / 0.3f);
            Emit(_sparks, center + d * r, speed, 0.16f, 0.3f, color);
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
                float t = ghost.Time / ghost.Life;
                if (t >= 1) ghost.Object.SetActive(false);
                else ghost.Material.SetColor(ColorId, ghost.Color * ((1 - t) * (1 - t)));
            }
            foreach (Streak streak in _streaks)
            {
                if (!streak.Line.enabled) continue;
                streak.Time += dt;
                float t = streak.Time / streak.Life;
                if (t >= 1)
                {
                    streak.Line.enabled = false;
                    continue;
                }
                streak.Line.widthMultiplier = streak.Width * (1 - t * 0.6f);
                Color color = streak.Color * (1 - t);
                streak.Line.startColor = streak.Line.endColor = color;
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
