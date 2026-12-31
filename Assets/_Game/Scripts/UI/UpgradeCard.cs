using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dawn
{
    public sealed class UpgradeCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private const int MaxRows = 5;
        private const int MaxPips = 4;
        private const float Width = 390;
        private const float Height = 590;

        private Image _border;
        private Image _glow;
        private Image _icon;
        private Text _title;
        private Text _description;
        private Text _slot;
        private Text _key;
        private readonly Text[] _names = new Text[MaxRows];
        private readonly Text[] _values = new Text[MaxRows];
        private readonly Image[] _pips = new Image[MaxPips];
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
            RectTransform rect = UiKit.Rect("Card", parent, mid, mid, new Vector2((index - 1) * 430, -38), new Vector2(Width, Height));
            var card = rect.gameObject.AddComponent<UpgradeCard>();
            card._rect = rect;
            card._home = rect.anchoredPosition;
            card._glow = UiKit.Image("Glow", rect, mid, mid, Vector2.zero, new Vector2(780, 980), Color.clear, UiKit.Soft);
            card._border = UiKit.Image("Border", rect, mid, mid, Vector2.zero, new Vector2(Width + 4, Height + 4), Color.white);
            Image body = UiKit.Image("Body", rect, mid, mid, Vector2.zero, new Vector2(Width, Height), new Color(0.017f, 0.044f, 0.115f));
            body.raycastTarget = true;
            UiKit.Image("Wash", rect, top, top, Vector2.zero, new Vector2(Width, 52), new Color(0.065f, 0.11f, 0.195f));
            for (int side = -1; side <= 1; side += 2)
            {
                UiKit.Image("Pin", rect, top, mid, new Vector2(side * 171, -26), new Vector2(16, 23), UiKit.Gold, UiKit.Star);
                UiKit.Image("Flank", rect, bottom, mid, new Vector2(side * 99, 29), new Vector2(128, 1.5f), new Color(0.86f, 0.72f, 0.48f, 0.55f));
            }
            card._slot = UiKit.Label("Slot", rect, top, top, new Vector2(0, -11), new Vector2(340, 30), 21, Color.white, TextAnchor.MiddleCenter, true);
            card._icon = UiKit.Image("Icon", rect, top, mid, new Vector2(0, -122), new Vector2(135, 135), Color.white);
            card._title = UiKit.Label("Title", rect, top, top, new Vector2(0, -184), new Vector2(360, 50), 36, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < MaxPips; i++)
                card._pips[i] = UiKit.Image("Pip", rect, top, mid, Vector2.zero, new Vector2(18, 18), Color.white, UiKit.Diamond);
            card._description = UiKit.Label("Description", rect, top, top, new Vector2(0, -268), new Vector2(336, 70), 22, new Color(0.86f, 0.89f, 0.96f), TextAnchor.UpperCenter);
            card._description.lineSpacing = 1.12f;
            UiKit.Flourish(rect, top, new Vector2(0, -347), 336, new Color(0.96f, 0.79f, 0.52f, 0.77f));
            for (int i = 0; i < MaxRows; i++)
            {
                card._names[i] = UiKit.Label("RowName", rect, top, top, new Vector2(-105, -362 - i * 34), new Vector2(130, 34), 21, new Color(0.72f, 0.79f, 0.88f), TextAnchor.MiddleLeft);
                card._values[i] = UiKit.Label("RowValue", rect, top, top, new Vector2(60, -362 - i * 34), new Vector2(220, 34), 23, UiKit.Ivory, TextAnchor.MiddleRight, true);
            }
            card._key = UiKit.Label("Key", rect, bottom, bottom, new Vector2(0, 12), new Vector2(310, 34), 24, Color.white, TextAnchor.MiddleCenter, true);
            return card;
        }

        /// <param name="level">지금 단계. 0이면 새 능력.</param>
        public void Show(UpgradeDefinition upgrade, int index, int level)
        {
            _color = upgrade.color;
            _icon.sprite = UiKit.Icon(upgrade.kind);
            _icon.color = Color.white;
            _title.text = upgrade.title;
            _description.text = upgrade.description;
            string stage = level > 0 ? $"{level}단계 → {level + 1}단계" : "새 능력";
            _slot.text = $"{UpgradeText.Slot(upgrade.slot, Game.Run.SpellSlot(upgrade.kind))}  ·  {stage}";
            _slot.color = new Color(_color.r, _color.g, _color.b, 0.95f);
            _key.text = (index + 1).ToString();
            _key.color = new Color(_color.r, _color.g, _color.b, 0.9f);
            for (int i = 0; i < MaxPips; i++)
            {
                bool used = i < upgrade.MaxLevel;
                _pips[i].enabled = used;
                _pips[i].rectTransform.anchoredPosition = new Vector2((i - (upgrade.MaxLevel - 1) * 0.5f) * 30, -250);
                _pips[i].color = i < level ? _color : i == level ? UiKit.Ivory : new Color(1, 1, 1, 0.16f);
            }
            List<UpgradeText.Row> rows = UpgradeText.Rows(upgrade, level);
            string hex = ColorUtility.ToHtmlStringRGB(Color.Lerp(_color, Color.white, 0.25f));
            for (int i = 0; i < MaxRows; i++)
            {
                bool used = i < rows.Count;
                _names[i].text = used ? rows[i].Name : "";
                _values[i].text = !used ? "" :
                    rows[i].Now == "" ? $"<color=#{hex}>{rows[i].Next}</color>" :
                    rows[i].Changed ? $"<color=#9A96A2>{rows[i].Now} →</color> <color=#{hex}>{rows[i].Next}</color>" : $"<color=#9A96A2>{rows[i].Now}</color>";
            }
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
