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
            config.boss = Asset<BossStats>("Data/BossStats", null);
            config.feel = Asset<FeelSettings>("Data/FeelSettings", null);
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
            if (asset != null) return asset;
            Folder(Path.GetDirectoryName(full).Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            setup?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, full);
            if (path == "Data/GameConfig") ((GameConfig)(object)asset).endingPalette = Ending();
            return asset;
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

        private static EnemyDefinition[] Enemies() => new[]
        {
            Asset<EnemyDefinition>("Data/Enemies/Shade", e =>
            {
                e.kind = EnemyKind.Shade; e.displayName = "그림자"; e.health = 58; e.moveSpeed = 4.4f; e.radius = 0.55f; e.modelScale = 1.18f; e.stagger = 0.28f; e.score = 100; e.orbs = 3;
                e.damage = 10; e.attackRange = 2.5f; e.windup = 0.55f; e.strike = 0.2f; e.recover = 0.55f; e.cooldown = 1.1f; e.attackRadius = 1.35f; e.dashSpeed = 13; e.rim = new Color(1.5f, 0.5f, 1.25f);
            }),
            Asset<EnemyDefinition>("Data/Enemies/Lancer", e =>
            {
                e.kind = EnemyKind.Lancer; e.displayName = "창귀"; e.health = 84; e.moveSpeed = 3.5f; e.radius = 0.55f; e.modelScale = 1.12f; e.stagger = 0.24f; e.knockbackResist = 0.2f; e.score = 180; e.orbs = 5;
                e.damage = 16; e.attackRange = 8; e.windup = 0.8f; e.strike = 0.34f; e.recover = 0.9f; e.cooldown = 1.8f; e.attackRadius = 0.85f; e.dashSpeed = 27; e.rim = new Color(0.4f, 1.1f, 1.5f);
            }),
            Asset<EnemyDefinition>("Data/Enemies/Watcher", e =>
            {
                e.kind = EnemyKind.Watcher; e.displayName = "응시자"; e.health = 62; e.moveSpeed = 3; e.radius = 0.6f; e.modelScale = 1.15f; e.stagger = 0.35f; e.score = 160; e.orbs = 4;
                e.damage = 9; e.attackRange = 10; e.windup = 0.75f; e.strike = 0.2f; e.recover = 0.7f; e.cooldown = 2.1f; e.attackRadius = 0.3f; e.projectileSpeed = 8; e.projectileCount = 3; e.rim = new Color(1.4f, 0.55f, 1.2f);
            }),
            Asset<EnemyDefinition>("Data/Enemies/Brute", e =>
            {
                e.kind = EnemyKind.Brute; e.displayName = "바위거한"; e.health = 270; e.moveSpeed = 2.5f; e.radius = 0.95f; e.modelScale = 1.05f; e.stagger = 0; e.knockbackResist = 0.82f; e.score = 450; e.orbs = 10;
                e.damage = 26; e.attackRange = 4.1f; e.windup = 1.05f; e.strike = 0.2f; e.recover = 1.25f; e.cooldown = 1.5f; e.attackRadius = 3; e.rim = new Color(1.35f, 0.62f, 0.3f);
            }),
            Asset<EnemyDefinition>("Data/Enemies/Eclipse", e =>
            {
                e.kind = EnemyKind.Boss; e.displayName = "월식"; e.health = 2300; e.moveSpeed = 3.1f; e.radius = 1.15f; e.modelScale = 1.12f; e.stagger = 0; e.knockbackResist = 1; e.score = 5000; e.orbs = 30; e.spawnTime = 1.2f;
                e.damage = 22; e.attackRange = 5; e.rim = new Color(1.6f, 0.5f, 0.35f);
            })
        };

        private static UpgradeDefinition[] Upgrades() => new[]
        {
            Upgrade("Damage", UpgradeKind.Damage, "벼린 새벽", "주는 피해가\n20% 늘어난다", 0.2f, 4, "#FFB057"),
            Upgrade("Range", UpgradeKind.Range, "긴 빛줄기", "검이 닿는 거리가\n18% 늘어난다", 0.18f, 3, "#FFD978"),
            Upgrade("Health", UpgradeKind.Health, "굳센 심지", "최대 체력이 30 늘고\n그만큼 회복한다", 30, 3, "#FF7C70"),
            Upgrade("Speed", UpgradeKind.Speed, "바람의 발", "이동 속도가\n12% 빨라진다", 0.12f, 3, "#7FE3C4"),
            Upgrade("Dash", UpgradeKind.Dash, "잔상", "회피를 한 번 더\n이어서 쓸 수 있다", 1, 2, "#8CC8FF"),
            Upgrade("HealOnKill", UpgradeKind.HealOnKill, "빛의 갈증", "적을 쓰러뜨리면\n체력을 3 회복한다", 3, 3, "#FF9BB8"),
            Upgrade("BurstGain", UpgradeKind.BurstGain, "이른 아침", "새벽빛 게이지가\n35% 빨리 찬다", 0.35f, 3, "#C5B2FF"),
            Upgrade("Shockwave", UpgradeKind.Shockwave, "메아리", "세 번째 베기가\n충격파를 일으킨다", 0.5f, 3, "#FFE9BD")
        };

        private static UpgradeDefinition Upgrade(string file, UpgradeKind kind, string title, string description, float value, int stacks, string color) =>
            Asset<UpgradeDefinition>("Data/Upgrades/" + file, u =>
            {
                u.kind = kind; u.title = title; u.description = description; u.value = value; u.maxStacks = stacks; u.color = Hex(color);
            });

        private static ChapterDefinition[] Chapters() => new[]
        {
            Asset<ChapterDefinition>("Data/Chapters/1_Garden", c =>
            {
                c.title = "가라앉은 정원"; c.subtitle = "첫 번째 불씨"; c.style = IslandStyle.Garden; c.seed = 11; c.arenaRadius = 13.5f; c.healOnEnter = 1;
                c.palette = new SkyPalette
                {
                    top = Hex("#0A1230"), horizon = Hex("#2E6F8E"), cloud = Hex("#1C4560"), cloudDeep = Hex("#0B1D33"), cloudCrest = Hex("#5E9FB8"), fog = Hex("#1B4159"),
                    light = Hex("#9CC8FF"), lightIntensity = 1.15f, lightAngles = new Vector2(48, -38), ambientSky = Hex("#4A6488"), ambientGround = Hex("#1D2838"),
                    orb = new Color(2.3f, 2.8f, 3.4f), orbSize = 0.075f, stars = 1, aurora = 0.8f, accent = new Color(0.5f, 1.7f, 1.6f), stone = Hex("#7F8388"), foliage = Hex("#2B5C4E"), saturation = 8
                };
                c.waves = new[]
                {
                    Wave(5, 0.5f, (EnemyKind.Shade, 7)),
                    Wave(5, 0.5f, (EnemyKind.Shade, 6), (EnemyKind.Lancer, 3)),
                    Wave(6, 0.45f, (EnemyKind.Shade, 7), (EnemyKind.Lancer, 2), (EnemyKind.Watcher, 3))
                };
            }),
            Asset<ChapterDefinition>("Data/Chapters/2_BellTower", c =>
            {
                c.title = "부서진 종탑"; c.subtitle = "두 번째 불씨"; c.style = IslandStyle.BellTower; c.seed = 23; c.arenaRadius = 14; c.healOnEnter = 0.5f;
                c.palette = new SkyPalette
                {
                    top = Hex("#150B33"), horizon = Hex("#7A3F9E"), cloud = Hex("#3B2466"), cloudDeep = Hex("#170D33"), cloudCrest = Hex("#9A6BC4"), fog = Hex("#3A2362"),
                    light = Hex("#DCCBFF"), lightIntensity = 1.2f, lightAngles = new Vector2(44, 32), ambientSky = Hex("#4E5378"), ambientGround = Hex("#201C30"),
                    orb = new Color(2.9f, 2.1f, 3.4f), orbSize = 0.06f, stars = 0.8f, aurora = 1, accent = new Color(1.4f, 0.7f, 2.1f), stone = Hex("#86878F"), foliage = Hex("#7A4F9C"), saturation = 8
                };
                c.waves = new[]
                {
                    Wave(6, 0.42f, (EnemyKind.Shade, 8), (EnemyKind.Watcher, 3)),
                    Wave(6, 0.45f, (EnemyKind.Shade, 5), (EnemyKind.Lancer, 4), (EnemyKind.Brute, 1)),
                    Wave(7, 0.4f, (EnemyKind.Shade, 7), (EnemyKind.Lancer, 3), (EnemyKind.Watcher, 3), (EnemyKind.Brute, 2))
                };
            }),
            Asset<ChapterDefinition>("Data/Chapters/3_Throne", c =>
            {
                c.title = "월식의 왕좌"; c.subtitle = "마지막 불씨"; c.style = IslandStyle.Throne; c.seed = 37; c.arenaRadius = 14.5f; c.healOnEnter = 0.6f; c.endsWithBoss = true;
                c.palette = new SkyPalette
                {
                    top = Hex("#1A0610"), horizon = Hex("#B5333A"), cloud = Hex("#4A1424"), cloudDeep = Hex("#1C0711"), cloudCrest = Hex("#A83F45"), fog = Hex("#4A1626"),
                    light = Hex("#FFC4A8"), lightIntensity = 1.25f, lightAngles = new Vector2(42, -28), ambientSky = Hex("#5C4C62"), ambientGround = Hex("#241722"),
                    orb = new Color(4.2f, 1.7f, 1), orbSize = 0.13f, eclipse = 1, stars = 0.5f, aurora = 0.3f, accent = new Color(1.7f, 1.2f, 0.68f), stone = Hex("#77727C"), foliage = Hex("#7A3340"), saturation = 6
                };
                c.waves = new[]
                {
                    Wave(7, 0.38f, (EnemyKind.Shade, 8), (EnemyKind.Lancer, 4), (EnemyKind.Watcher, 3)),
                    Wave(7, 0.4f, (EnemyKind.Shade, 6), (EnemyKind.Lancer, 3), (EnemyKind.Watcher, 3), (EnemyKind.Brute, 3))
                };
            })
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
