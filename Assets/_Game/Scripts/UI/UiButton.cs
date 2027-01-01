using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dawn
{
    /// <summary>마우스를 올리면 빛나는 글자 버튼.</summary>
    public sealed class UiButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private Text _label;
        private Image _mark;
        private Image _back;
        private bool _primary;
        private float _hover;
        private bool _over;

        public Action Clicked;
        public string Caption { set => _label.text = value; }

        public static UiButton Create(Transform parent, Vector2 anchor, Vector2 position, string text, int size, Action clicked)
        {
            RectTransform rect = UiKit.Rect("Button " + text, parent, anchor, new Vector2(0, 0.5f), position, new Vector2(380, size * 1.9f));
            var button = rect.gameObject.AddComponent<UiButton>();
            button._primary = size >= 38;
            Vector2 mid = Vector2.one / 2;
            if (button._primary)
                UiKit.Image("Gilt", rect, mid, mid, Vector2.zero, rect.sizeDelta + new Vector2(9, 5), UiKit.Gold, UiKit.Facet);
            button._back = UiKit.Image("Back", rect, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, rect.sizeDelta, new Color(1, 0.72f, 0.36f, 0), UiKit.Facet);
            button._back.raycastTarget = true;
            button._mark = UiKit.Image("Mark", rect, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(55, 0), new Vector2(28, 36), UiKit.Gold, UiKit.Star);
            UiKit.Image("Star", rect, new Vector2(1, 0.5f), mid, new Vector2(-55, 0), new Vector2(20, 25), UiKit.Gold, UiKit.Star);
            button._label = UiKit.Label("Label", rect, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, rect.sizeDelta, size, UiKit.Ivory, TextAnchor.MiddleCenter, true, text);
            button.Clicked = clicked;
            return button;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _over = true;
            Game.Audio?.Play(Sfx.Click, 0.4f);
        }

        public void OnPointerExit(PointerEventData eventData) => _over = false;

        public void OnPointerClick(PointerEventData eventData)
        {
            Game.Audio?.Play(Sfx.Click);
            Clicked?.Invoke();
        }

        private void OnDisable() => _over = false;

        private void Update()
        {
            _hover = Mathf.MoveTowards(_hover, _over ? 1 : 0, TimeDirector.RawDelta * 7);
            float t = Mathf.SmoothStep(0, 1, _hover);
            _back.color = _primary ? Color.Lerp(new Color(0.05f, 0.115f, 0.22f), new Color(0.26f, 0.19f, 0.15f), t)
                : new Color(0.08f, 0.19f, 0.31f, 0.2f + 0.65f * t);
            _mark.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.15f, t);
            _label.rectTransform.anchoredPosition = new Vector2(5 * t, 0);
            _label.color = Color.Lerp(_primary ? UiKit.Ivory : new Color(0.83f, 0.88f, 1), UiKit.Gold, t);
        }
    }
}
