using System;
using UnityEngine;
using UnityEngine.UI;

namespace Dawn
{
    /// <summary>UI 부품. 축복 그림과 공통 장식을 캐시한다.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class UiKit
    {
        public static readonly Color Gold = new Color(1, 0.77f, 0.42f);
        public static readonly Color Ivory = new Color(1, 0.957f, 0.863f);
        public static readonly Color Ink = new Color(0.055f, 0.047f, 0.09f);
        public static readonly Color Danger = new Color(1, 0.36f, 0.3f);

        private static Font _font;
        private static Font _display;
        private static Texture2D _sheet;
        private static Texture2D _sheetTwo;
        private static Sprite _portrait;
        private static Sprite _star;
        private static Sprite _facet;

#if UNITY_WEBGL && !UNITY_EDITOR
        public static Font Display => Font;
#else
        public static Font Display => _display != null ? _display : _display = Font.CreateDynamicFontFromOSFont(new[] { "Batang", "바탕", "Malgun Gothic", "맑은 고딕" }, 64);
#endif
        public static Sprite Star => _star != null ? _star : _star = Draw(80, p =>
            Edge(1 - Mathf.Sqrt(Mathf.Abs(p.x)) - Mathf.Sqrt(Mathf.Abs(p.y)), 80));
        public static Sprite Facet => _facet != null ? _facet : _facet = Draw(128, p =>
            Edge(1 - Mathf.Abs(p.x) - 0.16f * Mathf.Abs(p.y), 128) * (p.y > 0.55f ? 1 : p.y > -0.55f ? 0.96f : 0.88f));
        public static Sprite Portrait => _portrait != null ? _portrait : _portrait = Tile(15);
        private static Sprite _soft;
        private static Sprite _diamond;
        private static Sprite _fade;

#if UNITY_WEBGL && !UNITY_EDITOR
        public static Font Font => _font != null ? _font : _font = Resources.Load<Font>("DawnWeb/NanumGothic-Bold");
#else
        public static Font Font => _font != null ? _font : _font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Segoe UI", "Arial" }, 48);
#endif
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
            if (!_icons.TryGetValue(kind, out Sprite icon) || icon == null) _icons[kind] = icon =
                kind < UpgradeKind.Ray ? Tile((int)kind) : kind <= UpgradeKind.Supernova ? SecondTile(kind) : SigilPainter.Paint(kind, Game.Config.Upgrade(kind).color);
            return icon;
        }

        private static readonly Sprite[] _sovereigns = new Sprite[6];

        public static Sprite BossArt(EnemyKind kind)
        {
            int i = kind switch
            {
                EnemyKind.Gardener => 0, EnemyKind.Colossus => 1, EnemyKind.FrostWitch => 2,
                EnemyKind.Bellkeeper => 3, EnemyKind.Lantern => 4, _ => 5
            };
            if (_sovereigns[i] != null) return _sovereigns[i];
            Texture2D sheet = Resources.Load<Texture2D>("DawnArt/Sovereigns");
            if (sheet == null) return null;
            float w = sheet.width / 3f, h = sheet.height / 2f;
            var area = new Rect(i % 3 * w + 3, (1 - i / 3) * h + 3, w - 6, h - 6);
            return _sovereigns[i] = Sprite.Create(sheet, area, Vector2.one / 2, 100, 0, SpriteMeshType.FullRect);
        }

        // Sigils2 holds the 16 kinds from Ray on, in UpgradeKind order. Until that picture exists, draw a stand-in.
        private static Sprite SecondTile(UpgradeKind kind)
        {
            if (_sheetTwo == null) _sheetTwo = Resources.Load<Texture2D>("DawnArt/Sigils2");
            if (_sheetTwo == null) return SigilPainter.Paint(kind, Game.Config.Upgrade(kind).color);
            int index = kind - UpgradeKind.Ray;
            // The painted sheet has a little more negative space below the last row.
            int side = Mathf.FloorToInt(Mathf.Min(_sheetTwo.width, _sheetTwo.height) * 0.24f);
            float row = (index / 4) switch { 0 => 0.125f, 1 => 0.371f, 2 => 0.61f, _ => 0.852f };
            int x = Mathf.RoundToInt((index % 4 + 0.5f) * _sheetTwo.width / 4 - side * 0.5f);
            int y = Mathf.RoundToInt(_sheetTwo.height * (1 - row) - side * 0.5f);
            var area = new Rect(x, y, side, side);
            return Sprite.Create(_sheetTwo, area, Vector2.one / 2, 100, 0, SpriteMeshType.FullRect);
        }

        // Sigils is ordered by UpgradeKind, with the warden in the last cell.
        private static Sprite Tile(int index)
        {
            if (_sheet == null) _sheet = Resources.Load<Texture2D>("DawnArt/Sigils");
            int side = _sheet.width / 4;
            int row = index / 4;
            int y = Mathf.RoundToInt((3 - row) * _sheet.height / 4f + (row >= 2 ? 0.05f * side : 0));
            var area = new Rect(Mathf.RoundToInt(index % 4 * _sheet.width / 4f) + 2, y + 2, side - 4, side - 4);
            return Sprite.Create(_sheet, area, Vector2.one / 2, 100, 0, SpriteMeshType.FullRect);
        }

        public static void Painting(Transform parent, string asset, Vector2 anchor, Vector2 at, float width = 0)
        {
            var texture = Resources.Load<Texture2D>("DawnArt/" + asset);
            float aspect = (float)texture.width / texture.height;
            var mid = Vector2.one / 2;
            var rect = Rect(asset, parent, anchor, mid, at, new Vector2(width, width / aspect));
            var art = rect.gameObject.AddComponent<RawImage>();
            art.raycastTarget = false;
            art.texture = texture;
            if (width > 0) return;
            var fit = rect.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = aspect;
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        }

        public static void Flourish(Transform parent, Vector2 anchor, Vector2 at, float width, Color color)
        {
            Vector2 mid = Vector2.one / 2;
            Image("Star", parent, anchor, mid, at, new Vector2(23, 30), color, Star);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Image("Bead", parent, anchor, mid, at + Vector2.right * (sign * 17), new Vector2(7, 7), color, Diamond);
                var line = Image("Filament", parent, anchor, mid, at + Vector2.right * (sign * (width / 4 + 13)),
                    new Vector2(width / 2 - 26, 2), color, Fade);
                line.rectTransform.localScale = new Vector3(sign, 1, 1);
            }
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
            text.font = fontSize >= 30 && (name == "Heading" || name == "Title" || name == "Label" || name == "Line2") ? Display : Font;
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
