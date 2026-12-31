using UnityEngine;

namespace Dawn
{
    /// <summary>둘째 섬부터 나오는 적과 중간 보스의 모형. 숫자는 모양 좌표다.</summary>
    internal static class MonsterModels
    {
        private static Color Rgb(string hex, float glow = 0) => ModelFactory.Rgb(hex, glow);

        internal static CharacterModel Bomber(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Bomber", parent, source, definition.rim) { Height = 1 };
            Color shell = Rgb("#702E25"), dark = Rgb("#1E1212"), hot = Rgb("#FF9A45", 1.4f);
            model.Body = model.Pivot("Body", model.Root, Vector3.up * 0.48f);
            var kit = new MeshKit(101);
            kit.Rock(new Vector3(0.38f, 0.38f, 0.38f), hot, 0.04f, 8);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 137.5f, y = Mathf.Lerp(-0.75f, 0.75f, i / 9f);
                Vector3 d = Quaternion.Euler(0, a, 0) * new Vector3(0, y, Mathf.Sqrt(1 - y * y));
                kit.At(d * 0.35f, Quaternion.LookRotation(d).eulerAngles).Box(new Vector3(0.3f, 0.3f, 0.14f), i % 3 == 0 ? dark : shell, 0.7f);
            }
            kit.At(new Vector3(-0.15f, 0.08f, 0.44f)).Box(new Vector3(0.1f, 0.14f, 0.06f), Rgb("#FFF0C0", 1.6f));
            kit.At(new Vector3(0.15f, 0.08f, 0.44f)).Box(new Vector3(0.1f, 0.14f, 0.06f), Rgb("#FFF0C0", 1.6f));
            for (int side = -1; side <= 1; side += 2)
                kit.At(new Vector3(side * 0.2f, -0.42f, 0.04f), new Vector3(20, 0, side * 14)).Crystal(0.09f, 0.1f, 0.24f, 4, dark);
            kit.At(Vector3.up * 0.34f).Lathe(new[] { new Vector2(0.225f, -0.03f), new Vector2(0.19f, 0.09f),
                new Vector2(0.13f, 0.15f) }, 8, dark, 0, Rgb("#DF9B58"));
            for (int side = -1; side <= 1; side += 2)
                kit.At(new Vector3(side * 0.34f, 0.1f, 0.06f), new Vector3(-32, 0, -side * 55))
                    .Crystal(0.091f, 0.22f, 0.03f, 4, shell, hot);
            kit.Spawn("Shell", model.Body, model.Material);
            model.Head = model.Pivot("Fuse", model.Body, new Vector3(0, 0.42f, 0));
            kit = new MeshKit(102);
            kit.At(Vector3.zero, new Vector3(0, 0, 12)).Lathe(new[] { new Vector2(0.09f, 0), new Vector2(0.05f, 0.14f), new Vector2(0.035f, 0.3f) }, 5, dark);
            kit.At(new Vector3(-0.06f, 0.32f, 0)).Rock(Vector3.one * 0.08f, hot, 0.1f, 5);
            kit.Spawn("Fuse", model.Head, model.Material);
            return model;
        }

        internal static CharacterModel Raven(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Raven", parent, source, definition.rim) { Height = 1 };
            Color feather = Rgb("#263866"), dark = Rgb("#0F1424"), eye = Rgb("#FFD75A", 1.6f), edge = Rgb("#5FB9EE", 0.35f);
            model.Body = model.Pivot("Body", model.Root, Vector3.up * 0.5f);
            var kit = new MeshKit(111);
            kit.At(Vector3.zero, new Vector3(90, 0, 0)).Crystal(0.24f, 0.62f, 0.72f, 6, feather, dark);
            kit.At(new Vector3(0, 0.12f, 0.5f)).Rock(new Vector3(0.19f, 0.17f, 0.22f), dark, 0.05f, 6);
            kit.At(new Vector3(0, 0.07f, 0.68f), new Vector3(96, 0, 0)).Crystal(0.07f, 0.34f, 0.05f, 4, Rgb("#C9A55A"));
            kit.At(new Vector3(-0.12f, 0.18f, 0.62f)).Box(new Vector3(0.05f, 0.07f, 0.09f), eye);
            kit.At(new Vector3(0.12f, 0.18f, 0.62f)).Box(new Vector3(0.05f, 0.07f, 0.09f), eye);
            for (int i = -1; i <= 1; i++) kit.At(new Vector3(i * 0.12f, 0, -0.62f), new Vector3(-94, i * 14, 0)).Crystal(0.09f, 0.55f, 0.1f, 4, feather, edge);
            kit.Spawn("Bird", model.Body, model.Material);
            model.LeftArm = Wing(model, -1, feather, dark, edge);
            model.RightArm = Wing(model, 1, feather, dark, edge);
            return model;
        }

        private static Transform Wing(CharacterModel model, int side, Color feather, Color dark, Color edge)
        {
            Transform wing = model.Pivot("Wing", model.Body, new Vector3(side * 0.16f, 0.08f, 0.05f));
            var kit = new MeshKit(112 + side);
            kit.At(new Vector3(side * 0.36f, 0, 0.04f), new Vector3(0, side * 8, 0)).Box(new Vector3(0.75f, 0.07f, 0.2f), dark, 0.8f);
            for (int i = 0; i < 5; i++)
                kit.At(new Vector3(side * (0.2f + i * 0.2f), 0, -0.05f), new Vector3(0, side * (-6 - i * 13) + 180, 0)).Blade(0.24f, 0.62f + i * 0.09f, 0.025f, feather, i > 2 ? edge : dark);
            for (int i = 0; i < 4; i++)
                kit.At(new Vector3(side * (0.14f + 0.18f * i), 0.052f, -0.04f),
                    new Vector3(2, side * (-8 - i * 14) + 180, 0))
                    .Blade(0.213f, 0.39f + 0.054f * i, 0.03f, Rgb("#394C83"), edge);
            kit.Spawn("Wing", wing, model.Material);
            return wing;
        }

        internal static CharacterModel Splitter(EnemyDefinition definition, Transform parent, Material source)
        {
            bool small = definition.kind == EnemyKind.Splitling;
            var model = new CharacterModel(definition.kind.ToString(), parent, source, definition.rim) { Height = 1.35f };
            Color jelly = Rgb("#299779", 0.1f), deep = Rgb("#0E3548"), glow = Rgb("#9CFF7A", 1.3f);
            model.Body = model.Pivot("Body", model.Root, Vector3.zero);
            var kit = new MeshKit(small ? 122 : 121);
            kit.Lathe(new[] { new Vector2(0.72f, 0.02f), new Vector2(0.8f, 0.22f), new Vector2(0.68f, 0.62f), new Vector2(0.42f, 0.98f), new Vector2(0.12f, 1.12f) }, 10, deep, 0.05f, jelly);
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * 360;
                kit.At(Quaternion.Euler(0, a, 0) * new Vector3(0, 0.16f + (i % 2) * 0.1f, 0.7f)).Rock(Vector3.one * (0.16f + (i % 3) * 0.05f), jelly, 0.08f, 6);
            }
            if (!small)
                for (int i = 0; i < 4; i++) kit.At(new Vector3((i - 1.5f) * 0.24f, 0.98f - Mathf.Abs(i - 1.5f) * 0.12f, -0.14f), new Vector3(-24, 0, (1.5f - i) * 20)).Crystal(0.09f, 0.42f, 0.08f, 4, deep, glow);
            kit.At(new Vector3(-0.2f, 0.56f, 0.62f), new Vector3(-16, -14, 0)).Rock(new Vector3(0.1f, 0.14f, 0.06f), glow, 0, 7);
            kit.At(new Vector3(0.2f, 0.56f, 0.62f), new Vector3(-16, 14, 0)).Rock(new Vector3(0.1f, 0.14f, 0.06f), glow, 0, 7);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72;
                kit.At(Quaternion.Euler(0, a, 0) * new Vector3(0, 0.8f, 0.54f),
                    new Vector3(38, a, 0)).Rock(new Vector3(0.105f, 0.05f, 0.06f), Rgb("#ACFFBF", 0.28f), 0, 5);
            }
            kit.Spawn("Jelly", model.Body, model.Material);
            model.Head = model.Pivot("Core", model.Body, new Vector3(0, 0.55f, 0.1f));
            new MeshKit(123).Crystal(0.15f, 0.22f, 0.22f, 5, glow).Spawn("Core", model.Head, model.Material);
            return model;
        }

        internal static CharacterModel Guard(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Guard", parent, source, definition.rim) { Height = 1.9f };
            Color plate = Rgb("#816039"), dark = Rgb("#241E1A"), glow = Rgb("#FFC75A", 1.1f);
            model.Body = model.Pivot("Body", model.Root, Vector3.up * 0.8f);
            var kit = new MeshKit(131);
            kit.Lathe(new[] { new Vector2(0.3f, -0.75f), new Vector2(0.4f, -0.4f), new Vector2(0.3f, -0.05f), new Vector2(0.5f, 0.36f), new Vector2(0.24f, 0.62f) }, 8, dark, 0.05f, plate);
            for (int side = -1; side <= 1; side += 2)
            {
                kit.At(new Vector3(side * 0.52f, 0.46f, -0.02f), new Vector3(0, 0, side * -18)).Rock(new Vector3(0.26f, 0.22f, 0.27f), plate, 0.07f, 7);
                kit.At(new Vector3(side * 0.56f, 0.64f, -0.02f), new Vector3(0, 0, side * -26)).Crystal(0.09f, 0.34f, 0.08f, 4, dark);
            }
            kit.At(new Vector3(0, 0.84f, 0.02f)).Rock(new Vector3(0.25f, 0.27f, 0.26f), plate, 0.05f, 7);
            kit.At(new Vector3(0, 0.84f, 0.25f)).Box(new Vector3(0.3f, 0.06f, 0.06f), glow);
            kit.At(new Vector3(0, 1.12f, -0.04f), new Vector3(-14, 0, 0)).Box(new Vector3(0.06f, 0.36f, 0.42f), dark, 0.5f);
            kit.At(new Vector3(0, 1.11f, 0), new Vector3(0, 90, 0)).Torus(0.257f, 0.075f, 12, Rgb("#BA4B52"), 0, 180);
            kit.Spawn("Armor", model.Body, model.Material);

            // 방패는 멀리서도 알아보게 몸보다 크게 만든다.
            model.LeftArm = model.Pivot("Shield", model.Body, new Vector3(0, 0, 0.58f));
            kit = new MeshKit(132) { Variation = 0.05f };
            kit.At(Vector3.zero).Box(new Vector3(1.24f, 1.36f, 0.14f), plate, 0.94f);
            kit.At(new Vector3(0, -0.76f, 0), new Vector3(0, 0, 45)).Box(new Vector3(0.62f, 0.62f, 0.12f), plate);
            kit.At(new Vector3(0, 0, 0.09f)).Box(new Vector3(0.12f, 1.24f, 0.05f), dark);
            kit.At(new Vector3(0, 0.12f, 0.09f)).Box(new Vector3(1.1f, 0.12f, 0.05f), dark);
            kit.At(new Vector3(0, 0.12f, 0.12f), new Vector3(0, 0, 45)).Box(new Vector3(0.32f, 0.32f, 0.07f), glow, 0.8f);
            for (int side = -1; side <= 1; side += 2) kit.At(new Vector3(side * 0.6f, 0, 0.04f)).Box(new Vector3(0.05f, 1.3f, 0.1f), Rgb("#FFC75A", 0.5f));
            kit.At(new Vector3(0, 0.12f, 0.15f)).Torus(0.329f, 0.034f, 12, Rgb("#F9C582", 0.08f));
            kit.At(new Vector3(0, 0.673f, 0)).Box(new Vector3(1.32f, 0.084f, 0.23f), Rgb("#EEC278", 0.15f));
            kit.Spawn("Shield", model.LeftArm, model.Material);
            return model;
        }

        internal static CharacterModel Hexer(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Hexer", parent, source, definition.rim) { Height = 1.8f };
            Color robe = Rgb("#61358F"), dark = Rgb("#1B0F28"), bone = Rgb("#D8CBB8"), glow = Rgb("#D07BFF", 1.4f);
            model.Body = model.Pivot("Body", model.Root, Vector3.up * 0.62f);
            var kit = new MeshKit(141);
            kit.Lathe(new[] { new Vector2(0.1f, -0.55f), new Vector2(0.46f, -0.32f), new Vector2(0.3f, 0.12f), new Vector2(0.22f, 0.5f), new Vector2(0.34f, 0.66f), new Vector2(0.14f, 0.8f) }, 7, dark, 0.09f, robe);
            kit.At(new Vector3(0, 0.96f, 0.04f)).Rock(new Vector3(0.21f, 0.24f, 0.22f), bone, 0.04f, 7);
            kit.At(new Vector3(-0.08f, 0.97f, 0.23f)).Box(new Vector3(0.08f, 0.1f, 0.05f), glow);
            kit.At(new Vector3(0.08f, 0.97f, 0.23f)).Box(new Vector3(0.08f, 0.1f, 0.05f), glow);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 3; i++)
                    kit.At(new Vector3(side * (0.18f + i * 0.13f), 1.1f + i * 0.13f, -0.04f), new Vector3(0, 0, side * (-48 + i * 22))).Crystal(0.05f, 0.26f, 0.06f, 4, bone, dark);
            kit.At(new Vector3(0, 1.16f, 0), new Vector3(4, 0, -7))
                .Lathe(new[] { new Vector2(0.48f, -0.04f), new Vector2(0.47f, 0), new Vector2(0.22f, 0.06f),
                    new Vector2(0.09f, 0.33f), new Vector2(0.02f, 0.43f) }, 9, dark, 0, robe);
            kit.At(new Vector3(0, 1.22f, 0), new Vector3(4, 0, -7))
                .Lathe(new[] { new Vector2(0.25f, 0), new Vector2(0.214f, 0.05f) }, 9, Rgb("#EBB462"));
            kit.Spawn("Robe", model.Body, model.Material);
            model.LeftArm = Orb(model, -1, glow);
            model.RightArm = Orb(model, 1, glow);
            model.Halo = model.Pivot("Halo", model.Body, new Vector3(0, 0.3f, 0));
            kit = new MeshKit(143);
            for (int i = 0; i < 6; i++)
                kit.At(Quaternion.Euler(0, i * 60, 0) * new Vector3(0, 0, 0.82f), new Vector3(0, i * 60, 0)).Box(new Vector3(0.16f, 0.24f, 0.03f), i % 2 == 0 ? Rgb("#D07BFF", 0.8f) : robe, 0.8f);
            kit.Spawn("Cards", model.Halo, model.Material, false);
            return model;
        }

        private static Transform Orb(CharacterModel model, int side, Color glow)
        {
            Transform arm = model.Pivot("Orb", model.Body, new Vector3(side * 0.48f, 0.2f, 0.25f));
            new MeshKit(145).Crystal(0.12f, 0.17f, 0.17f, 6, glow).Spawn("Orb", arm, model.Material);
            return arm;
        }

        internal static CharacterModel Obelisk(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Obelisk", parent, source, definition.rim) { Height = 2.5f };
            Color stone = Rgb("#473861"), dark = Rgb("#191622"), glow = Rgb("#FF6FB0", 1.3f);
            model.Body = model.Pivot("Body", model.Root, Vector3.zero);
            var kit = new MeshKit(151);
            kit.At(new Vector3(0, 0.12f, 0)).Box(new Vector3(1.25f, 0.28f, 1.25f), dark, 0.85f);
            kit.At(new Vector3(0, 1.05f, 0)).Box(new Vector3(0.78f, 1.7f, 0.78f), stone, 0.66f);
            for (int i = 0; i < 4; i++)
            {
                Quaternion turn = Quaternion.Euler(0, i * 90, 0);
                kit.At(turn * new Vector3(0, 0.95f, 0.34f), new Vector3(-4, i * 90, 0)).Box(new Vector3(0.09f, 1.15f, 0.05f), glow);
                kit.At(turn * new Vector3(0.5f, 0.3f, 0.5f), new Vector3(10, i * 90 + 45, 0)).Crystal(0.13f, 0.62f, 0.1f, 4, dark, stone);
            }
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90 + 45;
                kit.At(Quaternion.Euler(0, angle, 0) * new Vector3(0, 1.55f, 0.42f), new Vector3(22, angle, 0))
                    .Crystal(0.14f, 0.72f, 0.46f, 4, stone, Rgb("#A85C89"));
            }
            kit.Spawn("Stone", model.Body, model.Material);
            model.Head = model.Pivot("Eye", model.Root, new Vector3(0, 2.25f, 0));
            new MeshKit(152).Crystal(0.26f, 0.42f, 0.34f, 4, glow).Spawn("Eye", model.Head, model.Material);
            model.Halo = model.Pivot("Halo", model.Head, Vector3.zero);
            kit = new MeshKit(153);
            for (int i = 0; i < 4; i++) kit.At(Quaternion.Euler(0, i * 90, 0) * new Vector3(0, 0, 0.55f), new Vector3(0, i * 90, 0)).Box(new Vector3(0.34f, 0.12f, 0.08f), stone, 0.7f);
            kit.Spawn("Ring", model.Halo, model.Material, false);
            return model;
        }

        /// <summary>둘째 섬의 보스. 유리 모래로 된 거인.</summary>
        internal static CharacterModel Colossus(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Colossus", parent, source, definition.rim) { Height = 3.2f };
            Color stone = Rgb("#8A6F4E"), dark = Rgb("#33261F"), glass = Rgb("#FFD98A", 0.9f), core = Rgb("#FF9A3C", 1.5f);
            model.Body = model.Pivot("Body", model.Root, Vector3.up * 0.38f);
            var kit = new MeshKit(161);
            kit.At(new Vector3(0, 0.45f, 0)).Rock(new Vector3(0.62f, 0.5f, 0.55f), dark, 0.12f, 8);
            kit.At(new Vector3(0, 1.35f, 0)).Rock(new Vector3(1.05f, 0.82f, 0.8f), stone, 0.12f, 9);
            for (int side = -1; side <= 1; side += 2)
            {
                kit.At(new Vector3(side * 0.42f, -0.1f, 0.05f)).Box(new Vector3(0.46f, 0.56f, 0.6f), stone, 0.8f);
                kit.At(new Vector3(side * 0.92f, 1.86f, -0.05f)).Rock(new Vector3(0.46f, 0.36f, 0.44f), dark, 0.12f, 7);
                for (int i = 0; i < 3; i++) kit.At(new Vector3(side * (0.7f + i * 0.2f), 2, -0.2f - i * 0.05f), new Vector3(-16, 0, -side * (14 + i * 20))).Crystal(0.14f, 0.85f - i * 0.16f, 0.2f, 5, stone, glass);
            }
            kit.At(new Vector3(0, 1.32f, 0.74f), new Vector3(0, 45, 0)).Crystal(0.24f, 0.4f, 0.4f, 4, core);
            for (int i = 0; i < 4; i++) kit.At(new Vector3((i - 1.5f) * 0.36f, 1.36f + (i % 2) * 0.24f, 0.68f), new Vector3(0, 0, (i - 1.5f) * -34)).Box(new Vector3(0.05f, 0.42f, 0.08f), core);
            for (int side = -1; side <= 1; side += 2)
            {
                var shoulder = new Vector3(side * 0.83f, 1.65f, 0);
                kit.At(shoulder, new Vector3(0, 0, -18 * side))
                    .Lathe(new[] { new Vector2(0.45f, -0.21f), new Vector2(0.52f, -0.05f), new Vector2(0.38f, 0.26f) }, 8, dark, 0, stone);
                kit.At(shoulder + Vector3.up * 0.2f, new Vector3(-19, 0, side * -29))
                    .Crystal(0.22f, 0.57f, 0.13f, 5, stone, glass);
            }
            kit.Spawn("Torso", model.Body, model.Material);

            model.Head = model.Pivot("Head", model.Body, new Vector3(0, 2.1f, 0.3f));
            kit = new MeshKit(162);
            kit.Rock(new Vector3(0.36f, 0.3f, 0.36f), stone, 0.08f, 7);
            kit.At(new Vector3(0, 0.02f, 0.32f)).Box(new Vector3(0.42f, 0.09f, 0.09f), core);
            kit.At(new Vector3(0, 0.26f, -0.04f), new Vector3(-22, 0, 0)).Crystal(0.14f, 0.55f, 0.1f, 5, glass);
            kit.Spawn("Head", model.Head, model.Material);

            model.Halo = model.Pivot("Halo", model.Body, new Vector3(0, 1.5f, -0.75f));
            kit = new MeshKit(163);
            for (int i = 0; i < 7; i++) kit.At(Quaternion.Euler(0, 0, i * 360f / 7) * Vector3.up * 1.05f, new Vector3(0, 0, i * 360f / 7)).Crystal(0.12f, 0.6f, 0.2f, 5, stone, glass);
            kit.Spawn("Shards", model.Halo, model.Material, false);

            model.LeftArm = StoneFist(model, -1, stone, dark, core);
            model.RightArm = StoneFist(model, 1, stone, dark, core);
            model.Weapon = model.Pivot("Hammer", model.RightArm, Vector3.zero);
            kit = new MeshKit(166);
            kit.At(new Vector3(0, 0, 0.35f), new Vector3(90, 0, 0)).Lathe(new[] { new Vector2(0.08f, -0.9f), new Vector2(0.1f, 1.1f) }, 6, dark);
            kit.At(new Vector3(0, 0, 1.5f)).Box(new Vector3(0.75f, 1.1f, 0.7f), stone, 0.86f);
            kit.At(new Vector3(0, 0, 1.5f)).Box(new Vector3(0.8f, 0.16f, 0.76f), core);
            kit.At(new Vector3(0, 0.5f, 1.5f)).Crystal(0.26f, 0.6f, 0.1f, 5, glass);
            kit.Spawn("Hammer", model.Weapon, model.Material);
            return model;
        }

        private static Transform StoneFist(CharacterModel model, int side, Color stone, Color dark, Color core)
        {
            Transform arm = model.Pivot("Arm", model.Body, new Vector3(side * 0.98f, 1.3f, 0.32f));
            var kit = new MeshKit(164 + side);
            kit.Rock(new Vector3(0.34f, 0.32f, 0.36f), stone, 0.1f, 7);
            kit.At(new Vector3(0, 0.22f, -0.16f), new Vector3(-30, 0, 0)).Box(new Vector3(0.3f, 0.5f, 0.3f), dark, 0.8f);
            kit.At(new Vector3(0, 0, 0.3f)).Box(new Vector3(0.4f, 0.1f, 0.12f), core);
            kit.Spawn("Fist", arm, model.Material);
            return arm;
        }

        /// <summary>넷째 섬의 보스. 머리 대신 종을 이고 있다.</summary>
        internal static CharacterModel Bellkeeper(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Bellkeeper", parent, source, definition.rim) { Height = 3.3f };
            Color robe = Rgb("#3C2F66"), dark = Rgb("#140F26"), bronze = Rgb("#B98A4A", 0.05f), glow = Rgb("#C79BFF", 1.5f);
            model.Body = model.Pivot("Body", model.Root, Vector3.up * 0.35f);
            var kit = new MeshKit(171);
            kit.Lathe(new[] { new Vector2(0.2f, -0.15f), new Vector2(0.78f, 0.12f), new Vector2(0.5f, 0.8f), new Vector2(0.32f, 1.35f), new Vector2(0.52f, 1.72f), new Vector2(0.2f, 1.94f) }, 10, dark, 0.06f, robe);
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * 360;
                kit.At(Quaternion.Euler(0, a, 0) * new Vector3(0, 0.12f, 0.7f), new Vector3(172, a, 0)).Crystal(0.12f, 0.62f + (i % 2) * 0.24f, 0.2f, 4, robe, glow * 0.6f);
            }
            for (int i = 0; i < 5; i++) kit.At(new Vector3(0, 0.55f + i * 0.24f, 0.5f - i * 0.05f)).Box(new Vector3(0.1f, 0.1f, 0.06f), glow);
            kit.Spawn("Robe", model.Body, model.Material);

            model.Head = model.Pivot("Bell", model.Body, new Vector3(0, 2.02f, 0.04f));
            kit = new MeshKit(172) { Variation = 0.04f };
            kit.Lathe(new[] { new Vector2(0.62f, -0.12f), new Vector2(0.5f, 0.05f), new Vector2(0.38f, 0.45f), new Vector2(0.3f, 0.74f), new Vector2(0.08f, 0.9f) }, 12, bronze);
            kit.Lathe(new[] { new Vector2(0.53f, 0), new Vector2(0.52f, 0.05f) }, 12, glow);
            kit.At(new Vector3(0, -0.16f, 0)).Rock(Vector3.one * 0.17f, glow, 0, 7);
            kit.At(new Vector3(-0.15f, 0.3f, 0.41f), new Vector3(-14, 0, -12)).Box(new Vector3(0.08f, 0.24f, 0.06f), glow);
            kit.At(new Vector3(0.15f, 0.3f, 0.41f), new Vector3(-14, 0, 12)).Box(new Vector3(0.08f, 0.24f, 0.06f), glow);
            kit.At(new Vector3(0, 0.98f, 0)).Torus(0.15f, 0.045f, 10, bronze);
            kit.At(new Vector3(0, 0.34f, 0)).Torus(0.195f, 0.042f, 16, bronze);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45;
                kit.At(Quaternion.Euler(0, a, 0) * new Vector3(0, -0.18f, 0.415f), new Vector3(0, a, 0))
                    .Crystal(0.058f, 0.18f, 0.16f, 4, bronze, glow);
            }
            kit.Spawn("Bell", model.Head, model.Material);

            model.Halo = model.Pivot("Halo", model.Body, new Vector3(0, 2.2f, -0.45f));
            kit = new MeshKit(173);
            kit.Torus(1.15f, 0.05f, 32, glow, 20, 340);
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = Quaternion.Euler(0, 0, 30 + i * 60) * Vector3.up * 1.15f;
                kit.At(p + Vector3.down * 0.3f).Lathe(new[] { new Vector2(0.16f, 0), new Vector2(0.11f, 0.12f), new Vector2(0.05f, 0.26f) }, 7, bronze);
            }
            kit.Spawn("Chimes", model.Halo, model.Material, false);

            model.LeftArm = Hand(model, -1, bronze, dark);
            model.RightArm = Hand(model, 1, bronze, dark);
            model.Weapon = model.Pivot("Staff", model.RightArm, new Vector3(0.05f, -0.1f, 0.1f));
            kit = new MeshKit(176) { Variation = 0.03f };
            kit.At(Vector3.zero, new Vector3(90, 0, 0)).Lathe(new[] { new Vector2(0.045f, -1.4f), new Vector2(0.055f, 1.5f) }, 6, dark);
            kit.At(new Vector3(0, 0, 1.7f), new Vector3(90, 0, 0)).Torus(0.36f, 0.05f, 16, bronze);
            kit.At(new Vector3(0, 0, 1.7f)).Crystal(0.14f, 0.2f, 0.2f, 6, glow);
            kit.Spawn("Staff", model.Weapon, model.Material);
            return model;
        }

        private static Transform Hand(CharacterModel model, int side, Color bronze, Color dark)
        {
            Transform arm = model.Pivot("Arm", model.Body, new Vector3(side * 0.98f, 1.3f, 0.32f));
            var kit = new MeshKit(174 + side);
            kit.Rock(new Vector3(0.18f, 0.16f, 0.2f), bronze, 0.05f, 6);
            for (int i = 0; i < 4; i++) kit.At(new Vector3((i - 1.5f) * 0.08f, 0, 0.14f), new Vector3(80, (i - 1.5f) * 12, 0)).Crystal(0.045f, 0.32f, 0.04f, 4, dark, bronze);
            kit.At(new Vector3(0, 0.05f, -0.2f), new Vector3(-70, 0, 0)).Lathe(new[] { new Vector2(0.16f, 0), new Vector2(0.26f, 0.35f) }, 7, dark);
            kit.Spawn("Hand", arm, model.Material);
            return arm;
        }
    }
}
