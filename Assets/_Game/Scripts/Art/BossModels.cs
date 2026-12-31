using UnityEngine;

namespace Dawn
{
    /// <summary>첫째, 셋째, 다섯째 섬의 보스 모형. 숫자는 모양 좌표다.</summary>
    internal static class BossModels
    {
        private static Color Rgb(string hex, float glow = 0) => ModelFactory.Rgb(hex, glow);

        private static Vector3 Around(float angle, float y, float r) => Quaternion.Euler(0, angle, 0) * new Vector3(0, y, r);

        /// <summary>가시 정원사. 뿌리와 이끼가 뒤엉킨 몸에 나뭇가지 뿔이 났고 큰 낫을 든다.</summary>
        internal static CharacterModel Gardener(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Gardener", parent, source, definition.rim) { Height = 3.1f };
            Color bark = Rgb("#4A3B2E"), dark = Rgb("#1A1D1A"), moss = Rgb("#3F7A4E"), leaf = Rgb("#74B45C"), glow = Rgb("#6FFFD2", 1.4f), thorn = Rgb("#D9E0B0");
            model.Body = model.Pivot("Body", model.Root, Vector3.up * 0.35f);
            var kit = new MeshKit(201);
            kit.Lathe(new[] { new Vector2(0.3f, -0.2f), new Vector2(0.86f, 0.06f), new Vector2(0.5f, 0.62f), new Vector2(0.4f, 1.1f), new Vector2(0.68f, 1.6f), new Vector2(0.3f, 1.92f) }, 9, dark, 0.1f, bark);
            for (int i = 0; i < 9; i++)
                kit.At(Around(i * 40, 0.12f, 0.72f), new Vector3(150 + i % 3 * 12, i * 40, 0)).Crystal(0.15f, 0.72f + i % 2 * 0.26f, 0.3f, 5, bark, dark);
            for (int i = 0; i < 12; i++)
                kit.At(Around(i * 30 + 12, 1.62f - i % 2 * 0.2f, 0.52f), new Vector3(118 + i % 3 * 10, i * 30 + 12, 0)).Blade(0.3f, 0.74f, 0.05f, moss, i % 3 == 0 ? leaf : moss);
            for (int side = -1; side <= 1; side += 2)
            {
                kit.At(new Vector3(side * 0.74f, 1.74f, 0)).Rock(new Vector3(0.38f, 0.27f, 0.38f), moss, 0.14f, 8);
                for (int i = 0; i < 4; i++)
                    kit.At(new Vector3(side * (0.6f + i * 0.13f), 1.9f, -0.12f + i % 2 * 0.2f), new Vector3(0, 0, -side * (8 + i * 17))).Crystal(0.06f, 0.42f - i * 0.05f, 0.08f, 4, thorn, bark);
            }
            for (int i = 0; i < 5; i++)
                kit.At(new Vector3((i % 2 - 0.5f) * 0.22f, 0.5f + i * 0.24f, 0.46f + (i == 4 ? 0.1f : 0)), new Vector3(0, 0, i % 2 * 60 - 30)).Box(new Vector3(0.06f, 0.3f, 0.08f), glow);
            kit.Spawn("Trunk", model.Body, model.Material);

            model.Head = model.Pivot("Head", model.Body, new Vector3(0, 2.06f, 0.14f));
            kit = new MeshKit(202);
            kit.Rock(new Vector3(0.32f, 0.36f, 0.32f), bark, 0.09f, 7);
            kit.At(new Vector3(0, 0.02f, 0.27f), new Vector3(8, 0, 0)).Crystal(0.24f, 0.24f, 0.42f, 5, thorn, bark);
            for (int side = -1; side <= 1; side += 2)
            {
                kit.At(new Vector3(side * 0.12f, 0.06f, 0.44f), new Vector3(0, 0, side * 24)).Box(new Vector3(0.12f, 0.06f, 0.08f), glow);
                kit.At(new Vector3(side * 0.18f, 0.24f, -0.02f), new Vector3(-12, 0, -side * 34)).Crystal(0.09f, 0.95f, 0.1f, 5, bark, thorn);
                kit.At(new Vector3(side * 0.42f, 0.6f, -0.08f), new Vector3(10, 0, side * 12)).Crystal(0.055f, 0.56f, 0.06f, 4, bark, thorn);
                kit.At(new Vector3(side * 0.52f, 0.74f, -0.1f), new Vector3(-24, 0, -side * 74)).Crystal(0.05f, 0.46f, 0.06f, 4, bark, thorn);
                kit.At(new Vector3(side * 0.62f, 1, -0.16f)).Rock(new Vector3(0.12f, 0.1f, 0.12f), leaf, 0.2f, 6);
            }
            kit.Spawn("Head", model.Head, model.Material);

            model.Halo = model.Pivot("Halo", model.Body, new Vector3(0, 1.8f, -0.58f));
            kit = new MeshKit(203);
            kit.Torus(1.08f, 0.055f, 36, bark);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36;
                kit.At(Quaternion.Euler(0, 0, a) * Vector3.up * 1.12f, new Vector3(0, 0, a + (i % 2 == 0 ? 16 : -16))).Blade(0.24f, i % 2 == 0 ? 0.56f : 0.36f, 0.05f, moss, leaf);
                if (i % 2 == 0) kit.At(Quaternion.Euler(0, 0, a + 18) * Vector3.up * 1.08f).Rock(Vector3.one * 0.1f, glow, 0.05f, 6);
            }
            kit.Spawn("Wreath", model.Halo, model.Material, false);

            model.LeftArm = Claw(model, -1, bark, thorn, 204);
            model.RightArm = Claw(model, 1, bark, thorn, 205);
            model.Weapon = model.Pivot("Scythe", model.RightArm, new Vector3(0.05f, -0.1f, 0.1f));
            kit = new MeshKit(206) { Variation = 0.03f };
            kit.At(Vector3.zero, new Vector3(90, 0, 0)).Lathe(new[] { new Vector2(0.05f, -1.35f), new Vector2(0.07f, 0.2f), new Vector2(0.055f, 1.5f) }, 6, bark);
            for (int i = 0; i < 5; i++)
                kit.At(new Vector3(0, -0.08f - i * 0.27f, 1.52f - i * i * 0.045f), new Vector3(90 + i * 13, 0, 0)).Blade(0.34f - i * 0.04f, 0.46f, 0.07f, Rgb("#7E8A74"), i % 2 == 0 ? Rgb("#6FFFD2", 0.35f) : thorn);
            kit.At(new Vector3(0, 0.06f, 1.5f)).Rock(new Vector3(0.17f, 0.15f, 0.17f), moss, 0.12f, 7);
            kit.Spawn("Scythe", model.Weapon, model.Material);
            return model;
        }

        /// <summary>호수의 마녀. 얼음 치마와 고드름 왕관, 등 뒤에 큰 눈꽃이 돈다.</summary>
        internal static CharacterModel FrostWitch(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("FrostWitch", parent, source, definition.rim) { Height = 3.2f };
            Color robe = Rgb("#274B78"), dark = Rgb("#0F1C36"), ice = Rgb("#4C86B4"), pale = Rgb("#93BED6"), glow = Rgb("#6FD6FF", 0.9f);
            model.Body = model.Pivot("Body", model.Root, Vector3.up * 0.35f);
            var kit = new MeshKit(211);
            kit.Lathe(new[] { new Vector2(0.16f, -0.18f), new Vector2(0.92f, 0.02f), new Vector2(0.62f, 0.5f), new Vector2(0.34f, 1.1f), new Vector2(0.46f, 1.62f), new Vector2(0.18f, 1.94f) }, 10, dark, 0.05f, robe);
            for (int i = 0; i < 11; i++)
                kit.At(Around(i * 360f / 11, 0.34f, 0.66f), new Vector3(162, i * 360f / 11, 0)).Crystal(0.17f, 0.74f + i % 2 * 0.24f, 0.3f, 5, ice, i % 2 == 0 ? pale : robe);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 4; i++)
                    kit.At(new Vector3(side * (0.44f + i * 0.13f), 1.7f - i * 0.03f, -0.08f), new Vector3(-10, 0, -side * (18 + i * 21))).Crystal(0.12f - i * 0.012f, 0.86f - i * 0.15f, 0.14f, 5, ice, pale);
            kit.At(new Vector3(0, 1.46f, 0.38f), new Vector3(0, 45, 0)).Crystal(0.12f, 0.26f, 0.32f, 4, glow);
            for (int i = 0; i < 4; i++) kit.At(new Vector3(0, 1.08f - i * 0.2f, 0.34f + i * 0.08f), new Vector3(0, 0, 45)).Box(new Vector3(0.1f, 0.1f, 0.05f), glow);
            kit.Spawn("Gown", model.Body, model.Material);

            model.Head = model.Pivot("Head", model.Body, new Vector3(0, 2.14f, 0.05f));
            kit = new MeshKit(212);
            kit.Rock(new Vector3(0.25f, 0.32f, 0.26f), pale, 0.03f, 8);
            for (int i = 0; i < 7; i++)
                kit.At(Around(180 + (i - 3) * 30, 0.12f, 0.2f), new Vector3(162, 180 + (i - 3) * 30, 0)).Crystal(0.1f, 0.8f - Mathf.Abs(i - 3) * 0.1f, 0.12f, 4, robe, ice);
            for (int side = -1; side <= 1; side += 2)
                kit.At(new Vector3(side * 0.1f, 0.02f, 0.23f), new Vector3(0, 0, side * 16)).Box(new Vector3(0.12f, 0.055f, 0.06f), glow);
            for (int i = 0; i < 7; i++)
                kit.At(new Vector3((i - 3) * 0.095f, 0.24f, 0.06f - Mathf.Abs(i - 3) * 0.03f), new Vector3(-8, 0, (3 - i) * 13)).Crystal(0.055f, 0.7f - Mathf.Abs(i - 3) * 0.13f, 0.06f, 5, ice, glow);
            kit.Spawn("Crown", model.Head, model.Material);

            model.Halo = model.Pivot("Halo", model.Body, new Vector3(0, 1.95f, -0.52f));
            kit = new MeshKit(213) { Variation = 0.03f };
            kit.Torus(0.42f, 0.03f, 6, glow);
            for (int i = 0; i < 6; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 0, i * 60);
                kit.At(turn * Vector3.up * 0.72f, new Vector3(0, 0, i * 60)).Crystal(0.075f, 0.72f, 0.5f, 4, ice, glow);
                for (int side = -1; side <= 1; side += 2)
                {
                    kit.At(turn * new Vector3(0, 0.86f, 0), new Vector3(0, 0, i * 60 - side * 58)).Crystal(0.05f, 0.4f, 0.04f, 4, ice, pale);
                    kit.At(turn * new Vector3(0, 0.58f, 0), new Vector3(0, 0, i * 60 - side * 58)).Crystal(0.04f, 0.26f, 0.04f, 4, ice, pale);
                }
            }
            kit.Spawn("Snowflake", model.Halo, model.Material, false);

            model.LeftArm = Claw(model, -1, pale, glow, 214);
            model.RightArm = Claw(model, 1, pale, glow, 215);
            model.Weapon = model.Pivot("Staff", model.RightArm, new Vector3(0.05f, -0.1f, 0.1f));
            kit = new MeshKit(216) { Variation = 0.03f };
            kit.At(Vector3.zero, new Vector3(90, 0, 0)).Lathe(new[] { new Vector2(0.04f, -1.35f), new Vector2(0.055f, 1.4f) }, 6, dark);
            kit.At(new Vector3(0, 0, 1.62f), new Vector3(90, 0, 0)).Crystal(0.17f, 0.56f, 0.3f, 6, glow, pale);
            for (int i = 0; i < 4; i++)
                kit.At(new Vector3(0, 0, 1.36f) + Quaternion.Euler(0, 0, i * 90) * Vector3.up * 0.16f, Quaternion.LookRotation(Quaternion.Euler(0, 0, i * 90) * Vector3.up * 0.6f + Vector3.forward).eulerAngles + new Vector3(90, 0, 0)).Crystal(0.07f, 0.52f, 0.08f, 4, ice, pale);
            kit.Spawn("Staff", model.Weapon, model.Material);
            return model;
        }

        /// <summary>길 잃은 등불. 두건 속이 비어 있고 등불 장대를 든다. 둘레에 작은 등불이 떠다닌다.</summary>
        internal static CharacterModel Lantern(EnemyDefinition definition, Transform parent, Material source)
        {
            var model = new CharacterModel("Lantern", parent, source, definition.rim) { Height = 3.3f };
            Color cloak = Rgb("#26453F"), dark = Rgb("#0B1514"), trim = Rgb("#8A6A3C"), flame = Rgb("#B8FF7A", 1.5f), iron = Rgb("#2E2A26");
            model.Body = model.Pivot("Body", model.Root, Vector3.up * 0.35f);
            var kit = new MeshKit(221);
            kit.Lathe(new[] { new Vector2(0.12f, -0.1f), new Vector2(0.7f, 0.1f), new Vector2(0.56f, 0.7f), new Vector2(0.46f, 1.3f), new Vector2(0.7f, 1.66f), new Vector2(0.3f, 2) }, 9, dark, 0.08f, cloak);
            for (int i = 0; i < 10; i++)
                kit.At(Around(i * 36, 0.3f, 0.6f), new Vector3(170 + i % 2 * 8, i * 36, i % 3 * 8 - 8)).Blade(0.36f, 0.72f + i % 3 * 0.18f, 0.05f, cloak, i % 2 == 0 ? dark : trim);
            kit.At(new Vector3(0, 1.72f, 0)).Lathe(new[] { new Vector2(0.76f, -0.12f), new Vector2(0.6f, 0.1f), new Vector2(0.36f, 0.26f) }, 9, cloak, 0.06f, trim);
            kit.At(new Vector3(0, 0.95f, 0.5f)).Box(new Vector3(0.34f, 0.44f, 0.12f), iron, 0.86f);
            kit.At(new Vector3(0, 0.95f, 0.55f)).Box(new Vector3(0.2f, 0.28f, 0.08f), flame, 0.8f);
            for (int side = -1; side <= 1; side += 2)
                kit.At(new Vector3(side * 0.13f, 1.38f, 0.5f), new Vector3(0, 0, side * 14)).Box(new Vector3(0.05f, 0.5f, 0.05f), trim);
            kit.Spawn("Cloak", model.Body, model.Material);

            model.Head = model.Pivot("Head", model.Body, new Vector3(0, 2.1f, 0.08f));
            kit = new MeshKit(222);
            kit.At(new Vector3(0, 0, -0.06f)).Lathe(new[] { new Vector2(0.4f, -0.22f), new Vector2(0.44f, 0.08f), new Vector2(0.28f, 0.42f), new Vector2(0.06f, 0.86f) }, 8, cloak, 0.05f, trim);
            kit.At(new Vector3(0, 0.02f, 0.25f)).Rock(new Vector3(0.27f, 0.29f, 0.16f), dark, 0.02f, 7);
            for (int side = -1; side <= 1; side += 2)
                kit.At(new Vector3(side * 0.11f, 0.05f, 0.41f), new Vector3(0, 0, side * 30)).Crystal(0.055f, 0.1f, 0.07f, 4, flame);
            kit.At(new Vector3(0, 0.82f, -0.16f), new Vector3(-58, 0, 0)).Crystal(0.09f, 0.52f, 0.1f, 5, cloak, dark);
            kit.Spawn("Hood", model.Head, model.Material);

            model.Halo = model.Pivot("Halo", model.Body, new Vector3(0, 1.75f, -0.5f));
            kit = new MeshKit(223);
            kit.Torus(1.2f, 0.028f, 40, trim);
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = Quaternion.Euler(0, 0, i * 60) * Vector3.up * 1.2f;
                kit.At(p).Box(new Vector3(0.2f, 0.26f, 0.2f), iron, 0.8f);
                kit.At(p).Rock(new Vector3(0.12f, 0.17f, 0.15f), flame, 0.04f, 6);
                kit.At(p + Vector3.up * 0.18f).Crystal(0.15f, 0.12f, 0.02f, 4, trim);
            }
            kit.Spawn("Lamps", model.Halo, model.Material, false);

            model.LeftArm = Claw(model, -1, iron, trim, 224);
            model.RightArm = Claw(model, 1, iron, trim, 225);
            model.Weapon = model.Pivot("Pole", model.RightArm, new Vector3(0.05f, -0.1f, 0.1f));
            kit = new MeshKit(226) { Variation = 0.03f };
            kit.At(Vector3.zero, new Vector3(90, 0, 0)).Lathe(new[] { new Vector2(0.05f, -1.35f), new Vector2(0.06f, 1.5f) }, 6, iron);
            kit.At(new Vector3(0, -0.16f, 1.5f), new Vector3(0, 90, 0)).Torus(0.2f, 0.035f, 14, trim, 0, 210);
            kit.At(new Vector3(0, -0.36f, 1.62f)).Box(new Vector3(0.4f, 0.08f, 0.4f), iron);
            kit.At(new Vector3(0, -0.6f, 1.62f)).Rock(new Vector3(0.17f, 0.22f, 0.17f), flame, 0.04f, 7);
            for (int i = 0; i < 4; i++) kit.At(new Vector3(0, -0.6f, 1.62f) + Around(45 + i * 90, 0, 0.23f)).Box(new Vector3(0.045f, 0.46f, 0.045f), iron);
            kit.At(new Vector3(0, -0.86f, 1.62f)).Box(new Vector3(0.44f, 0.08f, 0.44f), iron);
            kit.At(new Vector3(0, 0, 1.5f), new Vector3(90, 0, 0)).Crystal(0.1f, 0.5f, 0.06f, 4, trim, flame);
            kit.Spawn("Pole", model.Weapon, model.Material);
            return model;
        }

        private static Transform Claw(CharacterModel model, int side, Color palm, Color tip, int seed)
        {
            Transform arm = model.Pivot("Arm", model.Body, new Vector3(side * 0.98f, 1.3f, 0.32f));
            var kit = new MeshKit(seed);
            kit.Rock(new Vector3(0.18f, 0.16f, 0.21f), palm, 0.07f, 6);
            for (int i = 0; i < 4; i++) kit.At(new Vector3((i - 1.5f) * 0.085f, 0, 0.15f), new Vector3(79, (i - 1.5f) * 13, 0)).Crystal(0.045f, 0.38f, 0.05f, 4, palm, tip);
            kit.At(new Vector3(0, 0.05f, -0.18f), new Vector3(-68, 0, 0)).Lathe(new[] { new Vector2(0.14f, 0), new Vector2(0.23f, 0.34f) }, 7, palm);
            kit.Spawn("Claw", arm, model.Material);
            return arm;
        }
    }
}
