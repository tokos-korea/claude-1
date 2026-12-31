using UnityEngine;

namespace Dawn
{
    /// <summary>모든 캐릭터 모형. 숫자는 모양 좌표이며 밸런스와 관계없다.</summary>
    public static class ModelFactory
    {
        internal static Color Rgb(string hex, float glow = 0)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            color.a = glow;
            return color;
        }

        public static CharacterModel Warden(Transform parent, Material source)
        {
            var model = new CharacterModel("Warden", parent, source, new Color(0.83f, 0.48f, 0.2f)) { Height = 1.75f };
            Color cloth = Rgb("#F3DFC1");
            Color lining = Rgb("#A57D66");
            Color armor = Rgb("#273053");
            Color boot = Rgb("#201A2D");
            Color gold = Rgb("#EDAB4B", 0.14f);
            Color glow = Rgb("#FFBD48", 1);
            Color scarf = Rgb("#E65012", 0.17f);

            model.Body = model.Pivot("Body", model.Root, Vector3.up * 0.25f);
            var kit = new MeshKit(7) { Variation = 0.025f };
            for (int side = -1; side <= 1; side += 2)
            {
                var foot = new Vector3(side * 0.145f, -0.21f, side * 0.045f);
                kit.At(foot).Lathe(new[] { new Vector2(0.1f, 0), new Vector2(0.078f, 0.24f),
                    new Vector2(0.119f, 0.34f), new Vector2(0.09f, 0.55f) }, 7, boot, 0, armor);
                kit.At(foot + new Vector3(0, 0.06f, 0.065f)).Rock(new Vector3(0.108f, 0.08f, 0.16f), boot, 0, 7);
                kit.At(foot).Lathe(new[] { new Vector2(0.127f, 0.3f), new Vector2(0.13f, 0.34f) }, 8, gold);
                kit.At(new Vector3(side * 0.33f, 0.59f, 0.09f), new Vector3(-17, 0, side * 11))
                    .Lathe(new[] { new Vector2(0.09f, -0.16f), new Vector2(0.13f, 0.2f) }, 7, boot, 0, armor);
            }
            kit.At(Vector3.zero).Lathe(new[] { new Vector2(0.37f, 0.12f), new Vector2(0.24f, 0.51f),
                new Vector2(0.33f, 0.81f), new Vector2(0.18f, 0.94f) }, 10, armor);
            kit.At(Vector3.zero).Lathe(new[] { new Vector2(0.38f, 0.12f), new Vector2(0.37f, 0.16f) }, 10, gold);
            kit.At(Vector3.zero).Lathe(new[] { new Vector2(0.29f, 0.46f), new Vector2(0.275f, 0.54f) }, 10, gold);

            kit.At(new Vector3(0, 0.57f, 0)).Lathe(new[] { new Vector2(0.385f, 0),
                new Vector2(0.34f, 0.28f) }, 10, armor);
            // Overlapping, gold-edged panels form an open mantle, long at the back.
            for (int i = 1; i <= 9; i++)
            {
                float a = i * 36;
                var turn = Quaternion.Euler(0, a, 0);
                float train = 0.5f - 0.5f * Mathf.Cos(a * Mathf.Deg2Rad);
                var shoulder = turn * new Vector3(0, 0.89f, 0.21f);
                var hem = turn * new Vector3(0, 0.42f - train * 0.42f, 0.51f + train * 0.19f);
                var across = turn * Vector3.right;
                Vector3 tip = hem + Vector3.down * 0.12f;
                Vector3 inner = Vector3.up * 0.4f;
                Vector3 l = hem - across * 0.235f, r = hem + across * 0.235f;
                kit.At(Vector3.zero).Face(shoulder - across * 0.16f, shoulder + across * 0.16f, l, cloth, inner);
                kit.Face(l, r, shoulder + across * 0.16f, i % 2 == 0 ? cloth : Rgb("#E8D4B7"), inner);
                kit.Face(l, r, tip, gold, inner);
                kit.Face(l, r, tip, lining, hem + turn * Vector3.forward);
                var clasp = Vector3.Lerp(hem, shoulder, 0.23f) + turn * Vector3.forward * 0.021f;
                kit.At(clasp, new Vector3(-28, a, 0), new Vector3(1, 1, 0.32f))
                    .Crystal(0.054f, 0.092f, 0.08f, 4, gold);
            }
            kit.At(new Vector3(0, 0.92f, 0.01f), new Vector3(-8, 0, -5))
                .Lathe(new[] { new Vector2(0.27f, -0.11f), new Vector2(0.395f, -0.02f), new Vector2(0.34f, 0.1f) }, 12, Rgb("#AA3412"), 0, scarf);
            kit.At(new Vector3(0, 0.88f, 0.37f), new Vector3(0, 45, 0)).Crystal(0.093f, 0.12f, 0.14f, 4, gold, glow);
            kit.Spawn("Cloak", model.Body, model.Material);

            model.Head = model.Pivot("Head", model.Body, new Vector3(0, 1.0f, 0));
            kit = new MeshKit(3) { Variation = 0.02f };
            kit.At(new Vector3(0, 0.21f, -0.025f)).Rock(new Vector3(0.364f, 0.34f, 0.36f), cloth, 0.01f, 12);
            kit.At(new Vector3(0, 0.34f, -0.14f), new Vector3(-65, 0, -8))
                .Lathe(new[] { new Vector2(0.264f, -0.08f), new Vector2(0.19f, 0.22f), new Vector2(0.024f, 0.56f) }, 9, cloth, 0, lining);
            kit.At(new Vector3(0, 0.21f, 0.215f), new Vector3(-18, 0, 0)).Rock(new Vector3(0.296f, 0.266f, 0.141f), gold, 0, 12);
            kit.At(new Vector3(0, 0.2f, 0.237f), new Vector3(-18, 0, 0)).Rock(new Vector3(0.272f, 0.244f, 0.148f), Rgb("#0B0C20"), 0, 12);
            for (int side = -1; side <= 1; side += 2)
            {
                kit.At(new Vector3(side * 0.092f, 0.219f, 0.377f), new Vector3(-18, 0, side * 6))
                    .Rock(new Vector3(0.027f, 0.072f, 0.022f), glow, 0, 7);
                kit.At(new Vector3(side * 0.28f, 0.15f, 0.14f), new Vector3(-12, 0, side * 14))
                    .Crystal(0.095f, 0.2f, 0.19f, 5, cloth);
            }
            kit.At(new Vector3(0, 0.45f, 0.232f), new Vector3(-23, 0, 0)).Crystal(0.045f, 0.081f, 0.063f, 4, gold);
            kit.Spawn("Hood", model.Head, model.Material);

            model.Weapon = model.Pivot("Sword", model.Root, new Vector3(0, 0.85f, 0));
            kit = new MeshKit(5) { Variation = 0.02f };
            kit.At(new Vector3(0, 0, 0.55f)).Rock(new Vector3(0.09f, 0.09f, 0.09f), boot, 0, 6);
            kit.At(new Vector3(0, 0, 0.62f), new Vector3(90, 0, 0)).Lathe(new[] { new Vector2(0.035f, -0.2f), new Vector2(0.035f, 0.1f) }, 6, armor);
            kit.At(new Vector3(0, 0, 0.74f)).Box(new Vector3(0.38f, 0.07f, 0.08f), gold, 0.8f);
            kit.At(new Vector3(0, 0, 0.76f)).Blade(0.2f, 1.5f, 0.045f, Rgb("#FFE2A8", 0.6f), Rgb("#FFC46B", 1.1f));
            for (int side = -1; side <= 1; side += 2)
                kit.At(new Vector3(side * 0.15f, 0, 0.78f), new Vector3(90, side * 25, 0)).Crystal(0.055f, 0.185f, 0.11f, 4, gold, glow);
            kit.At(new Vector3(0, 0.018f, 0.76f), new Vector3(90, 0, 0)).Crystal(0.082f, 0.2f, 0.12f, 4, gold, glow);
            kit.Spawn("Blade", model.Weapon, model.Material);
            return model;
        }

        public static CharacterModel Create(EnemyDefinition definition, Transform parent, Material source)
        {
            CharacterModel model = definition.kind switch
            {
                EnemyKind.Shade => Shade(definition, parent, source),
                EnemyKind.Lancer => Lancer(definition, parent, source),
                EnemyKind.Watcher => Watcher(definition, parent, source),
                EnemyKind.Brute => Brute(definition, parent, source),
                EnemyKind.Bomber => MonsterModels.Bomber(definition, parent, source),
                EnemyKind.Raven => MonsterModels.Raven(definition, parent, source),
                EnemyKind.Splitter => MonsterModels.Splitter(definition, parent, source),
                EnemyKind.Splitling => MonsterModels.Splitter(definition, parent, source),
                EnemyKind.Guard => MonsterModels.Guard(definition, parent, source),
                EnemyKind.Hexer => MonsterModels.Hexer(definition, parent, source),
                EnemyKind.Obelisk => MonsterModels.Obelisk(definition, parent, source),
                EnemyKind.Colossus => MonsterModels.Colossus(definition, parent, source),
                EnemyKind.Bellkeeper => MonsterModels.Bellkeeper(definition, parent, source),
                EnemyKind.Gardener => BossModels.Gardener(definition, parent, source),
                EnemyKind.FrostWitch => BossModels.FrostWitch(definition, parent, source),
                EnemyKind.Lantern => BossModels.Lantern(definition, parent, source),
                _ => Boss(definition, parent, source)
            };
            model.Root.localScale = Vector3.one * definition.modelScale;
            model.Height *= definition.modelScale;
            return model;
        }

        private static CharacterModel Shade(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Shade", parent, source, definition.rim) { Height = 1.25f };
            Color body = Rgb("#423577");
            Color dark = Rgb("#14112E");
            Color eye = Rgb("#FF5A8A", 1.4f);
            model.Body = model.Pivot("Body", model.Root, Vector3.up * 0.55f);
            var kit = new MeshKit(11);
            kit.Rock(new Vector3(0.44f, 0.4f, 0.5f), body, 0.12f, 7);
            kit.At(new Vector3(0, -0.28f, -0.1f)).Crystal(0.3f, 0.1f, 0.42f, 6, dark);
            for (int i = 0; i < 5; i++)
                kit.At(new Vector3((i - 2) * 0.13f, 0.24f - Mathf.Abs(i - 2) * 0.06f, -0.16f - Mathf.Abs(i - 2) * 0.03f), new Vector3(-38, 0, (2 - i) * 13)).Crystal(0.1f, 0.48f - Mathf.Abs(i - 2) * 0.08f, 0.05f, 5, dark, body);
            kit.At(new Vector3(-0.16f, 0.05f, 0.42f), new Vector3(0, -12, 24)).Box(new Vector3(0.17f, 0.075f, 0.07f), eye);
            kit.At(new Vector3(0.16f, 0.05f, 0.42f), new Vector3(0, 12, -24)).Box(new Vector3(0.17f, 0.075f, 0.07f), eye);
            for (int side = -1; side <= 1; side += 2)
            {
                kit.At(new Vector3(side * 0.27f, 0.24f, 0.22f), new Vector3(-35, 0, -side * 27))
                    .Crystal(0.125f, 0.37f, 0.16f, 5, dark, Rgb("#B96599", 0.1f));
                kit.At(new Vector3(side * 0.19f, 0.01f, 0.44f), new Vector3(0, 0, -side * 17))
                    .Crystal(0.052f, 0.06f, 0.168f, 4, Rgb("#D3BCBF"));
            }
            kit.Spawn("Core", model.Body, model.Material);

            model.LeftArm = Claw(model, new Vector3(-0.5f, -0.06f, 0.18f), body, dark, 21);
            model.RightArm = Claw(model, new Vector3(0.5f, -0.06f, 0.18f), body, dark, 22);
            return model;
        }

        private static Transform Claw(CharacterModel model, Vector3 position, Color body, Color dark, int seed)
        {
            Transform arm = model.Pivot("Claw", model.Body, position);
            var kit = new MeshKit(seed);
            kit.Rock(new Vector3(0.12f, 0.12f, 0.15f), body, 0.1f, 5);
            for (int i = 0; i < 3; i++)
                kit.At(new Vector3((i - 1) * 0.07f, -0.02f, 0.1f), new Vector3(82, (i - 1) * 16, 0)).Crystal(0.045f, 0.27f, 0.03f, 4, dark, body);
            kit.Spawn("Hand", arm, model.Material);
            return arm;
        }

        private static CharacterModel Lancer(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Lancer", parent, source, definition.rim) { Height = 1.9f };
            Color body = Rgb("#236385");
            Color dark = Rgb("#152231");
            Color glow = Rgb("#5AE0FF", 1.2f);
            model.Body = model.Pivot("Body", model.Root, Vector3.up * 0.8f);
            var kit = new MeshKit(31);
            kit.Lathe(new[] { new Vector2(0.06f, -0.75f), new Vector2(0.24f, -0.3f), new Vector2(0.17f, 0.05f), new Vector2(0.37f, 0.42f), new Vector2(0.16f, 0.62f) }, 6, dark, 0.05f, body);
            kit.At(new Vector3(-0.4f, 0.45f, 0), new Vector3(0, 0, 58)).Crystal(0.13f, 0.46f, 0.14f, 4, body, dark);
            kit.At(new Vector3(0.4f, 0.45f, 0), new Vector3(0, 0, -58)).Crystal(0.13f, 0.46f, 0.14f, 4, body, dark);
            kit.At(new Vector3(0, 0.28f, 0.27f), new Vector3(0, 45, 0)).Crystal(0.06f, 0.14f, 0.14f, 4, glow);
            kit.Spawn("Core", model.Body, model.Material);

            model.Head = model.Pivot("Head", model.Body, new Vector3(0, 0.72f, 0.04f));
            kit = new MeshKit(32);
            kit.At(Vector3.zero, new Vector3(18, 0, 0)).Crystal(0.19f, 0.52f, 0.2f, 5, body, dark);
            kit.At(new Vector3(0, 0.03f, 0.17f)).Box(new Vector3(0.24f, 0.05f, 0.06f), glow);
            kit.At(new Vector3(0, 0.17f, -0.08f), new Vector3(-66, 0, 0)).Crystal(0.105f, 0.64f, 0.09f, 5, Rgb("#206083"), glow);
            kit.At(Vector3.zero).Lathe(new[] { new Vector2(0.216f, -0.057f), new Vector2(0.209f, -0.015f) }, 8, Rgb("#C3BD8C"));
            kit.Spawn("Helm", model.Head, model.Material);

            model.Weapon = model.Pivot("Lance", model.Body, new Vector3(0.36f, 0.08f, 0.1f));
            kit = new MeshKit(33) { Variation = 0.02f };
            kit.At(new Vector3(0, 0, 0.2f), new Vector3(90, 0, 0)).Lathe(new[] { new Vector2(0.035f, -0.9f), new Vector2(0.05f, 0.75f) }, 5, dark);
            kit.At(new Vector3(0, 0, 0.9f)).Blade(0.24f, 0.95f, 0.07f, body, Rgb("#5AE0FF", 0.7f));
            kit.Spawn("Spear", model.Weapon, model.Material);
            return model;
        }

        private static CharacterModel Watcher(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Watcher", parent, source, definition.rim) { Height = 2.1f };
            Color body = Rgb("#54336E");
            Color dark = Rgb("#221430");
            Color eye = Rgb("#FF7AD0", 1.3f);
            model.Body = model.Pivot("Body", model.Root, Vector3.up * 1.35f);
            var kit = new MeshKit(41);
            kit.Rock(new Vector3(0.45f, 0.45f, 0.42f), body, 0.05f, 8);
            kit.At(new Vector3(0, 0, 0.27f)).Rock(new Vector3(0.3f, 0.3f, 0.17f), Rgb("#F6DCEB", 0.1f), 0, 9);
            kit.At(new Vector3(0, 0, 0.4f)).Rock(new Vector3(0.15f, 0.2f, 0.08f), eye, 0, 8);
            for (int i = 0; i < 4; i++)
                kit.At(new Vector3((i - 1.5f) * 0.17f, -0.38f, -0.05f), new Vector3(0, 0, (i - 1.5f) * 9)).Crystal(0.075f, 0.1f, 0.6f - Mathf.Abs(i - 1.5f) * 0.14f, 4, dark);
            kit.At(new Vector3(0, 0, 0.475f)).Rock(new Vector3(0.041f, 0.123f, 0.032f), dark, 0, 8);
            kit.At(new Vector3(0, 0, 0.29f)).Torus(0.346f, 0.031f, 20, Rgb("#E5A15E"));
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 24;
                kit.At(Quaternion.Euler(0, 0, a) * Vector3.up * 0.39f, new Vector3(-20, 0, a))
                    .Crystal(0.073f, i % 2 == 0 ? 0.29f : 0.17f, 0.11f, 4, body, Rgb("#B87CBD", 0.18f));
            }
            kit.Spawn("Eye", model.Body, model.Material);

            model.Halo = model.Pivot("Halo", model.Body, Vector3.zero);
            model.Shards = new Transform[5];
            for (int i = 0; i < model.Shards.Length; i++)
            {
                float a = i / (float)model.Shards.Length * Mathf.PI * 2;
                Transform shard = model.Pivot("Shard", model.Halo, new Vector3(Mathf.Cos(a) * 0.78f, 0, Mathf.Sin(a) * 0.78f));
                shard.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 24);
                new MeshKit(50 + i).Crystal(0.09f, 0.32f, 0.24f, 4, body, Rgb("#FF7AD0", 0.5f)).Spawn("Shard", shard, model.Material);
                model.Shards[i] = shard;
            }
            return model;
        }

        private static CharacterModel Brute(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Brute", parent, source, definition.rim) { Height = 2.5f };
            Color stone = Rgb("#5C4A52");
            Color dark = Rgb("#2A2026");
            Color lava = Rgb("#FF7A3D", 1.2f);
            model.Body = model.Pivot("Body", model.Root, Vector3.up * 1.05f);
            var kit = new MeshKit(61);
            kit.Rock(new Vector3(0.88f, 0.76f, 0.68f), stone, 0.12f, 8);
            kit.At(new Vector3(0, -0.58f, 0)).Rock(new Vector3(0.52f, 0.42f, 0.46f), dark, 0.1f, 7);
            kit.At(new Vector3(-0.5f, 0.56f, -0.12f), new Vector3(-18, 0, 26)).Crystal(0.25f, 0.6f, 0.2f, 5, stone, dark);
            kit.At(new Vector3(0.44f, 0.6f, -0.16f), new Vector3(-24, 0, -20)).Crystal(0.28f, 0.8f, 0.2f, 5, stone, dark);
            kit.At(new Vector3(0, 0.6f, -0.32f), new Vector3(-32, 0, 0)).Crystal(0.22f, 0.7f, 0.2f, 5, dark, stone);
            kit.At(new Vector3(0, 0.02f, 0.64f), new Vector3(0, 45, 0)).Crystal(0.15f, 0.27f, 0.27f, 4, lava);
            kit.At(new Vector3(-0.32f, 0.14f, 0.58f), new Vector3(0, -20, 32)).Box(new Vector3(0.34f, 0.045f, 0.06f), lava);
            kit.At(new Vector3(0.32f, 0.14f, 0.58f), new Vector3(0, 20, -32)).Box(new Vector3(0.34f, 0.045f, 0.06f), lava);
            kit.Spawn("Core", model.Body, model.Material);

            model.Head = model.Pivot("Head", model.Body, new Vector3(0, 0.62f, 0.4f));
            kit = new MeshKit(62);
            kit.Rock(new Vector3(0.28f, 0.23f, 0.28f), dark, 0.08f, 6);
            kit.At(new Vector3(-0.1f, 0.02f, 0.24f)).Box(new Vector3(0.1f, 0.055f, 0.07f), lava);
            kit.At(new Vector3(0.1f, 0.02f, 0.24f)).Box(new Vector3(0.1f, 0.055f, 0.07f), lava);
            kit.Spawn("Head", model.Head, model.Material);

            model.LeftArm = Fist(model, -1, stone, dark, lava, 63);
            model.RightArm = Fist(model, 1, stone, dark, lava, 64);
            return model;
        }

        private static Transform Fist(CharacterModel model, float side, Color stone, Color dark, Color lava, int seed)
        {
            Transform arm = model.Pivot("Arm", model.Body, new Vector3(side * 0.98f, 0.28f, 0));
            var kit = new MeshKit(seed);
            kit.Rock(new Vector3(0.32f, 0.3f, 0.32f), dark, 0.1f, 6);
            kit.At(new Vector3(side * 0.12f, -0.72f, 0.24f)).Rock(new Vector3(0.44f, 0.42f, 0.44f), stone, 0.1f, 7);
            kit.At(new Vector3(side * 0.05f, -0.34f, 0.12f), new Vector3(-18, 0, 0)).Box(new Vector3(0.26f, 0.42f, 0.26f), dark);
            kit.At(new Vector3(side * 0.12f, -0.5f, 0.27f)).Lathe(new[] { new Vector2(0.4f, 0), new Vector2(0.4f, 0.05f) }, 7, lava);
            for (int i = -1; i <= 1; i++)
                kit.At(new Vector3(side * 0.1f + i * 0.24f, -0.76f, 0.59f), new Vector3(21, 0, 0))
                    .Box(new Vector3(0.18f, 0.29f, 0.19f), i == 0 ? lava : dark, 0.77f);
            kit.Spawn("Fist", arm, model.Material);
            return arm;
        }

        private static CharacterModel Boss(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Eclipse", parent, source, definition.rim) { Height = 3.1f };
            Color robe = Rgb("#3A1B2C");
            Color dark = Rgb("#150A14");
            Color bone = Rgb("#D9C3B4");
            Color ember = Rgb("#FF4F4A", 1.3f);
            Color corona = Rgb("#FFB066", 1.5f);

            model.Body = model.Pivot("Body", model.Root, Vector3.up * 0.35f);
            var kit = new MeshKit(71);
            kit.Lathe(new[] { new Vector2(0.95f, 0), new Vector2(0.74f, 0.32f), new Vector2(0.46f, 0.92f), new Vector2(0.4f, 1.4f), new Vector2(0.58f, 1.76f), new Vector2(0.24f, 1.98f) }, 9, dark, 0.07f, robe);
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * 360;
                kit.At(Quaternion.Euler(0, a, 0) * new Vector3(0, 0.1f, 0.78f), new Vector3(168, a, 0)).Crystal(0.18f, 0.58f, 0.2f, 4, robe, dark);
            }
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 3; i++)
                    kit.At(new Vector3(side * (0.55f + i * 0.13f), 1.72f - i * 0.05f, -0.06f), new Vector3(0, 0, -side * (30 + i * 24))).Crystal(0.13f, 0.72f - i * 0.12f, 0.12f, 4, bone, dark);
            kit.At(new Vector3(0, 1.45f, 0.42f), new Vector3(0, 45, 0)).Crystal(0.13f, 0.3f, 0.4f, 4, ember);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 4; i++)
                    kit.At(new Vector3(side * (0.59f + 0.17f * i), 1.66f - 0.115f * i, -0.23f),
                        new Vector3(-18, 0, -side * (138 - i * 9)))
                        .Crystal(0.152f, 1.39f - 0.17f * i, 0.29f, 5, dark, i % 2 == 0 ? Rgb("#B53450", 0.14f) : robe);
            kit.Spawn("Robe", model.Body, model.Material);

            model.Head = model.Pivot("Head", model.Body, new Vector3(0, 2.16f, 0.06f));
            kit = new MeshKit(72);
            kit.Rock(new Vector3(0.26f, 0.34f, 0.28f), bone, 0.03f, 7);
            kit.At(new Vector3(0, -0.2f, 0.12f), new Vector3(16, 0, 0)).Crystal(0.15f, 0.08f, 0.38f, 5, bone);
            kit.At(new Vector3(-0.1f, 0.02f, 0.25f), new Vector3(0, 0, -20)).Box(new Vector3(0.13f, 0.06f, 0.06f), ember);
            kit.At(new Vector3(0.1f, 0.02f, 0.25f), new Vector3(0, 0, 20)).Box(new Vector3(0.13f, 0.06f, 0.06f), ember);
            for (int i = 0; i < 5; i++)
                kit.At(new Vector3((i - 2) * 0.12f, 0.27f, 0), new Vector3(-8, 0, (2 - i) * 15)).Crystal(0.05f, 0.44f - Mathf.Abs(i - 2) * 0.07f, 0.05f, 4, bone, corona);
            kit.Spawn("Mask", model.Head, model.Material);

            model.Halo = model.Pivot("Halo", model.Body, new Vector3(0, 2.1f, -0.42f));
            kit = new MeshKit(73);
            kit.Torus(1.02f, 0.034f, 48, corona).Torus(0.91f, 0.019f, 40, ember);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * 360;
                kit.At(Quaternion.Euler(0, 0, a) * Vector3.up * 1.12f, new Vector3(0, 0, a)).Crystal(0.055f, i % 3 == 0 ? 0.52f : 0.24f, 0.05f, 4, corona);
            }
            kit.Spawn("Corona", model.Halo, model.Material, false);

            model.LeftArm = Talon(model, -1, bone, dark, 74);
            model.RightArm = Talon(model, 1, bone, dark, 75);

            model.Weapon = model.Pivot("Glaive", model.RightArm, new Vector3(0.05f, -0.1f, 0.1f));
            kit = new MeshKit(76) { Variation = 0.03f };
            kit.At(Vector3.zero, new Vector3(90, 0, 0)).Lathe(new[] { new Vector2(0.05f, -1.3f), new Vector2(0.06f, 1.35f) }, 6, dark);
            kit.At(new Vector3(0, 0, 1.3f)).Blade(0.52f, 1.5f, 0.09f, robe, Rgb("#FF4F4A", 0.9f));
            kit.At(new Vector3(0, 0, -1.25f), new Vector3(-90, 0, 0)).Crystal(0.12f, 0.42f, 0.1f, 4, ember);
            kit.Spawn("Glaive", model.Weapon, model.Material);
            return model;
        }

        private static Transform Talon(CharacterModel model, float side, Color bone, Color dark, int seed)
        {
            Transform arm = model.Pivot("Arm", model.Body, new Vector3(side * 0.98f, 1.3f, 0.32f));
            var kit = new MeshKit(seed);
            kit.Rock(new Vector3(0.17f, 0.15f, 0.2f), bone, 0.06f, 6);
            for (int i = 0; i < 4; i++)
                kit.At(new Vector3((i - 1.5f) * 0.08f, 0, 0.15f), new Vector3(78, (i - 1.5f) * 14, 0)).Crystal(0.045f, 0.36f, 0.04f, 4, bone, dark);
            kit.Spawn("Hand", arm, model.Material);
            return arm;
        }
    }
}
