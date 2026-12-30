using System;
using UnityEngine;
using UnityEngine.UI;

namespace Dawn
{
    /// <summary>UI 부품. 그림은 거리 함수로 그려서 이미지 파일이 필요 없다.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class UiKit
    {
        public static readonly Color Gold = new Color(1, 0.77f, 0.42f);
        public static readonly Color Ivory = new Color(1, 0.957f, 0.863f);
        public static readonly Color Ink = new Color(0.055f, 0.047f, 0.09f);
        public static readonly Color Danger = new Color(1, 0.36f, 0.3f);

        private static Font _font;
        private static Sprite _soft;
        private static Sprite _diamond;
        private static Sprite _fade;

        public static Font Font => _font != null ? _font : _font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Segoe UI", "Arial" }, 48);
        public static Sprite Soft => _soft != null ? _soft : _soft = Draw(64, p => Mathf.Pow(Mathf.Clamp01(1 - p.magnitude), 2));
        public static Sprite Diamond => _diamond != null ? _diamond : _diamond = Draw(48, p => Edge(0.86f - Mathf.Abs(p.x) - Mathf.Abs(p.y), 48));
        /// <summary>왼쪽이 진하고 오른쪽으로 사라지는 판.</summary>
        public static Sprite Fade => _fade != null ? _fade : _fade = Draw(64, p => Mathf.SmoothStep(1, 0, p.x * 0.5f + 0.5f));

        private static float Edge(float distance, int size) => Mathf.Clamp01(distance * size * 0.5f + 0.5f);

        public static Sprite Draw(int size, Func<Vector2, float> alpha)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(alpha(new Vector2((x + 0.5f) / size * 2 - 1, (y + 0.5f) / size * 2 - 1))));
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one / 2, 100);
        }

        private static readonly System.Collections.Generic.Dictionary<UpgradeKind, Sprite> _icons = new System.Collections.Generic.Dictionary<UpgradeKind, Sprite>();

        public static Sprite Icon(UpgradeKind kind)
        {
            if (!_icons.TryGetValue(kind, out Sprite icon) || icon == null) _icons[kind] = icon = DrawIcon(kind);
            return icon;
        }

        private static Sprite DrawIcon(UpgradeKind kind)
        {
            const int size = 160;
            float Segment(Vector2 p, float ax, float ay, float bx, float by)
            {
                Vector2 pa = p - new Vector2(ax, ay), ba = new Vector2(bx - ax, by - ay);
                return (pa - ba * Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba))).magnitude;
            }
            float Dot(Vector2 p, float x, float y, float r) => r - (p - new Vector2(x, y)).magnitude;
            float Ring(Vector2 p, float r, float w) => w - Mathf.Abs(p.magnitude - r);
            Vector2 Turn(Vector2 p, float degrees)
            {
                float c = Mathf.Cos(degrees * Mathf.Deg2Rad), s = Mathf.Sin(degrees * Mathf.Deg2Rad);
                return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
            }
            // 물방울을 뒤집은 불꽃 모양
            float Flame(Vector2 p, float x, float y, float r)
            {
                p -= new Vector2(x, y);
                return Mathf.Max(r - p.magnitude, p.y > 0 ? r * 0.98f * (1 - p.y / (r * 2.5f)) - Mathf.Abs(p.x) : -1);
            }
            float Bolt(Vector2 p, float x, float s) => 0.085f * s - Mathf.Min(Mathf.Min(Segment(p, x + 0.2f * s, 0.8f * s, x - 0.16f * s, 0.06f * s), Segment(p, x - 0.16f * s, 0.06f * s, x + 0.16f * s, 0.06f * s)), Segment(p, x + 0.16f * s, 0.06f * s, x - 0.2f * s, -0.8f * s));
            float Moon(Vector2 p) => Mathf.Min(0.72f - p.magnitude, (p - new Vector2(-0.3f, 0.16f)).magnitude - 0.62f);
            float Sword(Vector2 p, float x, float s)
            {
                p = new Vector2(p.x - x, p.y) / s;
                return s * Mathf.Max(0.11f - Mathf.Abs(p.x) - Mathf.Max(0, p.y - 0.5f) * 0.36f - (p.y < -0.35f || p.y > 0.82f ? 1 : 0), 0.055f - Segment(p, -0.26f, -0.38f, 0.26f, -0.38f), 0.05f - Segment(p, 0, -0.38f, 0, -0.72f));
            }
            float Flake(Vector2 p)
            {
                float best = -1;
                for (int i = 0; i < 3; i++)
                {
                    Vector2 q = Turn(p, i * 60);
                    q = new Vector2(Mathf.Abs(q.x), Mathf.Abs(q.y));
                    best = Mathf.Max(best, 0.06f - Segment(q, 0, 0, 0, 0.8f), 0.05f - Segment(q, 0, 0.45f, 0.2f, 0.66f));
                }
                return best;
            }
            float Shape(Vector2 p)
            {
                switch (kind)
                {
                    case UpgradeKind.Meteor: return Mathf.Max(Dot(p, -0.28f, -0.3f, 0.38f), 0.07f - Segment(p, 0.05f, 0.15f, 0.62f, 0.72f), 0.055f - Segment(p, -0.2f, 0.25f, 0.2f, 0.65f), 0.055f - Segment(p, 0.24f, -0.18f, 0.66f, 0.24f));
                    case UpgradeKind.Frost: return Flake(p);
                    case UpgradeKind.Storm: return Mathf.Max(Bolt(p, -0.28f, 0.95f), Bolt(p, 0.34f, 0.7f));
                    case UpgradeKind.Vortex:
                        float turn = Mathf.Repeat(Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2) - p.magnitude * 1.15f, 0.5f) - 0.25f;
                        return Mathf.Max(Dot(p, 0, 0, 0.17f), p.magnitude < 0.82f ? 0.07f - Mathf.Abs(turn) * p.magnitude * 1.9f : -1);
                    case UpgradeKind.Crescent: return Moon(p);
                    case UpgradeKind.Thunder: return Mathf.Max(Bolt(p, 0, 0.95f), Mathf.Min(0.05f - Segment(p, -0.55f, -0.82f, 0.45f, -0.82f), 1));
                    case UpgradeKind.Ember: return Mathf.Min(Flame(p, 0, -0.22f, 0.46f), -Flame(p, 0.04f, -0.36f, 0.2f));
                    case UpgradeKind.Afterimage: return Mathf.Max(Mathf.Max(Dot(p, 0.3f, 0.42f, 0.2f), 0.2f - Segment(p, 0.3f, -0.05f, 0.3f, -0.5f)), 0.045f - Mathf.Abs(Mathf.Max(Dot(p, -0.3f, 0.42f, 0.2f), 0.2f - Segment(p, -0.3f, -0.05f, -0.3f, -0.5f))));
                    case UpgradeKind.Gale: return Mathf.Max(0.06f - Segment(p, -0.7f, 0.36f, 0.3f, 0.36f), 0.06f - Segment(p, -0.45f, 0, 0.7f, 0), 0.06f - Segment(p, -0.7f, -0.36f, 0.15f, -0.36f), 0.06f - Segment(p, 0.7f, 0, 0.42f, 0.24f), 0.06f - Segment(p, 0.7f, 0, 0.42f, -0.24f));
                    case UpgradeKind.Orbit: return Mathf.Max(Ring(p, 0.6f, 0.03f), Dot(p, 0, 0, 0.17f), Mathf.Max(Dot(p, 0, 0.6f, 0.2f), Dot(p, -0.52f, -0.3f, 0.2f), Dot(p, 0.52f, -0.3f, 0.2f)));
                    case UpgradeKind.Swords: return Mathf.Max(Sword(p, 0, 1), Sword(p + new Vector2(0, 0.1f), -0.52f, 0.72f), Sword(p + new Vector2(0, 0.1f), 0.52f, 0.72f));
                    case UpgradeKind.Shield: return 0.06f - Mathf.Abs(Mathf.Min(0.62f - Mathf.Abs(p.x), 0.66f - p.y, p.y < 0 ? 0.62f * (1 + p.y / 0.8f) - Mathf.Abs(p.x) : 1));
                    case UpgradeKind.Inferno: return Mathf.Max(Flame(p, 0, -0.1f, 0.3f), Flame(p, -0.48f, -0.24f, 0.2f), Flame(p, 0.48f, -0.24f, 0.2f), 0.055f - Segment(p, -0.76f, -0.64f, 0.76f, -0.64f));
                    case UpgradeKind.Shatter: return Mathf.Max(Mathf.Min(Flake(p), Mathf.Abs(p.x - p.y) - 0.13f), 0.035f - Segment(p, -0.7f, -0.7f, 0.7f, 0.7f));
                    default: return Mathf.Max(Sword(p, -0.2f, 1), Bolt(p, 0.42f, 0.62f));
                }
            }
            return Draw(size, p => Edge(Shape(p), size));
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            RectTransform rect = Rect(name, parent, Vector2.zero, Vector2.one / 2, Vector2.zero, Vector2.zero);
            rect.anchorMax = Vector2.one;
            return rect;
        }

        public static Image Image(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
        {
            Image image = Rect(name, parent, anchor, pivot, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, int fontSize, Color color, TextAnchor align, bool bold = false, string value = "")
        {
            Text text = Rect(name, parent, anchor, pivot, position, size).gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontSize = fontSize;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.supportRichText = true;
            text.text = value;
            Shadow shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.55f);
            shadow.effectDistance = new Vector2(0, -2);
            return text;
        }

        public static CanvasGroup Group(GameObject target)
        {
            CanvasGroup group = target.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
            return group;
        }
    }
}
