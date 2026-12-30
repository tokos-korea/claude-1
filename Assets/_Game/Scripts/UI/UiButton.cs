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
        private float _hover;
        private bool _over;

        public Action Clicked;

        public static UiButton Create(Transform parent, Vector2 anchor, Vector2 position, string text, int size, Action clicked)
        {
            RectTransform rect = UiKit.Rect("Button " + text, parent, anchor, new Vector2(0, 0.5f), position, new Vector2(380, size * 1.9f));
            var button = rect.gameObject.AddComponent<UiButton>();
            button._back = UiKit.Image("Back", rect, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, rect.sizeDelta, new Color(1, 0.72f, 0.36f, 0), UiKit.Fade);
            button._back.raycastTarget = true;
            button._mark = UiKit.Image("Mark", rect, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18, 0), new Vector2(14, 14), UiKit.Gold, UiKit.Diamond);
            button._label = UiKit.Label("Label", rect, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(42, 0), rect.sizeDelta, size, UiKit.Ivory, TextAnchor.MiddleLeft, true, text);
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
            _back.color = new Color(1, 0.72f, 0.36f, 0.26f * t);
            _mark.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.1f, t);
            _label.rectTransform.anchoredPosition = new Vector2(42 + 10 * t, 0);
            _label.color = Color.Lerp(new Color(1, 0.957f, 0.863f, 0.8f), Color.white, t);
        }
    }
}
