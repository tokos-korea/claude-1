using UnityEngine;
using UnityEngine.UI;

namespace Dawn
{
    public sealed class DamageNumbers
    {
        private sealed class Item
        {
            public Text Label;
            public Vector3 World;
            public Vector2 Drift;
            public float Time, Life, Scale;
            public Color Color;
        }

        private readonly Item[] _items = new Item[36];
        private readonly RectTransform _root;
        private int _next;

        public DamageNumbers(Transform canvas)
        {
            _root = UiKit.Stretch("Numbers", canvas);
            for (int i = 0; i < _items.Length; i++)
            {
                Text label = UiKit.Label("Number", _root, Vector2.zero, Vector2.one / 2, Vector2.zero, new Vector2(400, 80), 40, Color.white, TextAnchor.MiddleCenter, true);
                label.gameObject.SetActive(false);
                _items[i] = new Item { Label = label };
            }
        }

        public void Damage(Vector3 world, float amount, bool heavy) =>
            Show(world, Mathf.RoundToInt(amount).ToString(), heavy ? new Color(1, 0.72f, 0.3f) : Color.white, heavy ? 56 : 36, heavy ? 0.75f : 0.55f, true);

        public void Text(Vector3 world, string text, Color color, int size) => Show(world, text, color, size, 0.95f, false);

        private void Show(Vector3 world, string text, Color color, int size, float life, bool scatter)
        {
            Item item = _items[_next];
            _next = (_next + 1) % _items.Length;
            item.World = world;
            item.Drift = scatter ? new Vector2((_next % 2 == 0 ? -1 : 1) * Random.Range(35f, 85f), Random.Range(50f, 120f)) : new Vector2(0, 60);
            item.Time = 0;
            item.Life = life;
            item.Color = color;
            item.Label.text = text;
            item.Label.fontSize = size;
            item.Label.gameObject.SetActive(true);
        }

        public void Tick(float raw)
        {
            Camera camera = Game.Camera.Camera;
            Vector2 canvas = _root.rect.size;
            foreach (Item item in _items)
            {
                if (!item.Label.gameObject.activeSelf) continue;
                item.Time += raw;
                float t = item.Time / item.Life;
                if (t >= 1)
                {
                    item.Label.gameObject.SetActive(false);
                    continue;
                }
                Vector3 view = camera.WorldToViewportPoint(item.World);
                float rise = 0.45f + 0.55f * CombatMath.EaseOut(t);
                item.Label.rectTransform.anchoredPosition = new Vector2(view.x * canvas.x, view.y * canvas.y) + item.Drift * rise;
                item.Label.rectTransform.localScale = Vector3.one * (1 + 0.9f * Mathf.Pow(1 - Mathf.Clamp01(t * 5), 2));
                Color color = item.Color;
                color.a = 1 - CombatMath.EaseIn(t);
                item.Label.color = color;
            }
        }
    }
}
