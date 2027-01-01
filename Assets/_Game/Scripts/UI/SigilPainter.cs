using UnityEngine;

namespace Dawn
{
    /// <summary>그림 파일에 칸이 없는 능력의 임시 아이콘. 능력 색으로 간단한 무늬를 그린다.</summary>
    public static class SigilPainter
    {
        private const int Size = 192;
        private static readonly Color Night = new Color(0.031f, 0.063f, 0.145f);

        public static Sprite Paint(UpgradeKind kind, Color color)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var p = new Vector2((x + 0.5f) / Size * 2 - 1, (y + 0.5f) / Size * 2 - 1);
                    float d = Shape(kind, p);
                    float glow = Mathf.Exp(Mathf.Min(0, d) * 7) * 0.55f;
                    Color ground = Color.Lerp(Night, color, glow * Mathf.Clamp01(1.25f - p.magnitude));
                    Color body = Color.Lerp(color, Color.white, Mathf.Clamp01(d * 9 + 0.25f + p.y * 0.3f));
                    pixels[y * Size + x] = Color.Lerp(ground, body, Mathf.Clamp01(d * Size * 0.5f + 0.5f));
                    pixels[y * Size + x].a = 1;
                }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect);
        }

        private static float Line(Vector2 p, float ax, float ay, float bx, float by, float width)
        {
            Vector2 pa = p - new Vector2(ax, ay), ba = new Vector2(bx - ax, by - ay);
            return width - (pa - ba * Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba))).magnitude;
        }

        private static float Dot(Vector2 p, float x, float y, float r) => r - (p - new Vector2(x, y)).magnitude;
        private static float Ring(Vector2 p, float x, float y, float r, float w) => w - Mathf.Abs((p - new Vector2(x, y)).magnitude - r);

        private static float Star(Vector2 p, float x, float y, float r)
        {
            p = new Vector2(Mathf.Abs(p.x - x), Mathf.Abs(p.y - y)) / r;
            return r * 0.5f * (1 - Mathf.Sqrt(p.x) - Mathf.Sqrt(p.y));
        }

        private static float Flame(Vector2 p, float x, float y, float r)
        {
            p -= new Vector2(x, y);
            return Mathf.Max(r - p.magnitude, p.y > 0 ? r * 0.98f * (1 - p.y / (r * 2.5f)) - Mathf.Abs(p.x) : -1);
        }

        private static float Moon(Vector2 p, float x, float y, float r)
        {
            p = (p - new Vector2(x, y)) / r;
            return r * Mathf.Min(1 - p.magnitude, (p - new Vector2(-0.42f, 0.22f)).magnitude - 0.86f);
        }

        private static float Sword(Vector2 p, float x, float y, float s, float degrees)
        {
            float c = Mathf.Cos(degrees * Mathf.Deg2Rad), n = Mathf.Sin(degrees * Mathf.Deg2Rad);
            p -= new Vector2(x, y);
            p = new Vector2(p.x * c + p.y * n, p.y * c - p.x * n) / s;
            return s * Mathf.Max(Mathf.Min(0.11f - Mathf.Abs(p.x) - Mathf.Max(0, p.y - 0.5f) * 0.36f, Mathf.Min(p.y + 0.35f, 0.82f - p.y)), Line(p, -0.26f, -0.38f, 0.26f, -0.38f, 0.055f), Line(p, 0, -0.38f, 0, -0.72f, 0.05f));
        }

        private static float Rays(Vector2 p, float x, float y, float inner, float outer, int count, float width)
        {
            float best = -1;
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2 / count;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                best = Mathf.Max(best, Line(p, x + c * inner, y + s * inner, x + c * outer, y + s * outer, width));
            }
            return best;
        }

        private static float Shape(UpgradeKind kind, Vector2 p)
        {
            switch (kind)
            {
                case UpgradeKind.Ray: return Mathf.Max(Line(p, -0.5f, -0.5f, 0.72f, 0.72f, 0.13f), Dot(p, -0.5f, -0.5f, 0.27f), Rays(p, -0.5f, -0.5f, 0.35f, 0.46f, 8, 0.035f));
                case UpgradeKind.Whirl: return Mathf.Max(Sword(p, 0, 0, 0.8f, -45), p.x + p.y * 0.4f > 0.12f || p.x + p.y * 0.4f < -0.12f ? Mathf.Max(Ring(p, 0, 0, 0.76f, 0.05f), Ring(p, 0, 0, 0.56f, 0.03f)) : -1);
                case UpgradeKind.Mark: return Mathf.Max(Star(p, 0, 0, 0.6f), Ring(p, 0, 0, 0.68f, 0.04f), Rays(p, 0, 0, 0.68f, 0.84f, 4, 0.04f));
                case UpgradeKind.Reflect: return Mathf.Max(Sword(p, 0.28f, 0, 0.95f, 0), Line(p, -0.8f, 0.55f, 0.1f, 0.05f, 0.055f), Line(p, 0.1f, 0.05f, -0.75f, -0.5f, 0.055f), Dot(p, -0.75f, -0.5f, 0.14f));
                case UpgradeKind.Counter: return Mathf.Max(Moon(p, 0, 0, 0.5f), Rays(p, 0, 0, 0.66f, 0.84f, 8, 0.045f));
                case UpgradeKind.Flamestep: return Mathf.Max(Flame(p, -0.5f, -0.5f, 0.17f), Flame(p, -0.05f, -0.2f, 0.21f), Flame(p, 0.45f, 0.14f, 0.26f));
                case UpgradeKind.Echo: return Mathf.Max(Mathf.Min(Dot(p, 0.16f, -0.3f, 0.36f), p.y + 0.3f), Mathf.Min(Ring(p, -0.2f, 0.02f, 0.36f, 0.04f), p.y + 0.3f), Line(p, -0.8f, -0.36f, 0.8f, -0.36f, 0.045f), Mathf.Min(Rays(p, 0.16f, -0.3f, 0.48f, 0.72f, 12, 0.035f), p.y + 0.3f));
                case UpgradeKind.Noon: return Mathf.Max(Dot(p, 0, 0, 0.36f), Rays(p, 0, 0, 0.5f, 0.82f, 8, 0.06f), Rays(p, 0, 0, 0.5f, 0.62f, 16, 0.03f));
                case UpgradeKind.Sun: return Mathf.Max(Dot(p, 0, 0.18f, 0.3f), Rays(p, 0, 0.18f, 0.4f, 0.56f, 10, 0.04f), Mathf.Min(0.05f - Mathf.Abs(new Vector2(p.x * 0.45f, p.y + 0.62f).magnitude - 0.3f), 1));
                case UpgradeKind.Phoenix: return Mathf.Max(Flame(p, 0, -0.3f, 0.26f), Mathf.Min(Ring(p, -0.44f, 0.36f, 0.62f, 0.07f), -p.y + 0.1f, -p.x), Mathf.Min(Ring(p, 0.44f, 0.36f, 0.62f, 0.07f), -p.y + 0.1f, p.x), Star(p, 0, 0.66f, 0.2f));
                case UpgradeKind.Stardust: return Mathf.Max(Star(p, 0.3f, 0.3f, 0.5f), Star(p, -0.42f, -0.05f, 0.28f), Star(p, 0.05f, -0.5f, 0.32f), Dot(p, -0.55f, 0.5f, 0.06f), Dot(p, 0.62f, -0.4f, 0.07f), Dot(p, -0.5f, -0.6f, 0.06f));
                case UpgradeKind.Overcast: return Mathf.Max(Ring(p, -0.2f, 0.12f, 0.48f, 0.045f), Ring(p, 0.2f, -0.12f, 0.48f, 0.045f), Star(p, 0, 0, 0.32f));
                case UpgradeKind.Execute: return Mathf.Max(Mathf.Min(Dot(p, 0, 0, 0.56f), Mathf.Abs(p.x + 0.12f * Mathf.Sin(p.y * 11)) - 0.06f), Rays(p, 0, 0, 0.7f, 0.86f, 6, 0.04f));
                case UpgradeKind.Whim: return Mathf.Max(Star(p, 0, 0.1f, 0.66f), Dot(p, -0.55f, 0.6f, 0.11f), Dot(p, 0.58f, 0.52f, 0.09f), Dot(p, 0.42f, -0.62f, 0.12f), Dot(p, -0.5f, -0.52f, 0.08f));
                case UpgradeKind.SwordStorm: return Mathf.Max(Sword(p, 0, 0, 0.72f, 0), Moon(p, -0.5f, 0.1f, 0.34f), Moon(new Vector2(-p.x, p.y), -0.5f, 0.1f, 0.34f), Moon(new Vector2(p.x, -p.y), 0, 0.5f, 0.24f));
                case UpgradeKind.Reach: return Mathf.Max(Sword(p, -0.12f, -0.12f, 1.05f, -45), p.x + p.y > 0.25f ? Mathf.Max(Ring(p, -0.5f, -0.5f, 1.3f, 0.05f), Ring(p, -0.5f, -0.5f, 1.05f, 0.03f)) : -1);
                case UpgradeKind.Edge: return Mathf.Max(Sword(p, 0, -0.06f, 1, 0), Star(p, 0.42f, 0.5f, 0.34f), Star(p, -0.46f, 0.16f, 0.22f), Line(p, -0.62f, -0.7f, 0.62f, -0.7f, 0.035f));
                default: return Mathf.Max(Dot(p, 0, 0, 0.22f), Ring(p, 0, 0, 0.42f, 0.04f), Rays(p, 0, 0, 0.5f, 0.86f, 12, 0.045f));
            }
        }
    }
}
