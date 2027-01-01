using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Dawn
{
    /// <summary>
    /// 재질, 수치 에셋, 씬을 처음 한 번 만든다. 이미 있는 에셋은 덮어쓰지 않으므로 Inspector에서 고친 값이 유지된다.
    /// </summary>
    public static class ContentBuilder
    {
        private const string Root = "Assets/_Game";
        public const string ScenePath = Root + "/Scenes/Dawn.unity";
        private const string ConfigPath = Root + "/Data/GameConfig.asset";

        private static bool _reset;

        /// <summary>에셋 파일과 연결은 그대로 두고 수치만 아래 코드의 값으로 되돌린다. Inspector에서 고친 값은 사라진다.</summary>
        [MenuItem("Dawn/수치를 처음 값으로 되돌리기")]
        public static void ResetValues()
        {
            _reset = true;
            try { Build(); }
            finally { _reset = false; }
        }

        [MenuItem("Dawn/없는 에셋 만들기")]
        public static void Build()
        {
            GameConfig config = Asset<GameConfig>("Data/GameConfig", null);
            config.toon = Mat("Toon", "Dawn/Toon", null);
            config.grass = Mat("Grass", "Dawn/Toon", m => { m.SetFloat("_Wind", 1); m.SetFloat("_EmissionBoost", 3); m.SetColor("_RimColor", new Color(0.12f, 0.2f, 0.24f)); });
            config.glowSolid = Mat("Afterimage", "Dawn/Glow", m => m.SetFloat("_Shape", 5));
            config.glowDisc = Mat("GlowDisc", "Dawn/Glow", m => { m.SetFloat("_Shape", 1); m.SetColor("_Color", new Color(1.7f, 1.7f, 1.7f)); });
            config.glowRing = Mat("GlowRing", "Dawn/Glow", m => { m.SetFloat("_Shape", 2); m.SetFloat("_RingWidth", 0.09f); m.SetColor("_Color", new Color(2.6f, 2.6f, 2.6f)); });
            config.glowSpark = Mat("GlowSpark", "Dawn/Glow", m => { m.SetFloat("_Shape", 3); m.SetColor("_Color", new Color(5, 5, 5)); });
            config.glowBeam = Mat("GlowBeam", "Dawn/Glow", m => m.SetFloat("_Shape", 4));
            config.slash = Mat("Slash", "Dawn/Slash", null);
            config.telegraph = Mat("Telegraph", "Dawn/Telegraph", null);
            config.sky = Mat("Sky", "Dawn/Sky", null);
            config.cloudSea = Mat("CloudSea", "Dawn/CloudSea", null);
            config.volume = Volume();

            config.player = Asset<PlayerStats>("Data/PlayerStats", p => p.combo = new[]
            {
                new AttackStep { damage = 20, range = 3, arc = 140, windup = 0.06f, swing = 0.12f, recover = 0.1f, lunge = 9, knockback = 7, hitStop = 0.05f, shake = 0.24f },
                new AttackStep { damage = 22, range = 3, arc = 140, windup = 0.05f, swing = 0.12f, recover = 0.1f, lunge = 9, knockback = 7, hitStop = 0.055f, shake = 0.26f },
                new AttackStep { damage = 42, range = 3.7f, arc = 300, windup = 0.13f, swing = 0.18f, recover = 0.24f, lunge = 13, knockback = 17, hitStop = 0.11f, shake = 0.55f, heavy = true }
            });
            config.magic = Asset<MagicStats>("Data/MagicStats", null);
            config.bosses = Bosses();
            config.feel = Asset<FeelSettings>("Data/FeelSettings", null);
            config.chat = Asset<ChatSettings>("Data/ChatSettings", c => c.secrets = new[]
            {
                new ChatSecret { word = "523", image = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/DawnArt/Chat523.png") },
                new ChatSecret { word = "hammol", image = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/DawnArt/ChatHammol.jpg"), background = new Color32(172, 136, 105, 255) },
                new ChatSecret { word = "bong", image = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/DawnArt/ChatBong.jpg"), background = new Color32(24, 20, 20, 255) },
                new ChatSecret { word = "kingbong", image = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/DawnArt/ChatKingbong.jpg"), background = new Color32(24, 6, 16, 255) },
                new ChatSecret { word = "panza", image = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/DawnArt/ChatPanza.jpg"), background = new Color32(22, 30, 18, 255) },
                new ChatSecret { word = "pigddak", image = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/DawnArt/ChatPigddak.jpg"), background = new Color32(27, 28, 38, 255) },
                new ChatSecret { word = "leesex", image = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/DawnArt/ChatLeesex.jpg"), background = new Color32(30, 14, 46, 255) },
                new ChatSecret { word = "bongbongbong", image = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/DawnArt/ChatBongbongbong.jpg"), background = new Color32(34, 26, 8, 255) },
                new ChatSecret { word = "jiseung", image = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/DawnArt/ChatJiseung.jpg") }
            });
            config.enemies = Enemies();
            config.upgrades = Upgrades();
            config.chapters = Chapters();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            BuildScene();
            Debug.Log("[Dawn] 에셋 준비 완료");
        }

        private static T Asset<T>(string path, Action<T> setup) where T : ScriptableObject
        {
            string full = $"{Root}/{path}.asset";
            T asset = AssetDatabase.LoadAssetAtPath<T>(full);
            if (asset != null && !_reset) return asset;
            T fresh = ScriptableObject.CreateInstance<T>();
            setup?.Invoke(fresh);
            if (path == "Data/GameConfig") ((GameConfig)(object)fresh).endingPalette = Ending();
            if (asset != null)
            {
                fresh.name = asset.name;
                EditorUtility.CopySerialized(fresh, asset);
                EditorUtility.SetDirty(asset);
                UnityEngine.Object.DestroyImmediate(fresh);
                return asset;
            }
            Folder(Path.GetDirectoryName(full).Replace('\\', '/'));
            AssetDatabase.CreateAsset(fresh, full);
            return fresh;
        }

        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static Material Mat(string name, string shader, Action<Material> setup)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Folder(Root + "/Materials");
            Shader found = Shader.Find(shader);
            if (found == null) throw new InvalidOperationException($"셰이더가 없습니다: {shader}");
            material = new Material(found);
            setup?.Invoke(material);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static VolumeProfile Volume()
        {
            const string path = Root + "/Settings/DawnVolume.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;
            Folder(Root + "/Settings");
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            Bloom bloom = Add<Bloom>(profile);
            bloom.intensity.Override(0.85f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.66f);
            bloom.highQualityFiltering.Override(false);
            Add<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            Vignette vignette = Add<Vignette>(profile);
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(Color.black);
            Add<ChromaticAberration>(profile).intensity.Override(0);
            Add<LensDistortion>(profile).intensity.Override(0);
            ColorAdjustments color = Add<ColorAdjustments>(profile);
            color.postExposure.Override(0);
            color.contrast.Override(12);
            color.saturation.Override(8);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>(true);
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static EnemyDefinition Enemy(string file, EnemyKind kind, string name, Action<EnemyDefinition> setup) =>
            Asset<EnemyDefinition>("Data/Enemies/" + file, e =>
            {
                e.kind = kind;
                e.displayName = name;
                setup(e);
            });

        private static EnemyDefinition[] Enemies() => new[]
        {
            Enemy("Shade", EnemyKind.Shade, "그림자", e =>
            {
                e.health = 58; e.moveSpeed = 4.8f; e.radius = 0.55f; e.modelScale = 1.18f; e.stagger = 0.28f; e.score = 100; e.light = 3;
                e.attackRange = 2.5f; e.windup = 0.52f; e.strike = 0.2f; e.recover = 0.5f; e.cooldown = 0.8f; e.attackRadius = 1.35f; e.dashSpeed = 13;
                e.repeats = new[] { 1, 2, 3 }; e.repeatWindup = 0.48f; e.rim = new Color(1.5f, 0.5f, 1.25f);
            }),
            Enemy("Lancer", EnemyKind.Lancer, "창귀", e =>
            {
                e.maxTogether = 4; e.health = 84; e.moveSpeed = 3.8f; e.radius = 0.55f; e.modelScale = 1.12f; e.stagger = 0.24f; e.knockbackResist = 0.2f; e.score = 180; e.light = 5;
                e.attackRange = 8; e.windup = 0.72f; e.strike = 0.34f; e.recover = 0.8f; e.cooldown = 1.3f; e.attackRadius = 0.85f; e.dashSpeed = 27;
                e.repeats = new[] { 1, 2, 3 }; e.repeatWindup = 0.52f; e.rim = new Color(0.4f, 1.1f, 1.5f);
            }),
            Enemy("Watcher", EnemyKind.Watcher, "응시자", e =>
            {
                e.maxTogether = 3; e.health = 62; e.moveSpeed = 3.2f; e.radius = 0.6f; e.modelScale = 1.15f; e.stagger = 0.35f; e.score = 160; e.light = 4;
                e.attackRange = 10; e.windup = 0.7f; e.strike = 0.2f; e.recover = 0.6f; e.cooldown = 1.6f; e.attackRadius = 0.3f; e.projectileSpeed = 9;
                e.repeats = new[] { 1, 1, 2 }; e.amounts = new[] { 3, 5, 5 }; e.repeatWindup = 0.5f; e.rim = new Color(1.4f, 0.55f, 1.2f);
            }),
            Enemy("Brute", EnemyKind.Brute, "바위거한", e =>
            {
                e.maxTogether = 3; e.health = 270; e.moveSpeed = 2.7f; e.radius = 0.95f; e.modelScale = 1.05f; e.stagger = 0; e.knockbackResist = 0.82f; e.score = 450; e.light = 10;
                e.attackRange = 4.1f; e.windup = 0.95f; e.strike = 0.2f; e.recover = 1; e.cooldown = 1.1f; e.attackRadius = 3;
                e.amounts = new[] { 0, 3, 5 }; e.repeatWindup = 0.6f; e.rim = new Color(1.35f, 0.62f, 0.3f);
            }),
            Enemy("Bomber", EnemyKind.Bomber, "불씨벌레", e =>
            {
                e.health = 34; e.moveSpeed = 6; e.radius = 0.42f; e.modelScale = 1.1f; e.stagger = 0.2f; e.score = 90; e.light = 2; e.spawnTime = 0.5f;
                e.attackRange = 1.9f; e.windup = 0.85f; e.strike = 0.1f; e.recover = 0.1f; e.cooldown = 0.3f; e.attackRadius = 2.4f; e.blastDamage = 60; e.rim = new Color(1.7f, 0.8f, 0.3f);
            }),
            Enemy("Raven", EnemyKind.Raven, "밤까마귀", e =>
            {
                e.maxTogether = 4; e.health = 40; e.moveSpeed = 6.4f; e.radius = 0.45f; e.modelScale = 1.15f; e.stagger = 0.3f; e.score = 140; e.light = 3; e.spawnTime = 0.5f;
                e.attackRange = 9; e.windup = 0.58f; e.strike = 0.42f; e.recover = 0.55f; e.cooldown = 1.5f; e.attackRadius = 0.6f; e.dashSpeed = 26;
                e.repeats = new[] { 1, 2, 3 }; e.repeatWindup = 0.46f; e.rim = new Color(0.5f, 0.85f, 1.8f);
            }),
            Enemy("Splitter", EnemyKind.Splitter, "덩어리", e =>
            {
                e.health = 120; e.moveSpeed = 2.8f; e.radius = 0.8f; e.modelScale = 1.2f; e.stagger = 0.16f; e.knockbackResist = 0.35f; e.score = 200; e.light = 4;
                e.attackRange = 6; e.windup = 0.55f; e.strike = 0.42f; e.recover = 0.7f; e.cooldown = 1.2f; e.attackRadius = 2;
                e.repeats = new[] { 1, 1, 2 }; e.amounts = new[] { 2, 3, 3 }; e.repeatWindup = 0.4f; e.rim = new Color(0.7f, 1.6f, 0.6f);
            }),
            Enemy("Splitling", EnemyKind.Splitling, "작은 덩어리", e =>
            {
                e.health = 26; e.moveSpeed = 4.6f; e.radius = 0.42f; e.modelScale = 0.62f; e.stagger = 0.25f; e.score = 50; e.light = 1; e.spawnTime = 0.3f;
                e.attackRange = 4; e.windup = 0.45f; e.strike = 0.32f; e.recover = 0.5f; e.cooldown = 1; e.attackRadius = 1.15f; e.rim = new Color(0.7f, 1.6f, 0.6f);
            }),
            Enemy("Guard", EnemyKind.Guard, "방패병", e =>
            {
                e.health = 130; e.moveSpeed = 3; e.radius = 0.65f; e.modelScale = 1.12f; e.stagger = 0.22f; e.knockbackResist = 0.5f; e.score = 260; e.light = 6;
                e.attackRange = 3.6f; e.windup = 0.6f; e.strike = 0.2f; e.recover = 0.85f; e.cooldown = 1; e.attackRadius = 0.9f; e.dashSpeed = 17;
                e.repeats = new[] { 1, 2, 2 }; e.repeatWindup = 0.5f; e.rim = new Color(1.5f, 1.05f, 0.45f);
            }),
            Enemy("Hexer", EnemyKind.Hexer, "저주술사", e =>
            {
                e.maxTogether = 2; e.health = 78; e.moveSpeed = 3; e.radius = 0.5f; e.modelScale = 1.12f; e.stagger = 0.4f; e.score = 240; e.light = 5;
                e.attackRange = 11; e.windup = 0.95f; e.strike = 0.15f; e.recover = 0.8f; e.cooldown = 1.9f; e.attackRadius = 1.7f;
                e.repeats = new[] { 1, 1, 2 }; e.amounts = new[] { 3, 5, 6 }; e.repeatWindup = 0.9f; e.rim = new Color(1.3f, 0.6f, 1.8f);
            }),
            Enemy("Obelisk", EnemyKind.Obelisk, "밤의 비석", e =>
            {
                e.maxTogether = 2; e.health = 150; e.moveSpeed = 0; e.radius = 0.75f; e.modelScale = 1.05f; e.stagger = 0; e.knockbackResist = 1; e.score = 300; e.light = 7; e.spawnTime = 1;
                e.attackRange = 16; e.windup = 1; e.strike = 0.12f; e.recover = 0.6f; e.cooldown = 1.7f; e.attackRadius = 0.6f;
                e.repeats = new[] { 1, 1, 2 }; e.amounts = new[] { 3, 4, 5 }; e.repeatWindup = 0.75f; e.rim = new Color(1.6f, 0.6f, 1.1f);
            }),
            Enemy("Gardener", EnemyKind.Gardener, "가시 정원사", e =>
            {
                e.health = 3500; e.moveSpeed = 2.8f; e.radius = 1.1f; e.modelScale = 1.1f; e.stagger = 0; e.knockbackResist = 1; e.score = 2000; e.light = 18; e.spawnTime = 1.2f;
                e.attackRange = 5; e.rim = new Color(0.35f, 1.05f, 0.75f);
            }),
            Enemy("FrostWitch", EnemyKind.FrostWitch, "호수의 마녀", e =>
            {
                e.health = 9500; e.moveSpeed = 3; e.radius = 1; e.modelScale = 1.1f; e.stagger = 0; e.knockbackResist = 1; e.score = 3000; e.light = 22; e.spawnTime = 1.2f;
                e.attackRange = 5; e.rim = new Color(0.3f, 0.7f, 1.15f);
            }),
            Enemy("Lantern", EnemyKind.Lantern, "길 잃은 등불", e =>
            {
                e.health = 18500; e.moveSpeed = 3.1f; e.radius = 1.05f; e.modelScale = 1.1f; e.stagger = 0; e.knockbackResist = 1; e.score = 4200; e.light = 28; e.spawnTime = 1.2f;
                e.attackRange = 5; e.rim = new Color(0.9f, 1.6f, 0.6f);
            }),
            Enemy("Colossus", EnemyKind.Colossus, "유리거인", e =>
            {
                e.health = 5500; e.moveSpeed = 2.8f; e.radius = 1.25f; e.modelScale = 1.15f; e.stagger = 0; e.knockbackResist = 1; e.score = 2500; e.light = 20; e.spawnTime = 1.2f;
                e.attackRange = 5; e.rim = new Color(1.6f, 1.05f, 0.45f);
            }),
            Enemy("Bellkeeper", EnemyKind.Bellkeeper, "종지기", e =>
            {
                e.health = 11500; e.moveSpeed = 3; e.radius = 1.1f; e.modelScale = 1.1f; e.stagger = 0; e.knockbackResist = 1; e.score = 3500; e.light = 25; e.spawnTime = 1.2f;
                e.attackRange = 5; e.rim = new Color(1.15f, 0.7f, 1.7f);
            }),
            Enemy("Eclipse", EnemyKind.Boss, "월식", e =>
            {
                e.health = 24000; e.moveSpeed = 3.1f; e.radius = 1.15f; e.modelScale = 1.12f; e.stagger = 0; e.knockbackResist = 1; e.score = 5000; e.light = 30; e.spawnTime = 1.2f;
                e.attackRange = 5; e.rim = new Color(1.6f, 0.5f, 0.35f);
            })
        };

        private static BossStats[] Bosses() => new[]
        {
            Asset<BossStats>("Data/Bosses/Gardener", b =>
            {
                b.kind = EnemyKind.Gardener; b.subtitle = "잠든 정원에 가시를 심은 자"; b.phaseTwoText = "정원이 깨어난다";
                b.phaseOne = new[] { BossPattern.Chase, BossPattern.Boomerang, BossPattern.Leap, BossPattern.Summon, BossPattern.Checker };
                b.phaseTwo = new[] { BossPattern.Checker, BossPattern.Chase, BossPattern.Charges, BossPattern.Boomerang, BossPattern.Curtain, BossPattern.Leap, BossPattern.Summon };
                b.phaseTwoSpeed = 1.15f; b.deathTime = 2.6f; b.restAfterPattern = 0.6f; b.pressureInterval = 4;
                b.slamRadius = 3.8f; b.slamWindup = 0.9f; b.eruptions = 2; b.chargeCount = 2; b.chargeSpeed = 24; b.chargeLength = 12; b.chargeWindup = 0.72f;
                b.chaseHeads = 1; b.chaseSteps = 15; b.boomerangLanes = 5; b.boomerangWaves = 2; b.checkerBeats = 3; b.curtainWaves = 2;
                b.summonKind = EnemyKind.Shade; b.summonCount = 5;
            }),
            Asset<BossStats>("Data/Bosses/Colossus", b =>
            {
                b.kind = EnemyKind.Colossus; b.subtitle = "모래에 묻힌 첫 번째 파수꾼"; b.phaseTwoText = "유리가 달아오른다";
                b.phaseOne = new[] { BossPattern.Leap, BossPattern.Cracks, BossPattern.Charges, BossPattern.Curtain, BossPattern.Chase, BossPattern.Summon };
                b.phaseTwo = new[] { BossPattern.Cracks, BossPattern.Leap, BossPattern.Checker, BossPattern.Charges, BossPattern.Rain, BossPattern.Curtain, BossPattern.Summon, BossPattern.Chase };
                b.phaseTwoSpeed = 1.25f; b.deathTime = 2.6f; b.restAfterPattern = 0.45f; b.pressureInterval = 3.6f;
                b.leaps = 2; b.slamRadius = 4; b.slamWindup = 0.95f; b.eruptions = 3; b.chargeCount = 3; b.chargeWindup = 0.75f; b.chargeSpeed = 26; b.chargeLength = 13;
                b.crackLanes = 4; b.crackSteps = 6; b.rainCount = 14; b.chaseHeads = 1; b.chaseSteps = 16; b.curtainWaves = 2; b.checkerBeats = 3;
                b.summonKind = EnemyKind.Bomber; b.summonCount = 5;
            }),
            Asset<BossStats>("Data/Bosses/FrostWitch", b =>
            {
                b.kind = EnemyKind.FrostWitch; b.subtitle = "호수를 얼린 마녀"; b.phaseTwoText = "눈보라가 몰아친다";
                b.phaseOne = new[] { BossPattern.Spiral, BossPattern.Boomerang, BossPattern.Curtain, BossPattern.Blink, BossPattern.Summon };
                b.phaseTwo = new[] { BossPattern.SafeLight, BossPattern.Spiral, BossPattern.Pinwheel, BossPattern.Boomerang, BossPattern.Rain, BossPattern.Curtain, BossPattern.Blink, BossPattern.Summon };
                b.phaseTwoSpeed = 1.25f; b.deathTime = 2.6f; b.restAfterPattern = 0.45f; b.pressureInterval = 3.5f;
                b.spiralArms = 3; b.spiralShots = 22; b.spiralInterval = 0.2f; b.boomerangLanes = 7; b.curtainWaves = 3; b.blinks = 2; b.blinkRays = 6; b.rainCount = 16; b.safeWaves = 3; b.pinArms = 3;
                b.summonKind = EnemyKind.Watcher; b.summonCount = 4;
            }),
            Asset<BossStats>("Data/Bosses/Bellkeeper", b =>
            {
                b.kind = EnemyKind.Bellkeeper; b.subtitle = "아침 종을 멈춘 자"; b.phaseTwoText = "종이 거꾸로 울린다";
                b.phaseOne = new[] { BossPattern.Rings, BossPattern.Volleys, BossPattern.Checker, BossPattern.Beams, BossPattern.Pinwheel, BossPattern.Summon };
                b.phaseTwo = new[] { BossPattern.Checker, BossPattern.Beams, BossPattern.Rings, BossPattern.Pinwheel, BossPattern.Rain, BossPattern.Volleys, BossPattern.Spiral, BossPattern.Summon };
                b.phaseTwoSpeed = 1.3f; b.deathTime = 2.6f; b.restAfterPattern = 0.4f; b.pressureInterval = 3.3f;
                b.volleys = 4; b.orbsPerVolley = 15; b.volleyWindup = 0.8f; b.volleyInterval = 0.1f; b.beamLines = 3; b.beamWaves = 5; b.beamInterval = 0.6f; b.rainCount = 18; b.checkerBeats = 4; b.pinArms = 3;
                b.summonKind = EnemyKind.Raven; b.summonCount = 5;
            }),
            Asset<BossStats>("Data/Bosses/Lantern", b =>
            {
                b.kind = EnemyKind.Lantern; b.subtitle = "숲에서 돌아오지 못한 길잡이"; b.phaseTwoText = "모든 등불이 꺼진다";
                b.phaseOne = new[] { BossPattern.Blink, BossPattern.SafeLight, BossPattern.Chase, BossPattern.Spiral, BossPattern.Cracks, BossPattern.Summon };
                b.phaseTwo = new[] { BossPattern.SafeLight, BossPattern.Blink, BossPattern.Pinwheel, BossPattern.Chase, BossPattern.Boomerang, BossPattern.Rings, BossPattern.Spiral, BossPattern.Curtain, BossPattern.Summon };
                b.phaseTwoSpeed = 1.3f; b.deathTime = 2.6f; b.restAfterPattern = 0.4f; b.pressureInterval = 3.2f;
                b.blinks = 4; b.blinkRays = 6; b.safeWaves = 4; b.chaseHeads = 2; b.spiralArms = 3; b.spiralShots = 22; b.spiralInterval = 0.19f; b.crackLanes = 5; b.pinArms = 4; b.pinStep = 6; b.boomerangLanes = 9; b.curtainWaves = 3;
                b.summonKind = EnemyKind.Hexer; b.summonCount = 4;
            }),
            Asset<BossStats>("Data/Bosses/Eclipse", b =>
            {
                b.kind = EnemyKind.Boss; b.subtitle = "아침을 삼킨 자"; b.phaseTwoText = "월식이 깊어진다";
                b.phaseOne = new[] { BossPattern.Leap, BossPattern.Spiral, BossPattern.Charges, BossPattern.Curtain, BossPattern.Blink, BossPattern.Volleys, BossPattern.Chase, BossPattern.Beams, BossPattern.Rain };
                b.phaseTwo = new[] { BossPattern.SafeLight, BossPattern.Charges, BossPattern.Pinwheel, BossPattern.Leap, BossPattern.Checker, BossPattern.Volleys, BossPattern.Blink, BossPattern.Curtain, BossPattern.Cracks, BossPattern.Summon, BossPattern.Spiral, BossPattern.Rings, BossPattern.Boomerang, BossPattern.Beams, BossPattern.Chase, BossPattern.Rain };
                b.phaseTwoSpeed = 1.3f; b.restAfterPattern = 0.35f; b.pressureInterval = 2.9f;
                b.leaps = 2; b.chargeCount = 4; b.volleys = 5; b.volleyInterval = 0.12f; b.orbsPerVolley = 18; b.beamLines = 3; b.beamWaves = 5; b.beamInterval = 0.6f; b.rainCount = 22; b.crackLanes = 6;
                b.spiralArms = 4; b.spiralStep = 11; b.spiralInterval = 0.19f; b.curtainWaves = 4; b.blinks = 4; b.blinkRays = 8; b.chaseHeads = 2; b.pinArms = 4; b.pinStep = 6; b.boomerangLanes = 9; b.safeWaves = 4;
                b.summonKind = EnemyKind.Guard; b.summonCount = 4;
            })
        };

        private static UpgradeLevel Lv(int count, float damage, float radius, float seconds = 0, float cooldown = 0, float percent = 0) =>
            new UpgradeLevel { count = count, damage = damage, radius = radius, seconds = seconds, cooldown = cooldown, percent = percent };

        private static UpgradeDefinition[] Upgrades() => new[]
        {
            Upgrade(UpgradeKind.Meteor, UpgradeSlot.Spell, "유성", "커서 자리에 불타는 별을\n떨어뜨린다", "#FF9A4D", u => u.countName = "떨어지는 별",
                Lv(1, 60, 2.6f, 0, 6), Lv(3, 60, 2.7f, 0, 6), Lv(6, 60, 2.8f, 0, 6), Lv(9, 62, 3, 0, 5.5f)),
            Upgrade(UpgradeKind.Frost, UpgradeSlot.Spell, "서리꽃", "주위의 적을 얼리고\n날아오는 탄을 지운다", "#7FD4FF", u => u.secondsName = "얼리는 시간",
                Lv(0, 20, 4.5f, 1.6f, 9), Lv(0, 28, 5.7f, 2, 9), Lv(0, 40, 7, 2.5f, 9), Lv(0, 60, 8.5f, 3, 8.5f)),
            Upgrade(UpgradeKind.Storm, UpgradeSlot.Spell, "번개 사슬", "번개가 적에서 적으로\n튀어 다닌다", "#A9B8FF", u => { u.countName = "맞는 적"; u.countUnit = "명"; u.radiusName = "튀는 거리"; },
                Lv(4, 45, 5, 0, 7), Lv(7, 50, 6, 0, 7), Lv(12, 55, 7, 0, 7), Lv(18, 62, 8, 0, 6.5f)),
            Upgrade(UpgradeKind.Vortex, UpgradeSlot.Spell, "밤의 소용돌이", "적을 한곳으로 끌어모은 뒤\n터진다", "#B98CFF", u => { u.secondsName = "끄는 시간"; u.damageName = "폭발 피해"; },
                Lv(0, 50, 4, 1.6f, 10), Lv(0, 70, 5, 1.9f, 10), Lv(0, 95, 6, 2.2f, 10), Lv(0, 130, 7, 2.5f, 9)),
            Upgrade(UpgradeKind.Crescent, UpgradeSlot.Attack, "초승달", "세 번째 베기가\n날아가는 칼날이 된다", "#FFD36B", u => { u.countName = "칼날"; u.radiusName = "크기"; u.locked = true; },
                Lv(1, 28, 1.1f), Lv(3, 30, 1.3f), Lv(5, 34, 1.6f), Lv(7, 38, 1.9f)),
            Upgrade(UpgradeKind.Thunder, UpgradeSlot.Attack, "벼락", "여러 번 맞히면\n하늘에서 벼락이 떨어진다", "#C9D4FF", u => { u.countName = "필요한 타격"; u.countUnit = "번"; },
                Lv(8, 45, 1.8f), Lv(5, 55, 2.2f), Lv(3, 60, 2.6f), Lv(2, 60, 3)),
            Upgrade(UpgradeKind.Ember, UpgradeSlot.Attack, "옮는 불씨", "베인 적이 불탄다.\n2단계부터 쓰러지며 터진다", "#FF7A45", u => { u.damageName = "초당 피해"; u.secondsName = "타는 시간"; u.radiusName = "처치 폭발"; },
                Lv(0, 14, 0, 3), Lv(0, 18, 2.6f, 3.5f), Lv(0, 24, 3.6f, 4), Lv(0, 32, 4.4f, 5)),
            Upgrade(UpgradeKind.Afterimage, UpgradeSlot.Dash, "터지는 잔상", "회피한 자리에 남은\n잔상이 폭발한다", "#8CC8FF", u => u.countName = "잔상",
                Lv(1, 32, 2.3f), Lv(2, 34, 2.6f), Lv(3, 38, 2.9f), Lv(4, 42, 3.2f)),
            Upgrade(UpgradeKind.Gale, UpgradeSlot.Dash, "칼바람", "회피로 스친 적을 베고\n회피 횟수가 늘어난다", "#7FEFC4", u => { u.countName = "추가 회피"; u.countUnit = "번"; },
                Lv(1, 30, 1.3f), Lv(2, 40, 1.6f), Lv(3, 55, 2), Lv(4, 72, 2.4f)),
            Upgrade(UpgradeKind.Orbit, UpgradeSlot.Aura, "맴도는 불꽃", "불꽃이 주위를 돌며\n닿는 적을 태운다", "#FFB057", u => { u.countName = "불꽃"; u.radiusName = "도는 거리"; },
                Lv(2, 12, 1.9f), Lv(3, 15, 2.3f), Lv(5, 18, 2.7f), Lv(7, 22, 3.1f)),
            Upgrade(UpgradeKind.Swords, UpgradeSlot.Aura, "빛의 검", "떠 있는 검이 스스로\n적을 찾아 날아간다", "#FFE9A8", u => { u.countName = "검"; u.cooldownName = "쏘는 간격"; },
                Lv(1, 26, 0, 0, 2.2f), Lv(2, 28, 0, 0, 1.9f), Lv(4, 30, 0, 0, 1.6f), Lv(6, 32, 0, 0, 1.4f)),
            Upgrade(UpgradeKind.Shield, UpgradeSlot.Aura, "여명의 방패", "공격 한 번을 대신 막고\n주위를 날려 버린다", "#FFF0C0", u => { u.damageName = "반격 피해"; u.cooldownName = "다시 생김"; },
                Lv(3, 40, 3, 0, 40), Lv(4, 70, 4, 0, 28), Lv(6, 110, 5, 0, 18), Lv(8, 160, 6, 0, 12)),
            Fusion(UpgradeKind.Inferno, "불바다", "유성이 떨어진 자리가\n불타는 땅이 된다", "#FF5E2E", UpgradeKind.Meteor, UpgradeKind.Ember, u => { u.damageName = "초당 피해"; u.secondsName = "타는 시간"; },
                Lv(0, 30, 2.6f, 3), Lv(0, 45, 3.4f, 4)),
            Fusion(UpgradeKind.Shatter, "산산조각", "언 적을 베면 얼음이 터져\n주위까지 다친다", "#A6ECFF", UpgradeKind.Frost, UpgradeKind.Crescent, u => { },
                Lv(0, 60, 3), Lv(0, 100, 4.2f)),
            Fusion(UpgradeKind.StormBlade, "뇌검", "빛의 검이 맞은 자리에서\n번개가 퍼진다", "#D6C8FF", UpgradeKind.Storm, UpgradeKind.Swords, u => { u.countName = "퍼지는 적"; u.countUnit = "명"; u.radiusName = "튀는 거리"; },
                Lv(2, 22, 5), Lv(4, 28, 6)),

            Upgrade(UpgradeKind.Ray, UpgradeSlot.Spell, "새벽 광선", "굵은 빛을 뿜는다.\n커서를 따라 돈다", "#FFDF8A", u => { u.damageName = "초당 피해"; u.radiusName = "굵기"; u.secondsName = "쏘는 시간"; },
                Lv(0, 110, 0.6f, 1, 9), Lv(0, 130, 0.8f, 1.4f, 9), Lv(0, 155, 1.1f, 1.8f, 9), Lv(0, 190, 1.5f, 2.3f, 8)),
            Upgrade(UpgradeKind.Whirl, UpgradeSlot.Attack, "회오리 검", "세 번째 베기 뒤에\n검이 몇 바퀴 더 돈다", "#FFB866", u => { u.countName = "도는 횟수"; u.countUnit = "번"; },
                Lv(1, 14, 3), Lv(2, 15, 3.4f), Lv(4, 16, 3.9f), Lv(6, 18, 4.5f)),
            Upgrade(UpgradeKind.Mark, UpgradeSlot.Attack, "별의 낙인", "벨 때마다 별을 새기고\n세 번째 베기에 모두 터진다", "#FFA6D6", u => { u.countName = "새기는 별"; u.damageName = "별 하나 피해"; },
                Lv(1, 12, 1.4f), Lv(2, 12, 1.6f), Lv(2, 17, 1.9f), Lv(3, 18, 2.2f)),
            Upgrade(UpgradeKind.Reflect, UpgradeSlot.Attack, "되받아치기", "벤 탄이 빛이 되어\n적에게 날아간다", "#FFD873", u => { u.countName = "탄 하나당 빛"; u.radiusName = ""; },
                Lv(1, 34, 0), Lv(2, 38, 0), Lv(3, 44, 0), Lv(4, 54, 0)),
            Upgrade(UpgradeKind.Counter, UpgradeSlot.Dash, "달빛 반격", "아슬아슬하게 피하면\n빛이 사방으로 튀어 나간다", "#A3D9FF", u => { u.countName = "빛"; u.radiusName = "폭발 범위"; },
                Lv(4, 24, 2), Lv(7, 28, 2.5f), Lv(11, 32, 3), Lv(16, 36, 3.6f)),
            Upgrade(UpgradeKind.Flamestep, UpgradeSlot.Dash, "불꽃 발자국", "회피한 길이\n불타오른다", "#FF8A3D", u => { u.damageName = "초당 피해"; u.radiusName = "폭"; u.secondsName = "타는 시간"; },
                Lv(0, 24, 0.9f, 2), Lv(0, 34, 1.2f, 2.6f), Lv(0, 46, 1.5f, 3.3f), Lv(0, 62, 1.9f, 4)),
            Upgrade(UpgradeKind.Echo, UpgradeSlot.Burst, "두 번째 새벽", "새벽빛이 다시 터진다.\n대신 게이지가 더 필요하다", "#9CC2FF", u => { u.countName = "더 터지는 횟수"; u.countUnit = "번"; u.percentName = "더 필요한 빛"; },
                Lv(1, 70, 0, 0, 0, 60), Lv(2, 80, 0, 0, 0, 50), Lv(3, 95, 0, 0, 0, 40)),
            Upgrade(UpgradeKind.Noon, UpgradeSlot.Burst, "한낮", "새벽빛 뒤 검이 빨라지고\n칼날이 나가며 회피가 무한", "#FFE07A", u => { u.countName = "칼날"; u.damageName = "칼날 피해"; u.secondsName = "이어지는 시간"; u.percentName = "빨라지는 검"; },
                Lv(1, 20, 0, 4, 0, 30), Lv(1, 26, 0, 5, 0, 45), Lv(3, 26, 0, 6, 0, 60), Lv(3, 34, 0, 8, 0, 80)),
            Upgrade(UpgradeKind.Sun, UpgradeSlot.Burst, "땅에 뜬 해", "새벽빛 자리에 해가 남아\n적을 끌어당기고 태운다", "#FFAE42", u => { u.damageName = "초당 피해"; u.secondsName = "떠 있는 시간"; },
                Lv(0, 40, 3, 4), Lv(0, 52, 3.6f, 5), Lv(0, 68, 4.3f, 6.5f), Lv(0, 90, 5.2f, 8)),
            Upgrade(UpgradeKind.Phoenix, UpgradeSlot.Passive, "꺼지지 않는 불씨", "쓰러질 공격을 맞으면\n불길과 함께 되살아난다", "#FF9A52", u => { u.countName = "되살아날 체력"; u.countUnit = "칸"; u.cooldownName = "다시 켜짐"; },
                Lv(1, 120, 5, 0, 150), Lv(1, 180, 6.5f, 0, 110), Lv(2, 260, 8, 0, 80)),
            Upgrade(UpgradeKind.Stardust, UpgradeSlot.Passive, "별 부스러기", "쓰러진 적이 별이 되어\n다른 적을 쫓는다", "#FFCF8F", u => { u.countName = "나오는 별"; },
                Lv(1, 26, 0), Lv(2, 22, 0), Lv(3, 24, 0), Lv(4, 26, 0)),
            Upgrade(UpgradeKind.Overcast, UpgradeSlot.Passive, "겹친 주문", "마법을 여러 번 쓰면\n한 번은 겹쳐 나간다", "#CDB8FF", u => { u.countName = "필요한 시전"; u.countUnit = "번"; u.percentName = "빨라지는 재사용"; },
                Lv(4, 0, 0, 0, 0, 10), Lv(3, 0, 0, 0, 0, 15), Lv(2, 0, 0, 0, 0, 22), Lv(1, 0, 0, 0, 0, 30)),
            Upgrade(UpgradeKind.Execute, UpgradeSlot.Passive, "마지막 숨", "약해진 적은 바로 터진다.\n보스에게는 통하지 않는다", "#FF86B8", u => { u.percentName = "끝나는 체력"; u.damageName = "폭발 피해"; },
                Lv(0, 34, 1.9f, 0, 0, 10), Lv(0, 44, 2.3f, 0, 0, 15), Lv(0, 56, 2.7f, 0, 0, 20), Lv(0, 72, 3.2f, 0, 0, 27)),
            Upgrade(UpgradeKind.Whim, UpgradeSlot.Passive, "변덕쟁이 별", "별이 제멋대로 고른다:\n별똥, 번개, 얼음, 빛", "#F4B0FF", u => { u.countName = "맞는 적"; u.countUnit = "명"; u.cooldownName = "부리는 간격"; },
                Lv(2, 34, 0, 0, 7), Lv(3, 42, 0, 0, 6), Lv(4, 52, 0, 0, 5), Lv(6, 62, 0, 0, 4)),
            Upgrade(UpgradeKind.Reach, UpgradeSlot.Passive, "큰 검", "검이 커져서 평타가\n더 멀리, 더 넓게 닿는다", "#8FE0FF", u => { u.countName = "추가 각도"; u.countUnit = "도"; u.percentName = "추가 길이"; },
                Lv(25, 0, 0, 0, 0, 15), Lv(50, 0, 0, 0, 0, 30), Lv(75, 0, 0, 0, 0, 45), Lv(110, 0, 0, 0, 0, 60)),
            Upgrade(UpgradeKind.Edge, UpgradeSlot.Passive, "벼린 날", "모든 평타의 공격력이\n항상 더 세진다", "#FF9B7A", u => { u.percentName = "추가 공격력"; },
                Lv(0, 0, 0, 0, 0, 25), Lv(0, 0, 0, 0, 0, 50), Lv(0, 0, 0, 0, 0, 80), Lv(0, 0, 0, 0, 0, 120)),
            Fusion(UpgradeKind.SwordStorm, "검의 폭풍", "회오리 검이 돌 때마다\n사방으로 칼날을 날린다", "#FFC24D", UpgradeKind.Whirl, UpgradeKind.Crescent, u => { u.countName = "칼날"; u.radiusName = "크기"; },
                Lv(3, 20, 1.1f), Lv(6, 26, 1.4f)),
            Fusion(UpgradeKind.Supernova, "초신성", "땅에 뜬 해가 질 때\n크게 터지며 별을 뿌린다", "#FFC46B", UpgradeKind.Echo, UpgradeKind.Sun, u => { u.countName = "별"; },
                Lv(8, 160, 6), Lv(16, 260, 8))
        };

        private static UpgradeDefinition Upgrade(UpgradeKind kind, UpgradeSlot slot, string title, string description, string color, Action<UpgradeDefinition> names, params UpgradeLevel[] levels) =>
            Asset<UpgradeDefinition>("Data/Upgrades/" + kind, u =>
            {
                u.kind = kind; u.slot = slot; u.title = title; u.description = description; u.color = Hex(color); u.levels = levels;
                names(u);
            });

        private static UpgradeDefinition Fusion(UpgradeKind kind, string title, string description, string color, UpgradeKind a, UpgradeKind b, Action<UpgradeDefinition> names, params UpgradeLevel[] levels) =>
            Upgrade(kind, UpgradeSlot.Fusion, title, description, color, u =>
            {
                u.needsA = a; u.needsB = b; u.needsLevel = 2;
                names(u);
            }, levels);

        private static ChapterDefinition Chapter(string file, string title, string subtitle, IslandStyle style, int seed, float radius, int threat, int attackers, float attackRate, float enemyHealth, SkyPalette palette, EnemyKind boss, params WaveDefinition[] waves) =>
            Asset<ChapterDefinition>("Data/Chapters/" + file, c =>
            {
                c.title = title; c.subtitle = subtitle; c.style = style; c.seed = seed; c.arenaRadius = radius; c.threat = threat; c.maxAttackers = attackers; c.attackRate = attackRate; c.enemyHealth = enemyHealth;
                c.palette = palette; c.waves = waves; c.endsWithBoss = true; c.boss = boss;
            });

        private static ChapterDefinition[] Chapters() => new[]
        {
            Chapter("1_Garden", "가라앉은 정원", "첫 번째 불씨", IslandStyle.Garden, 11, 13.5f, 1, 4, 1, 1, new SkyPalette
                {
                    top = Hex("#0A1230"), horizon = Hex("#2E6F8E"), cloud = Hex("#1C4560"), cloudDeep = Hex("#0B1D33"), cloudCrest = Hex("#5E9FB8"), fog = Hex("#1B4159"),
                    light = Hex("#9CC8FF"), lightIntensity = 1.15f, lightAngles = new Vector2(48, -38), ambientSky = Hex("#4A6488"), ambientGround = Hex("#1D2838"),
                    orb = new Color(2.3f, 2.8f, 3.4f), orbSize = 0.075f, stars = 1, aurora = 0.8f, accent = new Color(0.5f, 1.7f, 1.6f), stone = Hex("#7F8388"), foliage = Hex("#2B5C4E"), saturation = 8
                }, EnemyKind.Gardener,
                Wave(7, 0.4f, (EnemyKind.Shade, 16)),
                Wave(8, 0.4f, (EnemyKind.Shade, 14), (EnemyKind.Bomber, 9)),
                Wave(8, 0.4f, (EnemyKind.Shade, 15), (EnemyKind.Lancer, 9)),
                Wave(9, 0.35f, (EnemyKind.Shade, 14), (EnemyKind.Watcher, 9), (EnemyKind.Bomber, 6)),
                Wave(9, 0.35f, (EnemyKind.Lancer, 15), (EnemyKind.Bomber, 11)),
                Wave(10, 0.35f, (EnemyKind.Shade, 16), (EnemyKind.Lancer, 9), (EnemyKind.Watcher, 8), (EnemyKind.Brute, 2))),
            Chapter("2_Dunes", "유리 사막", "두 번째 불씨", IslandStyle.Dunes, 29, 14, 1, 5, 1.15f, 1, new SkyPalette
                {
                    top = Hex("#0E1330"), horizon = Hex("#A8703F"), cloud = Hex("#5C4038"), cloudDeep = Hex("#241A24"), cloudCrest = Hex("#D8A062"), fog = Hex("#5A4038"),
                    light = Hex("#FFE0B0"), lightIntensity = 1.2f, lightAngles = new Vector2(46, 28), ambientSky = Hex("#5C5A78"), ambientGround = Hex("#2C2420"),
                    orb = new Color(3.4f, 2.7f, 1.7f), orbSize = 0.085f, stars = 1, aurora = 0, accent = new Color(1.5f, 1.25f, 0.6f), stone = Hex("#8F8272"), foliage = Hex("#A38A5E"), saturation = 6
                }, EnemyKind.Colossus,
                Wave(9, 0.4f, (EnemyKind.Shade, 15), (EnemyKind.Raven, 11)),
                Wave(9, 0.4f, (EnemyKind.Splitter, 10), (EnemyKind.Watcher, 9), (EnemyKind.Shade, 8)),
                Wave(10, 0.35f, (EnemyKind.Raven, 12), (EnemyKind.Lancer, 10), (EnemyKind.Bomber, 10)),
                Wave(10, 0.35f, (EnemyKind.Brute, 5), (EnemyKind.Raven, 9), (EnemyKind.Watcher, 9), (EnemyKind.Shade, 8)),
                Wave(11, 0.35f, (EnemyKind.Raven, 18), (EnemyKind.Splitter, 10), (EnemyKind.Bomber, 9)),
                Wave(12, 0.35f, (EnemyKind.Splitter, 10), (EnemyKind.Brute, 5), (EnemyKind.Lancer, 8), (EnemyKind.Shade, 11))),
            Chapter("3_Frost", "얼어붙은 호수", "세 번째 불씨", IslandStyle.Frost, 43, 14, 2, 6, 1.25f, 1.15f, new SkyPalette
                {
                    top = Hex("#07162E"), horizon = Hex("#6FA9C9"), cloud = Hex("#3B647F"), cloudDeep = Hex("#142A42"), cloudCrest = Hex("#BFE3F2"), fog = Hex("#3A6079"),
                    light = Hex("#CFEAFF"), lightIntensity = 1.15f, lightAngles = new Vector2(50, -30), ambientSky = Hex("#55708C"), ambientGround = Hex("#222E3E"),
                    orb = new Color(2.6f, 3, 3.4f), orbSize = 0.06f, stars = 1, aurora = 1, accent = new Color(0.6f, 1.35f, 2), stone = Hex("#7C8C9C"), foliage = Hex("#40677A"), saturation = 4
                }, EnemyKind.FrostWitch,
                Wave(10, 0.38f, (EnemyKind.Guard, 10), (EnemyKind.Shade, 21)),
                Wave(11, 0.38f, (EnemyKind.Guard, 7), (EnemyKind.Watcher, 11), (EnemyKind.Raven, 14)),
                Wave(12, 0.35f, (EnemyKind.Hexer, 10), (EnemyKind.Shade, 18), (EnemyKind.Bomber, 13)),
                Wave(12, 0.35f, (EnemyKind.Lancer, 15), (EnemyKind.Raven, 13), (EnemyKind.Hexer, 7), (EnemyKind.Brute, 2)),
                Wave(12, 0.35f, (EnemyKind.Watcher, 20), (EnemyKind.Guard, 13), (EnemyKind.Bomber, 11)),
                Wave(13, 0.35f, (EnemyKind.Guard, 13), (EnemyKind.Hexer, 10), (EnemyKind.Lancer, 11), (EnemyKind.Splitter, 8), (EnemyKind.Shade, 8))),
            Chapter("4_BellTower", "부서진 종탑", "네 번째 불씨", IslandStyle.BellTower, 23, 14, 2, 7, 1.4f, 1.25f, new SkyPalette
                {
                    top = Hex("#150B33"), horizon = Hex("#7A3F9E"), cloud = Hex("#3B2466"), cloudDeep = Hex("#170D33"), cloudCrest = Hex("#9A6BC4"), fog = Hex("#3A2362"),
                    light = Hex("#DCCBFF"), lightIntensity = 1.2f, lightAngles = new Vector2(44, 32), ambientSky = Hex("#4E5378"), ambientGround = Hex("#201C30"),
                    orb = new Color(2.9f, 2.1f, 3.4f), orbSize = 0.06f, stars = 0.8f, aurora = 1, accent = new Color(1.4f, 0.7f, 2.1f), stone = Hex("#86878F"), foliage = Hex("#7A4F9C"), saturation = 8
                }, EnemyKind.Bellkeeper,
                Wave(11, 0.36f, (EnemyKind.Obelisk, 5), (EnemyKind.Shade, 18), (EnemyKind.Raven, 10)),
                Wave(12, 0.35f, (EnemyKind.Obelisk, 5), (EnemyKind.Lancer, 15), (EnemyKind.Bomber, 14)),
                Wave(13, 0.35f, (EnemyKind.Brute, 8), (EnemyKind.Hexer, 9), (EnemyKind.Splitter, 9), (EnemyKind.Shade, 10)),
                Wave(13, 0.32f, (EnemyKind.Watcher, 16), (EnemyKind.Guard, 10), (EnemyKind.Raven, 14)),
                Wave(13, 0.32f, (EnemyKind.Hexer, 14), (EnemyKind.Bomber, 18), (EnemyKind.Lancer, 12)),
                Wave(14, 0.32f, (EnemyKind.Obelisk, 5), (EnemyKind.Guard, 10), (EnemyKind.Hexer, 8), (EnemyKind.Lancer, 10), (EnemyKind.Brute, 3))),
            Chapter("5_Grove", "등불 숲", "다섯 번째 불씨", IslandStyle.Grove, 57, 14.5f, 3, 9, 1.6f, 1.4f, new SkyPalette
                {
                    top = Hex("#07181C"), horizon = Hex("#3E8F6A"), cloud = Hex("#1F4F48"), cloudDeep = Hex("#0A2326"), cloudCrest = Hex("#7CCB98"), fog = Hex("#1E4C44"),
                    light = Hex("#C8F2D0"), lightIntensity = 1.1f, lightAngles = new Vector2(52, 24), ambientSky = Hex("#44685F"), ambientGround = Hex("#1A2A26"),
                    orb = new Color(2.5f, 3.2f, 2.3f), orbSize = 0.07f, stars = 0.7f, aurora = 0.5f, accent = new Color(0.8f, 1.8f, 0.7f), stone = Hex("#75807A"), foliage = Hex("#2F6B4A"), saturation = 8
                }, EnemyKind.Lantern,
                Wave(13, 0.32f, (EnemyKind.Raven, 21), (EnemyKind.Splitter, 15), (EnemyKind.Hexer, 9)),
                Wave(13, 0.32f, (EnemyKind.Guard, 15), (EnemyKind.Lancer, 18), (EnemyKind.Watcher, 14)),
                Wave(14, 0.3f, (EnemyKind.Bomber, 27), (EnemyKind.Brute, 10), (EnemyKind.Hexer, 12)),
                Wave(14, 0.3f, (EnemyKind.Obelisk, 5), (EnemyKind.Raven, 18), (EnemyKind.Shade, 22), (EnemyKind.Lancer, 9)),
                Wave(14, 0.3f, (EnemyKind.Splitter, 22), (EnemyKind.Hexer, 15), (EnemyKind.Raven, 15)),
                Wave(15, 0.3f, (EnemyKind.Brute, 14), (EnemyKind.Splitter, 16), (EnemyKind.Guard, 12), (EnemyKind.Watcher, 14), (EnemyKind.Lancer, 9))),
            Chapter("6_Throne", "월식의 왕좌", "마지막 불씨", IslandStyle.Throne, 37, 14.5f, 3, 10, 1.8f, 1.5f, new SkyPalette
                {
                    top = Hex("#1A0610"), horizon = Hex("#B5333A"), cloud = Hex("#4A1424"), cloudDeep = Hex("#1C0711"), cloudCrest = Hex("#A83F45"), fog = Hex("#4A1626"),
                    light = Hex("#FFC4A8"), lightIntensity = 1.25f, lightAngles = new Vector2(42, -28), ambientSky = Hex("#5C4C62"), ambientGround = Hex("#241722"),
                    orb = new Color(4.2f, 1.7f, 1), orbSize = 0.13f, eclipse = 1, stars = 0.5f, aurora = 0.3f, accent = new Color(1.7f, 1.2f, 0.68f), stone = Hex("#77727C"), foliage = Hex("#7A3340"), saturation = 6
                }, EnemyKind.Boss,
                Wave(14, 0.3f, (EnemyKind.Shade, 26), (EnemyKind.Lancer, 16), (EnemyKind.Watcher, 12)),
                Wave(14, 0.3f, (EnemyKind.Guard, 14), (EnemyKind.Hexer, 11), (EnemyKind.Splitter, 12), (EnemyKind.Raven, 15)),
                Wave(15, 0.3f, (EnemyKind.Brute, 12), (EnemyKind.Obelisk, 5), (EnemyKind.Shade, 7), (EnemyKind.Bomber, 19), (EnemyKind.Watcher, 11)),
                Wave(15, 0.28f, (EnemyKind.Hexer, 14), (EnemyKind.Lancer, 16), (EnemyKind.Raven, 19), (EnemyKind.Guard, 8)),
                Wave(15, 0.28f, (EnemyKind.Brute, 12), (EnemyKind.Raven, 22), (EnemyKind.Obelisk, 5), (EnemyKind.Hexer, 6), (EnemyKind.Bomber, 12)),
                Wave(16, 0.28f, (EnemyKind.Shade, 16), (EnemyKind.Lancer, 11), (EnemyKind.Guard, 9), (EnemyKind.Hexer, 8), (EnemyKind.Raven, 11), (EnemyKind.Brute, 7), (EnemyKind.Splitter, 8), (EnemyKind.Obelisk, 3)))
        };

        private static WaveDefinition Wave(int maxAlive, float interval, params (EnemyKind kind, int count)[] groups) => new WaveDefinition
        {
            maxAlive = maxAlive,
            interval = interval,
            groups = Array.ConvertAll(groups, g => new WaveDefinition.Group { kind = g.kind, count = g.count })
        };

        private static SkyPalette Ending() => new SkyPalette
        {
            top = Hex("#3E6FB0"), horizon = Hex("#FFB56B"), cloud = Hex("#F2A98C"), cloudDeep = Hex("#C07A86"), cloudCrest = Hex("#FFE3BD"), fog = Hex("#F0AE8E"),
            light = Hex("#FFD9A0"), lightIntensity = 2.3f, lightAngles = new Vector2(24, 168), ambientSky = Hex("#C9B4C4"), ambientGround = Hex("#8A6A66"),
            orb = new Color(9, 6, 3.2f), orbSize = 0.07f, stars = 0, aurora = 0, accent = new Color(2.2f, 1.4f, 0.6f), saturation = 12, exposure = 0.05f
        };

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }

        private static void BuildScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) return;
            Folder(Root + "/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // 새 씬을 열면 쓰지 않는 에셋이 메모리에서 내려가므로 다시 불러온다.
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraObject.transform.SetPositionAndRotation(new Vector3(0, 18, -16), Quaternion.Euler(50, 0, 0));

            var sunObject = new GameObject("Directional Light");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;

            var directorObject = new GameObject("Game");
            var director = directorObject.AddComponent<GameDirector>();
            var serialized = new SerializedObject(director);
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.FindProperty("mainCamera").objectReferenceValue = camera;
            serialized.FindProperty("sun").objectReferenceValue = sun;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
