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

        public static Sprite Icon(UpgradeKind kind)
        {
            const int size = 160;
            float Segment(Vector2 p, Vector2 a, Vector2 b)
            {
                Vector2 pa = p - a, ba = b - a;
                return (pa - ba * Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba))).magnitude;
            }
            float Ring(Vector2 p, float r, float w) => w - Mathf.Abs(p.magnitude - r);
            float Chevron(Vector2 p, float x) => 0.08f - Mathf.Min(Segment(p, new Vector2(x - 0.28f, 0.45f), new Vector2(x + 0.14f, 0)), Segment(p, new Vector2(x - 0.28f, -0.45f), new Vector2(x + 0.14f, 0)));
            return Draw(size, p => Edge(kind switch
            {
                UpgradeKind.Damage => Mathf.Max(0.13f - Mathf.Abs(p.x) - Mathf.Max(0, p.y - 0.45f) * 0.33f - (p.y < -0.38f ? 1 : 0) - (p.y > 0.84f ? 1 : 0), 0.055f - Segment(p, new Vector2(-0.32f, -0.42f), new Vector2(0.32f, -0.42f)), 0.06f - Segment(p, new Vector2(0, -0.42f), new Vector2(0, -0.78f))),
                UpgradeKind.Range => Mathf.Min(Ring(p - new Vector2(0, -0.45f), 1.02f, 0.2f * Mathf.Clamp01(1 - Mathf.Abs(p.x) / 0.86f)), p.y + 0.3f),
                UpgradeKind.Health => 0.15f - Mathf.Min(Segment(p, new Vector2(0, -0.5f), new Vector2(0, 0.5f)), Segment(p, new Vector2(-0.5f, 0), new Vector2(0.5f, 0))),
                UpgradeKind.Speed => Mathf.Max(0.065f - Segment(p, new Vector2(-0.6f, 0.36f), new Vector2(0.35f, 0.36f)), 0.065f - Segment(p, new Vector2(-0.3f, 0), new Vector2(0.65f, 0)), 0.065f - Segment(p, new Vector2(-0.6f, -0.36f), new Vector2(0.2f, -0.36f))),
                UpgradeKind.Dash => Mathf.Max(Chevron(p, -0.26f), Chevron(p, 0.26f)),
                UpgradeKind.HealOnKill => Mathf.Max(0.42f - (p + new Vector2(0, 0.2f)).magnitude, p.y > -0.05f && p.y < 0.75f ? 0.4f * (0.75f - p.y) / 0.8f - Mathf.Abs(p.x) : -1),
                UpgradeKind.BurstGain => Mathf.Max(0.27f - p.magnitude, p.magnitude > 0.42f && p.magnitude < 0.8f ? 0.055f - Mathf.Abs(Mathf.Sin(Mathf.Atan2(p.y, p.x) * 4)) * p.magnitude * 0.25f : -1),
                _ => Mathf.Max(0.13f - p.magnitude, Ring(p, 0.42f, 0.05f), Ring(p, 0.74f, 0.04f))
            }, size));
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
