using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>장마다 하늘섬을 새로 만든다. 카메라가 남쪽에 있으므로 높은 장식은 북쪽에만 둔다.</summary>
    public sealed class IslandBuilder
    {
        private readonly GameConfig _config;
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<Vector3> _braziers = new List<Vector3>();
        private readonly List<Light> _lights = new List<Light>();
        private readonly List<Transform> _floaters = new List<Transform>();
        private GameObject _root;
        private Material _emblem;
        private Material _floor;
        private float _fire;
        private float _fireGoal;
        private float _flameTimer;
        private float _brazierLight;

        public IReadOnlyList<Vector3> Braziers => _braziers;
        public IslandTraps Traps { get; private set; }
        public GameObject Seals { get; private set; }

        public IslandBuilder(GameConfig config) => _config = config;

        public void Build(ChapterDefinition chapter, Arena arena)
        {
            Clear();
            arena.Reset(chapter.arenaRadius);
            _root = new GameObject("Island");
            var random = new System.Random(chapter.seed);
            float R = chapter.arenaRadius;
            Color stone = chapter.palette.stone;
            Color dark = Color.Lerp(stone, Color.black, 0.5f);
            stone.a = dark.a = 0;
            Color accent = chapter.palette.accent;
            float peak = Mathf.Max(accent.maxColorComponent, 0.01f);
            Color glow = new Color(accent.r / peak, accent.g / peak, accent.b / peak, 0.55f);
            _brazierLight = 5;

            _floor = FloorMaterial(chapter.style, R);
            Add(Ground(chapter, R), "Ground", _floor);
            Add(Rim(chapter, R, dark), "Coping", _config.toon);
            Add(Underside(chapter, dark, R), "Underside", _config.toon);

            Color line = glow * 0.7f;
            line.a = glow.a;
            _emblem = new Material(_config.toon);
            var emblem = new MeshKit(chapter.seed) { Variation = 0 };
            // The painted center stays open. The inlay follows the playable rim.
            emblem.At(Vector3.up * 0.026f).FlatRing(R - 0.42f, R - 0.39f, 128, line * 0.78f);
            for (int i = 0; i < 48; i++)
            {
                float a = i * 7.5f;
                emblem.At(Vector3.up * 0.03f, new Vector3(0, a, 0))
                    .FlatRing(R - 0.28f, R - 0.21f, 3, line, 0.8f, 6.7f);
                if (i % 3 == 0)
                    emblem.At(Quaternion.Euler(0, a, 0) * Vector3.right * (R - 0.27f) + Vector3.up * 0.04f,
                        new Vector3(0, a, 90), new Vector3(1, 1, 0.6f)).Crystal(0.12f, 0.38f, 0.26f, 4, line);
            }
            Add(emblem, "Emblem", _emblem, false);

            for (int i = 0; i < 4; i++)
            {
                float angle = (45 + i * 90) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (R - 1.6f);
                Brazier(p, stone, dark, chapter);
                arena.AddObstacle(p, 0.62f);
            }

            switch (chapter.style)
            {
                case IslandStyle.Garden: Garden(chapter, arena, random, stone, dark, R); break;
                case IslandStyle.BellTower: BellTower(chapter, arena, random, stone, dark, glow, R); break;
                case IslandStyle.Dunes: Dunes(chapter, arena, stone, dark, glow, R); break;
                case IslandStyle.Frost: Frost(chapter, arena, stone, dark, glow, R); break;
                case IslandStyle.Grove: Grove(chapter, arena, random, stone, dark, glow, R); break;
                default: Throne(chapter, stone, dark, glow, R); break;
            }
            var plates = new MeshKit(chapter.seed + 301) { Variation = 0.02f };
            var burst = new MeshKit(chapter.seed + 302);
            Transform eruption = new GameObject("Eruption").transform;
            eruption.SetParent(_root.transform, false);
            Traps = new IslandTraps(chapter, arena, plates, burst, eruption);
            Seals = Add(plates, "Pressure seals", _config.toon, false);
            Seals.SetActive(false);
            Add(Ornaments(chapter, arena), "Island ornaments", _config.toon);
            if (chapter.style == IslandStyle.Garden || chapter.style == IslandStyle.Frost || chapter.style == IslandStyle.Grove)
                Add(burst, "Spines", _config.toon, false).transform.SetParent(eruption, false);
            FarIslands(chapter, stone);
            SetFire(0, true);
        }

        public void SetFire(float level, bool instant = false)
        {
            _fireGoal = level;
            if (instant) _fire = level;
        }

        public void Tick(float dt)
        {
            if (_root == null) return;
            _fire = Mathf.MoveTowards(_fire, _fireGoal, dt * 0.8f);
            float flicker = 0.88f + 0.12f * Mathf.Sin(Time.time * 11) * Mathf.Sin(Time.time * 7.3f);
            foreach (Light light in _lights) light.intensity = _brazierLight * (0.35f + _fire * 0.9f) * flicker;
            _emblem.SetFloat("_EmissionBoost", (0.2f + _fire * 0.9f) * (0.9f + 0.1f * Mathf.Sin(Time.time * 1.6f)));

            _flameTimer -= dt;
            if (_flameTimer <= 0)
            {
                _flameTimer = 0.035f;
                foreach (Vector3 p in _braziers) Game.Fx.Flame(p + Vector3.up * 1.35f, 0.55f + _fire * 0.65f);
            }
            for (int i = 0; i < _floaters.Count; i++)
            {
                Transform f = _floaters[i];
                Vector3 p = f.localPosition;
                p.y += Mathf.Sin(Time.time * 0.5f + i * 1.7f) * 0.12f * dt;
                f.localPosition = p;
                f.Rotate(0, dt * (i % 2 == 0 ? 2 : -3), 0, Space.World);
            }
        }

        public void Clear()
        {
            foreach (Mesh mesh in _meshes) Object.Destroy(mesh);
            _meshes.Clear();
            _braziers.Clear();
            _lights.Clear();
            _floaters.Clear();
            if (_floor != null) Object.Destroy(_floor);
            if (_emblem != null) Object.Destroy(_emblem);
            if (_root != null) Object.Destroy(_root);
            _root = null;
        }

        private GameObject Add(MeshKit kit, string name, Material material, bool shadows = true)
        {
            GameObject go = kit.Spawn(name, _root.transform, material, shadows);
            _meshes.Add(go.GetComponent<MeshFilter>().sharedMesh);
            return go;
        }

        private Material FloorMaterial(IslandStyle style, float radius)
        {
            // The atlas is in story order, unlike the serialized IslandStyle values.
            int tile = style switch
            {
                IslandStyle.Garden => 0,
                IslandStyle.Dunes => 1,
                IslandStyle.Frost => 2,
                IslandStyle.BellTower => 3,
                IslandStyle.Grove => 4,
                _ => 5
            };
            var floor = new Material(_config.toon);
            floor.EnableKeyword("_PAINTED_FLOOR");
            floor.SetTexture("_Pavement", Resources.Load<Texture2D>("DawnArt/Sanctuaries"));
            float size = (radius + 0.72f) * 2;
            // The painted row boundary is at y=478 on the 1024px sheet.
            floor.SetVector("_IslandUV", new Vector4(1 / (3 * size), (tile < 3 ? 0.463f : 0.527f) / size,
                (tile % 3 + 0.5f) / 3, tile < 3 ? 0.766f : 0.267f));
            floor.SetColor("_RimColor", Color.black);
            floor.SetColor("_Tint", style switch
            {
                IslandStyle.Dunes => new Color(0.73f, 0.74f, 0.85f),
                IslandStyle.Frost => new Color(0.72f, 0.77f, 0.85f),
                IslandStyle.Grove => new Color(0.75f, 1, 0.96f),
                IslandStyle.Throne => new Color(0.94f, 1, 1),
                _ => Color.white
            });
            return floor;
        }

        private static MeshKit Ground(ChapterDefinition chapter, float R)
        {
            var kit = new MeshKit(chapter.seed) { Variation = 0 };
            // One continuous disc allows the painting to span the arena without seams.
            kit.Lathe(new[] { new Vector2(R + 0.1f, -1.1f), new Vector2(R + 0.48f, -0.3f),
                new Vector2(R + 0.37f, 0) }, 128, ModelFactory.Rgb("#333550"), 0, new Color(1, 1, 1, 0));
            return kit;
        }

        private static MeshKit Rim(ChapterDefinition chapter, float radius, Color dark)
        {
            var kit = new MeshKit(chapter.seed + 404);
            Color stone = chapter.palette.stone;
            stone.a = 0;
            bool wild = chapter.style == IslandStyle.Garden || chapter.style == IslandStyle.Grove;
            for (int i = 0; i < 96; i++)
            {
                float a = i * 3.75f;
                Quaternion turn = Quaternion.Euler(0, a, 0);
                Vector3 at = turn * Vector3.forward * (radius + 0.31f);
                kit.At(at + Vector3.down * kit.Random(0.2f, 0.34f), new Vector3(kit.Random(-8, 8), a, 0))
                   .Box(new Vector3(radius * 0.065f, 0.64f, kit.Random(0.55f, 0.94f)), Color.Lerp(dark, stone, kit.Random(0.3f, 0.87f)), 0.93f);
                if (!wild || i % 5 >= 3) continue;
                Color leaf = Color.Lerp(chapter.palette.foliage, new Color(0.11f, 0.65f, 0.51f), 0.35f);
                leaf.a = 0;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 p = at + turn * new Vector3(kit.Random(-0.57f, 0.57f), 0.1f, kit.Random(-0.74f, 0.32f));
                    kit.At(p, new Vector3(kit.Random(28, 72), kit.Random(0, 360), 0), new Vector3(1, 1, 0.31f))
                        .Crystal(0.16f, kit.Random(0.28f, 0.76f), 0.18f, 4, dark, leaf);
                }
            }
            return kit;
        }


        // Decorative silhouettes stay close to collision footprints or outside the arena.
        private static MeshKit Ornaments(ChapterDefinition chapter, Arena arena)
        {
            var kit = new MeshKit(chapter.seed + 415) { Variation = 0.045f };
            var gold = ModelFactory.Rgb("#DAA863", 0.12f);
            var ink = ModelFactory.Rgb("#192137");
            var jade = ModelFactory.Rgb("#147463");
            var glow = ModelFactory.Rgb("#FFBE64", 0.55f);
            void Lotus(Vector3 p, float size)
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = 137.5f * i;
                    bool inner = i >= 9;
                    var turn = Quaternion.Euler(0, a, 0);
                    var petal = ModelFactory.Rgb(inner ? "#FFE1BC" : "#ED90A5", 0.12f);
                    kit.At(p + turn * new Vector3(0, 0.08f, inner ? 0.14f : 0.31f) * size,
                        new Vector3(inner ? 25 : 58, a, 0), new Vector3(1, 1, 0.33f) * size)
                        .Crystal(0.17f, inner ? 0.36f : 0.46f, 0.28f, 5, jade, petal);
                }
                kit.At(p + Vector3.up * 0.31f * size).Rock(Vector3.one * 0.105f * size, glow, 0.05f);
            }
            for (int i = 0; i < 12; i++)
            {
                float a = 30 * i + 12;
                var turn = Quaternion.Euler(0, a, 0);
                Vector3 p = turn * new Vector3(0, 0.14f, arena.Radius + 0.29f);
                switch (chapter.style)
                {
                    case IslandStyle.Garden:
                        Lotus(p, 1.14f);
                        Lotus(p + turn * Vector3.left * 1.03f, 0.53f);
                        break;
                    case IslandStyle.Dunes:
                        kit.At(p, new Vector3(0, a, 0)).Box(new Vector3(2.3f, 0.25f, 0.76f), ink, 0.91f);
                        for (int k = -2; k <= 2; k++)
                            kit.At(p + turn * new Vector3(k * 0.38f, 0.14f, 0),new Vector3(0,a+45,0))
                                .Crystal(0.23f, k==0 ? 0.63f : 0.16f, 0.13f, 4, gold, k==0 ? jade : gold);
                        break;
                    case IslandStyle.Frost:
                        for (int k = -2; k <= 2; k++)
                            kit.At(p + turn * Vector3.right * (k * 0.23f), new Vector3(16, a, -k * 24))
                                .Crystal(0.15f, 1.18f - Mathf.Abs(k) * 0.34f, 0.28f, 5, ink, ModelFactory.Rgb("#79BBD9", 0.17f));
                        break;
                    case IslandStyle.BellTower:
                        kit.At(p).FlatRing(0.52f, 0.76f, 24, gold);
                        for (int k = 0; k < 12; k++)
                            kit.At(p + Quaternion.Euler(0,k*30,0) * Vector3.forward * 0.76f,new Vector3(0,k*30,0))
                                .Box(new Vector3(0.19f,0.08f,0.25f),gold);
                        kit.At(p).Crystal(0.23f,0.46f,0.3f,6,ink,ModelFactory.Rgb("#AC81DF",0.37f));
                        break;
                    case IslandStyle.Grove:
                        float h = p.z > 0 ? 1.9f : 0.69f;
                        kit.At(p).Lathe(new[] {new Vector2(0.16f,-0.19f), new Vector2(0.06f,h)},7,ink);
                        kit.At(p+Vector3.up*h).Rock(new Vector3(0.23f,0.39f,0.23f),ModelFactory.Rgb("#D9FF7C",0.75f));
                        for (int k=-1;k<=1;k+=2)
                            kit.At(p + Vector3.up * (h + k * 0.34f)).Crystal(0.34f,0.15f,0.12f,6,gold,ink);
                        break;
                    default:
                        float length = p.z > 1 ? 2.7f : 0.67f;
                        kit.At(p,new Vector3(15,a,0)).Crystal(0.33f,length,0.35f,5,ink,ModelFactory.Rgb("#691837"));
                        kit.At(p+turn*new Vector3(0,length*0.49f,-0.045f),new Vector3(15,a,0))
                            .Crystal(0.12f,length*0.51f,length*0.42f,4,gold,ModelFactory.Rgb("#EB6047",0.43f));
                        break;
                }
            }
            foreach (var obstacle in arena.Obstacles)
            {
                if (obstacle.Position.magnitude > arena.Radius * 0.8f) continue;
                var at = obstacle.Position + Vector3.up * 0.022f;
                kit.At(at).FlatRing(0.8f, 0.835f, 32, gold);
                if (chapter.style == IslandStyle.Garden)
                {
                    Lotus(at + Vector3.back * 0.59f + Vector3.up * 0.17f, 0.72f);
                    for (int n=0;n<9;n++)
                        kit.At(at + Quaternion.Euler(0,n*40,0) * new Vector3(0,0.26f,0.56f),
                            new Vector3(52,n*40,0)).Crystal(0.13f,0.28f,0.16f,5,ink,jade);
                }
            }
            return kit;
        }

        private static MeshKit Underside(ChapterDefinition chapter, Color dark, float R)
        {
            var kit = new MeshKit(chapter.seed + 5) { Variation = 0.12f };
            kit.Lathe(new[]
            {
                new Vector2(R * 0.1f, -R * 1.05f), new Vector2(R * 0.32f, -R * 0.7f), new Vector2(R * 0.62f, -R * 0.4f),
                new Vector2(R * 0.9f, -R * 0.18f), new Vector2(R + 0.5f, -0.75f)
            }, 17, dark, 0.13f);
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2 + kit.Random(-0.1f, 0.1f);
                float r = R + kit.Random(-0.2f, 0.9f);
                kit.At(new Vector3(Mathf.Cos(a) * r, kit.Random(-1.4f, -0.8f), Mathf.Sin(a) * r), new Vector3(kit.Random(-12, 12), a * 40, kit.Random(-12, 12)))
                    .Rock(new Vector3(kit.Random(0.7f, 1.5f), kit.Random(0.7f, 1.7f), kit.Random(0.7f, 1.4f)), dark, 0.2f, 6);
            }
            return kit;
        }

        private void Brazier(Vector3 position, Color stone, Color dark, ChapterDefinition chapter)
        {
            var kit = new MeshKit(chapter.seed + _braziers.Count);
            Color metal = Color.Lerp(dark, new Color(0.55f, 0.4f, 0.25f), 0.4f);
            metal.a = 0;
            kit.At(position).Lathe(new[] { new Vector2(0.55f, 0), new Vector2(0.48f, 0.2f), new Vector2(0.22f, 0.3f), new Vector2(0.18f, 0.85f), new Vector2(0.3f, 0.95f) }, 8, stone);
            kit.At(position + Vector3.up * 0.92f).Lathe(new[] { new Vector2(0.24f, 0), new Vector2(0.56f, 0.25f), new Vector2(0.6f, 0.36f), new Vector2(0.46f, 0.32f) }, 8, metal);
            kit.At(position + Vector3.up * 1.2f).Lathe(new[] { new Vector2(0.44f, 0), new Vector2(0.3f, 0.1f) }, 7, new Color(1, 0.6f, 0.25f, 1));
            Color brass = ModelFactory.Rgb("#DBA464", 0.08f);
            kit.At(position).Lathe(new[] { new Vector2(0.5f, 0.17f), new Vector2(0.46f, 0.24f) }, 12, brass);
            kit.At(position + Vector3.up * 1.23f).FlatRing(0.45f, 0.62f, 16, brass);
            for (int i = 0; i < 8; i++)
            {
                var turn = Quaternion.Euler(0, i * 45, 0);
                kit.At(position + turn * new Vector3(0, 1.2f, 0.54f), new Vector3(18, i * 45, 0))
                    .Crystal(0.105f, i % 2 == 0 ? 0.39f : 0.2f, 0.2f, 4, metal, brass);
            }
            Add(kit, "Brazier", _config.toon);
            _braziers.Add(position);

            var light = new GameObject("BrazierLight").AddComponent<Light>();
            light.transform.SetParent(_root.transform, false);
            light.transform.position = position + new Vector3(0, 2.1f, 0);
            light.type = LightType.Point;
            light.range = 9;
            light.color = new Color(1, 0.66f, 0.34f);
            light.shadows = LightShadows.None;
            _lights.Add(light);
        }

        private void Pillar(MeshKit kit, Vector3 p, float height, float radius, Color stone, Color dark, bool broken)
        {
            kit.At(p, new Vector3(0, kit.Random(0, 45), 0)).Box(new Vector3(radius * 2.7f, 0.34f, radius * 2.7f), dark, 0.9f);
            kit.At(p + Vector3.up * 0.16f, new Vector3(0, kit.Random(0, 60), 0)).Lathe(new[]
            {
                new Vector2(radius * 1.12f, 0), new Vector2(radius, 0.18f), new Vector2(radius * 0.88f, height * 0.6f), new Vector2(radius * 0.92f, height)
            }, 8, stone, broken ? 0.04f : 0.01f);
            Color band = ModelFactory.Rgb("#B89060", 0.04f);
            kit.At(p).Lathe(new[] { new Vector2(radius * 1.09f, 0.26f), new Vector2(radius * 1.1f, 0.34f) }, 12, band);
            kit.At(p + Vector3.up * (height - 0.1f)).Lathe(new[] { new Vector2(radius, 0), new Vector2(radius * 1.09f, 0.08f) }, 12, band);
            if (broken)
                for (int i = 0; i < 4; i++)
                    kit.At(p + new Vector3(kit.Random(-0.4f, 0.4f) * radius, height + kit.Random(-0.05f, 0.25f), kit.Random(-0.4f, 0.4f) * radius), new Vector3(kit.Random(-20, 20), kit.Random(0, 90), kit.Random(-20, 20)), Vector3.one * radius)
                        .Rock(new Vector3(0.62f, 0.45f, 0.62f), stone, 0.2f, 5);
            else
                kit.At(p + Vector3.up * (height + 0.28f)).Box(new Vector3(radius * 2.6f, 0.32f, radius * 2.6f), dark, 1.08f);
        }

        private void Garden(ChapterDefinition chapter, Arena arena, System.Random random, Color stone, Color dark, float R)
        {
            var kit = new MeshKit(chapter.seed + 9);
            float[] angles = { 12, 100, 168, 262 };
            for (int i = 0; i < angles.Length; i++)
            {
                float a = angles[i] * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R * 0.58f;
                Pillar(kit, p, i == 1 ? 2.6f : 0.75f + i * 0.2f, 0.52f, stone, dark, true);
                arena.AddObstacle(p, 0.72f);
            }
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(25, 155, i / 6f) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + 0.35f) + Vector3.down * 0.83f;
                Pillar(kit, p, i % 2 == 0 ? 3.9f : 2 + (i % 3) * 0.6f, 0.44f, stone, dark, i % 2 == 1);
            }
            float half = 65f / 3;
            float ring = (R + 0.35f) * Mathf.Cos(half * Mathf.Deg2Rad);
            float span = (R + 0.35f) * Mathf.Sin(half * Mathf.Deg2Rad);
            for (int i = 0; i < 2; i++)
            {
                float degrees = i == 0 ? 90 : 90 + half * 2;
                float a = degrees * Mathf.Deg2Rad;
                kit.At(new Vector3(Mathf.Cos(a) * ring, 3.46f, Mathf.Sin(a) * ring), new Vector3(0, 90 - degrees, 0), new Vector3(1, 0.62f, 1))
                    .Torus(span, 0.36f, 15, stone, 0, i == 0 ? 180 : 68);
            }
            Add(kit, "Ruins", _config.toon);
            Add(Tree(chapter, new Vector3(-R * 0.62f, -0.1f, R * 0.86f), dark), "Tree", _config.grass);
            Add(Tree(chapter, new Vector3(R * 0.8f, -0.1f, R * 0.68f), dark), "Tree", _config.grass);
            Grass(chapter, arena, random, R, 66, 26);
        }

        private static MeshKit Tree(ChapterDefinition chapter, Vector3 p, Color dark)
        {
            var kit = new MeshKit(chapter.seed + (int)(p.x * 10)) { Variation = 0.12f };
            kit.At(p, new Vector3(6, 0, 8)).Lathe(new[] { new Vector2(0.5f, 0), new Vector2(0.27f, 0.7f), new Vector2(0.22f, 2.4f), new Vector2(0.12f, 3.4f) }, 6, dark, 0.1f);
            Color leaf = chapter.palette.foliage;
            leaf.a = 0.03f;
            for (int i = 0; i < 7; i++)
            {
                float a = i * 2.4f;
                float r = i == 0 ? 0 : 1.15f;
                kit.At(p + new Vector3(Mathf.Cos(a) * r - 0.4f, 3.3f + kit.Random(-0.4f, 0.8f), Mathf.Sin(a) * r + 0.3f), new Vector3(0, i * 50, 0))
                    .Rock(new Vector3(1.1f, 0.75f, 1.1f) * kit.Random(0.75f, 1.15f), Color.Lerp(leaf, Color.white, kit.Random(0f, 0.16f)), 0.16f, 7);
            }
            return kit;
        }

        private void Grass(ChapterDefinition chapter, Arena arena, System.Random random, float R, int clumps, int blades)
        {
            var kit = new MeshKit(chapter.seed + 21) { Variation = 0.15f };
            Color root = Color.Lerp(chapter.palette.foliage, Color.black, 0.45f);
            Color tip = Color.Lerp(chapter.palette.foliage, Color.white, 0.03f);
            Color petal = new Color(1, 0.85f, 0.55f, 0.8f);
            for (int i = 0; i < clumps; i++)
            {
                float a = (float)random.NextDouble() * Mathf.PI * 2;
                float r = R * Mathf.Pow((float)random.NextDouble(), 0.26f) * 1.02f;
                var p = new Vector3(Mathf.Cos(a) * r, -0.03f, Mathf.Sin(a) * r);
            if (r < R * 0.76f || arena.Hits(p, 0)) continue;
                for (int b = 0; b < blades; b++)
                {
                    float qa = kit.Random(0, 6.28f), qr = kit.Random(0f, 1f) * 0.75f;
                    Vector3 q = p + new Vector3(Mathf.Cos(qa) * qr, 0, Mathf.Sin(qa) * qr);
                    kit.Transform = Matrix4x4.identity;
                    kit.GrassBlade(q, kit.Random(0.3f, 0.72f) * (1.15f - qr), 0.065f, kit.Random(0, 6.28f), root, tip);
                }
                if (i % 5 != 0) continue;
                Vector3 f = p + new Vector3(0.1f, 0.5f, 0);
                kit.At(f).Crystal(0.052f, 0.055f, 0.05f, 5, petal);
                for (int k = 0; k < 5; k++)
                    kit.At(f, new Vector3(64, k * 72, 0), new Vector3(1, 1, 0.34f))
                       .Crystal(0.072f, 0.18f, 0.02f, 4, new Color(0.9f, 0.89f, 0.8f, 0.08f));
            }
            Add(kit, "Grass", _config.grass, false);
        }

        private void BellTower(ChapterDefinition chapter, Arena arena, System.Random random, Color stone, Color dark, Color glow, float R)
        {
            var kit = new MeshKit(chapter.seed + 9);
            for (int i = 0; i < 6; i++)
            {
                float a = (30 + i * 60) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R * 0.6f;
                if (i == 4) continue;
                Pillar(kit, p, p.z > 1 ? 3.1f : 0.7f, 0.46f, stone, dark, p.z <= 1 || i == 1);
                arena.AddObstacle(p, 0.64f);
            }
            Vector3 tower = new Vector3(0, -0.2f, R + 1.7f);
            for (int side = -1; side <= 1; side += 2)
            {
                Pillar(kit, tower + Vector3.right * side * 2.6f, 6.2f, 0.72f, stone, dark, false);
                Pillar(kit, tower + new Vector3(side * 6.2f, 0, -1.6f), 3.6f, 0.56f, stone, dark, side < 0);
                Pillar(kit, tower + new Vector3(side * 9.6f, 0, -4.4f), 2.2f, 0.5f, stone, dark, true);
            }
            kit.At(tower + Vector3.up * 6.9f).Torus(2.6f, 0.4f, 12, stone, 0, 180);
            kit.At(tower + Vector3.up * 6.8f).Box(new Vector3(6.2f, 0.4f, 0.8f), dark);
            Color bronze = new Color(0.62f, 0.42f, 0.2f, 0.04f);
            kit.At(tower + Vector3.up * 3.9f, new Vector3(0, 0, 7)).Lathe(new[] { new Vector2(1.5f, 0), new Vector2(1.22f, 0.36f), new Vector2(0.92f, 1.3f), new Vector2(0.72f, 1.95f), new Vector2(0.2f, 2.35f) }, 12, bronze);
            kit.At(tower + Vector3.up * 4.25f, new Vector3(0, 0, 7)).Lathe(new[] { new Vector2(1.27f, 0), new Vector2(1.25f, 0.12f) }, 12, glow);
            Add(kit, "Ruins", _config.toon);

            for (int i = 0; i < 9; i++)
            {
                float a = (i * 40 + 12) * Mathf.Deg2Rad;
                var shard = new MeshKit(chapter.seed + 70 + i);
                float s = shard.Random(0.5f, 1.3f);
                shard.Rock(new Vector3(0.8f, 0.55f, 0.8f) * s, stone, 0.22f, 6);
                shard.At(Vector3.up * 0.4f * s, new Vector3(12, i * 40, 6)).Crystal(0.24f * s, 0.95f * s, 0.2f, 5, glow, glow);
                GameObject go = Add(shard, "Floater", _config.toon);
                go.transform.position = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + 2.6f + (i % 3) * 1.2f) + Vector3.up * shard.Random(-1.4f, a < Mathf.PI ? 2.6f : -0.4f);
                _floaters.Add(go.transform);
            }
            Grass(chapter, arena, random, R, 46, 22);
        }

        private void Throne(ChapterDefinition chapter, Color stone, Color dark, Color glow, float R)
        {
            var kit = new MeshKit(chapter.seed + 9);
            for (int i = 0; i < 26; i++)
            {
                float a = (i / 26f * 360 + kit.Random(-4, 4)) * Mathf.Deg2Rad;
                bool north = Mathf.Sin(a) > 0.1f;
                float height = north ? kit.Random(1.8f, 5.2f) : kit.Random(0.4f, 0.9f);
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + kit.Random(0.5f, 1.5f)) + Vector3.down * 0.4f;
                kit.At(p, new Vector3(Mathf.Sin(a) * 16, 0, -Mathf.Cos(a) * 16)).Crystal(kit.Random(0.3f, 0.62f), height, 0.8f, 5, dark, stone);
            }
            Vector3 throne = new Vector3(0, -0.2f, R + 1.6f);
            for (int i = 0; i < 4; i++) kit.At(throne + new Vector3(0, i * 0.35f, i * 0.5f)).Box(new Vector3(6.4f - i, 0.42f, 3.2f - i * 0.5f), i % 2 == 0 ? stone : dark, 0.97f);
            kit.At(throne + new Vector3(0, 3, 1.4f)).Box(new Vector3(1.9f, 4.2f, 0.5f), dark, 0.72f);
            for (int i = -2; i <= 2; i++) kit.At(throne + new Vector3(i * 0.46f, 5 - Mathf.Abs(i) * 0.4f, 1.4f), new Vector3(0, 0, -i * 11)).Crystal(0.2f, 1.7f - Mathf.Abs(i) * 0.25f, 0.3f, 4, stone, dark);
            kit.At(throne + new Vector3(0, 4.4f, 2.1f)).Torus(4.6f, 0.2f, 40, stone).Torus(4.2f, 0.06f, 40, glow);
            for (int i = 0; i < 16; i++)
                kit.At(throne + new Vector3(0, 4.4f, 2.1f) + Quaternion.Euler(0, 0, i * 22.5f) * Vector3.up * 4.8f, new Vector3(0, 0, i * 22.5f)).Crystal(0.18f, i % 2 == 0 ? 1.5f : 0.8f, 0.2f, 4, stone, dark);
            Add(kit, "Ruins", _config.toon);
        }

        /// <summary>모래에 반쯤 묻힌 유적과 유리 기둥.</summary>
        private void Dunes(ChapterDefinition chapter, Arena arena, Color stone, Color dark, Color glow, float R)
        {
            var kit = new MeshKit(chapter.seed + 9);
            Color sand = Color.Lerp(stone, chapter.palette.foliage, 0.5f);
            sand.a = 0;
            Color glass = glow;
            glass = Color.Lerp(glass, dark, 0.35f);
            glass.a = 0.05f;
            for (int i = 0; i < 9; i++)
            {
                float a = (15 + i * 19 + kit.Random(-5, 5)) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + kit.Random(0.6f, 2)) + Vector3.down * 0.5f;
                float height = kit.Random(1.8f, 5.6f);
                kit.At(p, new Vector3(kit.Random(-14, 14), i * 50, kit.Random(-18, 18))).Prism(kit.Random(0.4f, 0.85f), height, dark, glass);
                kit.At(p + new Vector3(0.6f, 0, -0.4f), new Vector3(10, i * 70, 24)).Prism(0.3f, height * 0.5f, dark, glass);
            }
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2 + 0.2f;
                kit.At(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + 0.2f) + Vector3.down * 0.35f, new Vector3(0, -a * Mathf.Rad2Deg + 90, 0)).Rock(new Vector3(kit.Random(1.6f, 2.8f), 0.55f, 0.9f), sand, 0.08f, 8);
            }
            float[] angles = { 40, 140, 250 };
            foreach (float degrees in angles)
            {
                float a = degrees * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R * 0.56f;
                bool tall = degrees < 180;
                kit.At(p, new Vector3(5, degrees, -7)).Prism(0.55f, tall ? 2.2f : 0.7f, dark, glass);
                kit.At(p + new Vector3(0.45f, 0, -0.25f), new Vector3(8, 0, -30)).Prism(0.28f, tall ? 1.2f : 0.5f, dark, glass);
                arena.AddObstacle(p, 0.72f);
            }
            // 모래에 묻힌 큰 문
            Vector3 gate = new Vector3(0, -2.2f, R + 2.4f);
            for (int side = -1; side <= 1; side += 2) kit.At(gate + new Vector3(side * 3.1f, 3.2f, 0), new Vector3(0, 0, side * -3)).Box(new Vector3(1.5f, 6.8f, 1.4f), stone, 0.82f);
            kit.At(gate + new Vector3(0.2f, 6.9f, 0), new Vector3(0, 0, -4)).Box(new Vector3(8.4f, 1.1f, 1.7f), dark, 0.94f);
            kit.At(gate + new Vector3(0.2f, 5.2f, 0.1f)).Torus(1.05f, 0.12f, 24, glow);
            Color band = ModelFactory.Rgb("#E4AA59", 0.09f);
            for (int side = -1; side <= 1; side += 2)
            {
                var basePoint = gate + new Vector3(side * 3.1f, 3.2f, 0);
                var tilt = new Vector3(0, 0, side * -3);
                for (int k = 0; k < 3; k++)
                    kit.At(basePoint + Quaternion.Euler(tilt) * Vector3.up * (2.1f + k * 0.4f), tilt)
                       .Box(new Vector3(1.5f, k == 1 ? 0.28f : 0.09f, 1.42f), k == 1 ? dark : band);
                kit.At(basePoint + Vector3.back * 0.68f, tilt).Crystal(0.15f, 1.72f, 1.1f, 4, band);
            }
            kit.At(gate + new Vector3(0.2f, 5.2f, 0.1f)).Torus(1.36f, 0.045f, 32, band);
            for (int n = 0; n < 12; n++)
                kit.At(gate + new Vector3(0.2f, 5.2f, 0.1f) + Quaternion.Euler(0, 0, n * 30) * Vector3.up * 1.36f,
                    new Vector3(0, 0, n * 30)).Crystal(0.096f, n % 3 == 0 ? 0.55f : 0.23f, 0.17f, 4, band);
            Add(kit, "Ruins", _config.toon);
        }

        /// <summary>얼음 기둥과 눈 덮인 나무.</summary>
        private void Frost(ChapterDefinition chapter, Arena arena, Color stone, Color dark, Color glow, float R)
        {
            var kit = new MeshKit(chapter.seed + 9);
            Color ice = new Color(0.5f, 0.76f, 0.92f, 0.1f);
            Color snow = new Color(0.8f, 0.88f, 0.96f, 0);
            for (int i = 0; i < 15; i++)
            {
                float a = (8 + i * 11.8f + kit.Random(-3, 3)) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + kit.Random(0.5f, 1.8f)) + Vector3.down * 0.6f;
                kit.At(p, new Vector3(kit.Random(-8, 8), i * 40, kit.Random(-10, 10))).Prism(kit.Random(0.35f, 0.75f), kit.Random(1.6f, 4.8f), ModelFactory.Rgb("#225381"), ice);
            }
            for (int i = 0; i < 18; i++)
            {
                float a = i / 18f * Mathf.PI * 2;
                kit.At(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + 0.35f) + Vector3.down * 0.3f, new Vector3(0, i * 40, 0)).Rock(new Vector3(kit.Random(0.9f, 1.7f), 0.42f, kit.Random(0.7f, 1.2f)), snow, 0.1f, 8);
            }
            float[] angles = { 20, 90, 160, 225, 315 };
            for (int i = 0; i < angles.Length; i++)
            {
                float a = angles[i] * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R * 0.6f;
                bool tall = angles[i] < 180;
                kit.At(p, new Vector3(4, i * 30, 6)).Prism(0.5f, tall ? 2.5f : 0.75f, ModelFactory.Rgb("#225381"), ice);
                kit.At(p + new Vector3(-0.4f, 0, 0.2f), new Vector3(0, 0, 26)).Prism(0.26f, tall ? 1.3f : 0.45f, ModelFactory.Rgb("#225381"), ice);
                arena.AddObstacle(p, 0.66f);
            }
            foreach (float x in new[] { -0.75f, -0.45f, 0.5f, 0.82f })
            {
                Vector3 p = new Vector3(x * R, -0.3f, R * Mathf.Sqrt(1.12f - x * x));
                kit.At(p).Lathe(new[] { new Vector2(0.2f, 0), new Vector2(0.14f, 1.2f) }, 6, dark);
                for (int k = 0; k < 4; k++) kit.At(p + Vector3.up * (0.9f + k * 0.75f), new Vector3(0, k * 30, 0)).Lathe(new[] { new Vector2(1.25f - k * 0.26f, 0), new Vector2(0.1f, 1.05f) }, 7, Color.Lerp(chapter.palette.foliage, dark, 0.3f), 0.06f, snow);
            }
            Add(kit, "Ruins", _config.toon);
        }

        /// <summary>빛나는 큰 버섯과 등불이 걸린 숲.</summary>
        private void Grove(ChapterDefinition chapter, Arena arena, System.Random random, Color stone, Color dark, Color glow, float R)
        {
            var kit = new MeshKit(chapter.seed + 9);
            Color cap = Color.Lerp(chapter.palette.foliage, new Color(0.75f, 0.35f, 0.5f), 0.55f);
            cap.a = 0.02f;
            Color stem = Color.Lerp(stone, Color.white, 0.25f);
            stem.a = 0;
            void Mushroom(Vector3 p, float height, float width, float lean)
            {
                Vector3 top = p + new Vector3(lean, height, 0);
                kit.At(p, new Vector3(0, 0, -lean * 14)).Lathe(new[] { new Vector2(width * 0.26f, -0.3f), new Vector2(width * 0.17f, height * 0.5f), new Vector2(width * 0.2f, height) }, 7, stem, 0.04f);
                kit.At(top).Lathe(new[] { new Vector2(width, -0.05f), new Vector2(width * 0.92f, width * 0.2f), new Vector2(width * 0.6f, width * 0.46f), new Vector2(width * 0.1f, width * 0.6f) }, 11, cap, 0.05f);
                kit.At(top + Vector3.down * 0.05f).Lathe(new[] { new Vector2(width * 0.9f, -0.03f), new Vector2(width * 0.9f, 0.02f) }, 11, glow);
                for (int i = 0; i < 5; i++)
                    kit.At(top + Quaternion.Euler(0, i * 72 + height * 40, 0) * new Vector3(0, width * 0.36f, width * 0.68f)).Rock(Vector3.one * (width * 0.09f), glow, 0, 6);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Lerp(18, 162, i / 7f) * Mathf.Deg2Rad;
                Mushroom(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + 1 + i % 2 * 1.2f) + Vector3.down * 0.4f, 2.2f + i * 7 % 5 * 0.75f, 1.2f + i * 3 % 4 * 0.38f, (i % 3 - 1) * 0.4f);
            }
            float[] angles = { 55, 128, 205, 290 };
            foreach (float degrees in angles)
            {
                float a = degrees * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R * 0.58f;
                Mushroom(p, degrees < 180 ? 1.5f : 0.55f, degrees < 180 ? 0.95f : 0.62f, 0.1f);
                arena.AddObstacle(p, 0.55f);
            }
            Add(kit, "Mushrooms", _config.toon);
            for (int i = 0; i < 10; i++)
            {
                float a = (i * 36 + 14) * Mathf.Deg2Rad;
                var lantern = new MeshKit(chapter.seed + 60 + i);
                lantern.Lathe(new[] { new Vector2(0.1f, -0.3f), new Vector2(0.24f, -0.1f), new Vector2(0.24f, 0.2f), new Vector2(0.08f, 0.36f) }, 6, new Color(1, 0.78f, 0.4f, 0.9f));
                lantern.At(Vector3.up * 0.4f).Box(new Vector3(0.34f, 0.07f, 0.34f), dark, 0.6f);
                GameObject go = Add(lantern, "Lantern", _config.toon, false);
                go.transform.position = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + 1.4f + i % 3) + Vector3.up * (Mathf.Sin(a) > 0 ? lantern.Random(1.5f, 4.5f) : lantern.Random(-0.6f, 0.2f));
                _floaters.Add(go.transform);
            }
            Add(Tree(chapter, new Vector3(-R * 0.75f, -0.1f, R * 0.8f), dark), "Tree", _config.grass);
            Grass(chapter, arena, random, R, 74, 26);
        }

        private void FarIslands(ChapterDefinition chapter, Color stone)
        {
            Color far = Color.Lerp(stone, chapter.palette.horizon, 0.55f);
            far.a = 0;
            Color dark = Color.Lerp(far, chapter.palette.cloudDeep, 0.5f);
            dark.a = 0;
            Color leaf = Color.Lerp(chapter.palette.foliage, chapter.palette.horizon, 0.45f);
            leaf.a = 0;
            for (int i = 0; i < 11; i++)
            {
                var kit = new MeshKit(chapter.seed + 200 + i);
                float s = kit.Random(2, 5.5f);
                kit.Lathe(new[] { new Vector2(0.15f, -1.7f), new Vector2(0.5f, -0.9f), new Vector2(0.95f, -0.25f), new Vector2(1, 0) }, 9, dark, 0.16f, far);
                kit.At(Vector3.up * 0.06f).Lathe(new[] { new Vector2(0.97f, -0.1f), new Vector2(0.85f, 0.05f) }, 9, leaf, 0.08f);
                for (int k = 0; k < 3; k++) kit.At(new Vector3(kit.Random(-0.5f, 0.5f), 0, kit.Random(-0.5f, 0.5f))).Box(new Vector3(0.12f, kit.Random(0.5f, 1.5f), 0.12f), far, 0.9f);
                GameObject go = Add(kit, "FarIsland", _config.toon, false);
                float a = (i / 11f * 360 + kit.Random(-12, 12)) * Mathf.Deg2Rad;
                float d = chapter.arenaRadius + kit.Random(13, 34);
                go.transform.position = new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) > 0 ? kit.Random(-9, 2) : kit.Random(-12, -8), Mathf.Sin(a) * d);
                go.transform.localScale = Vector3.one * s;
                _floaters.Add(go.transform);
            }
        }
    }
}
