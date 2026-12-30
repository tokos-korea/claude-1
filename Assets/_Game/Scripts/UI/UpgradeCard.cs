using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dawn
{
    public sealed class UpgradeCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private Image _border;
        private Image _glow;
        private Image _icon;
        private Text _title;
        private Text _description;
        private Text _stacks;
        private RectTransform _rect;
        private Vector2 _home;
        private float _hover;
        private float _age;
        private float _delay;
        private float _picked;
        private bool _over;
        private bool _dismissed;
        private Color _color;

        public Action Clicked;

        public static UpgradeCard Create(Transform parent, int index)
        {
            Vector2 mid = Vector2.one / 2, top = new Vector2(0.5f, 1), bottom = new Vector2(0.5f, 0);
            RectTransform rect = UiKit.Rect("Card", parent, mid, mid, new Vector2((index - 1) * 400, -40), new Vector2(350, 450));
            var card = rect.gameObject.AddComponent<UpgradeCard>();
            card._rect = rect;
            card._home = rect.anchoredPosition;
            card._glow = UiKit.Image("Glow", rect, mid, mid, Vector2.zero, new Vector2(700, 800), Color.clear, UiKit.Soft);
            card._border = UiKit.Image("Border", rect, mid, mid, Vector2.zero, new Vector2(354, 454), Color.white);
            Image body = UiKit.Image("Body", rect, mid, mid, Vector2.zero, new Vector2(350, 450), new Color(0.066f, 0.058f, 0.108f));
            body.raycastTarget = true;
            UiKit.Image("IconGlow", rect, top, mid, new Vector2(0, -130), new Vector2(260, 260), new Color(1, 1, 1, 0.07f), UiKit.Soft);
            card._icon = UiKit.Image("Icon", rect, top, mid, new Vector2(0, -130), new Vector2(116, 116), Color.white);
            card._title = UiKit.Label("Title", rect, top, top, new Vector2(0, -222), new Vector2(310, 50), 34, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            card._description = UiKit.Label("Description", rect, top, top, new Vector2(0, -284), new Vector2(286, 90), 23, new Color(0.86f, 0.83f, 0.8f), TextAnchor.UpperCenter);
            card._description.lineSpacing = 1.15f;
            card._stacks = UiKit.Label("Key", rect, bottom, bottom, new Vector2(0, 22), new Vector2(310, 34), 22, Color.white, TextAnchor.MiddleCenter, true);
            return card;
        }

        public void Show(UpgradeDefinition upgrade, int index, int stacks)
        {
            _color = upgrade.color;
            Sprite old = _icon.sprite;
            _icon.sprite = UiKit.Icon(upgrade.kind);
            if (old != null)
            {
                Destroy(old.texture);
                Destroy(old);
            }
            _icon.color = _color;
            _title.text = upgrade.title;
            _description.text = upgrade.description;
            _stacks.text = stacks > 0 ? $"{index + 1}      {stacks}단계 → {stacks + 1}단계" : (index + 1).ToString();
            _stacks.color = new Color(_color.r, _color.g, _color.b, 0.9f);
            _age = 0;
            _delay = index * 0.09f;
            _picked = 0;
            _hover = 0;
            _over = false;
            _dismissed = false;
            gameObject.SetActive(true);
            Pose();
        }

        public void Dismiss(bool chosen)
        {
            _dismissed = true;
            _picked = chosen ? 1 : -1;
            _age = 0;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_dismissed) return;
            _over = true;
            Game.Audio.Play(Sfx.Click, 0.4f);
        }

        public void OnPointerExit(PointerEventData eventData) => _over = false;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_dismissed) Clicked?.Invoke();
        }

        private void Update()
        {
            _age += TimeDirector.RawDelta;
            _hover = Mathf.MoveTowards(_hover, _over ? 1 : 0, TimeDirector.RawDelta * 8);
            Pose();
        }

        private void Pose()
        {
            float enter = _dismissed ? 1 : CombatMath.EaseOut((_age - _delay) / 0.4f);
            float leave = _dismissed ? CombatMath.EaseIn(_age / 0.35f) : 0;
            float h = Mathf.SmoothStep(0, 1, _hover);
            _rect.anchoredPosition = _home + new Vector2(0, -170 * (1 - enter) + h * 14 + (_picked > 0 ? 50 : -170) * leave);
            float scale = (1 + h * 0.05f) * (_picked > 0 ? 1 + leave * 0.12f : 1);
            _rect.localScale = new Vector3(scale, scale, 1);
            float alpha = enter * (1 - leave);
            foreach (CanvasRenderer r in GetComponentsInChildren<CanvasRenderer>()) r.SetAlpha(alpha);
            _border.color = Color.Lerp(new Color(_color.r, _color.g, _color.b, 0.35f), _color, Mathf.Max(h, _picked > 0 ? 1 : 0));
            _glow.color = new Color(_color.r, _color.g, _color.b, 0.14f + 0.26f * h);
        }
    }
}
