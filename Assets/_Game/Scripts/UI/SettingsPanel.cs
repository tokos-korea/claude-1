using System;
using UnityEngine;
using UnityEngine.UI;

namespace Dawn
{
    /// <summary>시작 화면에서 여는 설정 창. 소리와 최적화 모드.</summary>
    public sealed class SettingsPanel
    {
        private readonly GameObject _root;

        public Slider Music { get; }
        public Slider Effects { get; }
        public UiButton Lean { get; }
        public bool Shown => _root.activeSelf;

        public SettingsPanel(Transform parent, Vector2 anchor, Vector2 top)
        {
            Vector2 mid = Vector2.one / 2, above = new Vector2(0.5f, 1);
            Image back = UiKit.Image("SettingsPanel", parent, anchor, above, top, new Vector2(620, 350), new Color(0.016f, 0.047f, 0.12f));
            back.raycastTarget = true;
            _root = back.gameObject;
            Transform root = back.transform;
            foreach (int side in new[] { 0, 1 })
                UiKit.Image("Edge", root, new Vector2(0.5f, side), mid, Vector2.zero, new Vector2(620, 2), UiKit.Gold);
            UiKit.Label("Heading", root, above, above, new Vector2(0, -18), new Vector2(400, 56), 36, UiKit.Ivory, TextAnchor.MiddleCenter, true, "설정");
            Music = Row(root, -100, "음악", Game.Audio.MusicLevel, v => Game.Audio.MusicLevel = v);
            Effects = Row(root, -152, "효과음", Game.Audio.SfxLevel, v =>
            {
                Game.Audio.SfxLevel = v;
                Game.Audio.Play(Sfx.Hit);
            });
            Lean = LeanButton(root, above, new Vector2(-190, -210));
            UiKit.Label("Hint", root, above, mid, new Vector2(0, -253), new Vector2(580, 34), 21, new Color(0.83f, 0.89f, 1), TextAnchor.MiddleCenter, false, "켜면 적이 쓰러질 때 조각과 불꽃이 튀지 않아요");
            UiButton.Create(root, above, new Vector2(-190, -307), "닫기", 30, () => Show(false));
            _root.SetActive(false);
        }

        public void Show(bool shown)
        {
            if (Shown && !shown) PlayerPrefs.Save();
            if (shown) Lean.Caption = LeanCaption;
            _root.SetActive(shown);
        }

        public static string LeanCaption => Game.Fx.Lean ? "최적화 모드  켜짐" : "최적화 모드  꺼짐";

        public static UiButton LeanButton(Transform parent, Vector2 anchor, Vector2 position)
        {
            UiButton button = UiButton.Create(parent, anchor, position, LeanCaption, 25, null);
            button.Clicked = () =>
            {
                Game.Fx.Lean = !Game.Fx.Lean;
                PlayerPrefs.Save();
                button.Caption = LeanCaption;
            };
            return button;
        }

        private static Slider Row(Transform parent, float y, string name, float level, Action<float> changed)
        {
            Vector2 above = new Vector2(0.5f, 1), mid = Vector2.one / 2;
            UiKit.Label("Name", parent, above, mid, new Vector2(-226, y), new Vector2(120, 44), 27, UiKit.Ivory, TextAnchor.MiddleLeft, false, name);
            Text percent = UiKit.Label("Percent", parent, above, mid, new Vector2(240, y), new Vector2(100, 44), 25, UiKit.Gold, TextAnchor.MiddleRight);

            RectTransform rect = UiKit.Rect("Slider " + name, parent, above, mid, new Vector2(14, y), new Vector2(330, 44));
            // 얇은 줄이 아니라 줄 둘레를 눌러도 잡히게 한다.
            rect.gameObject.AddComponent<Image>().color = Color.clear;
            UiKit.Image("Track", rect, mid, mid, Vector2.zero, new Vector2(330, 8), new Color(0.35f, 0.44f, 0.58f, 0.6f));
            RectTransform area = UiKit.Stretch("FillArea", rect);
            area.sizeDelta = new Vector2(0, -36);
            Image fill = UiKit.Stretch("Fill", area).gameObject.AddComponent<Image>();
            fill.color = UiKit.Gold;
            fill.raycastTarget = false;
            RectTransform handle = UiKit.Rect("Handle", rect, mid, mid, Vector2.zero, new Vector2(34, 0));
            var knob = handle.gameObject.AddComponent<Image>();
            knob.sprite = UiKit.Star;
            knob.color = UiKit.Ivory;

            var slider = rect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle;
            slider.targetGraphic = knob;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            // 10%씩 움직여야 조절할 때 들려주는 소리가 겹치지 않는다.
            slider.wholeNumbers = true;
            slider.maxValue = 10;
            slider.SetValueWithoutNotify(Mathf.Round(level * 10));
            percent.text = $"{slider.value * 10:0}%";
            slider.onValueChanged.AddListener(v =>
            {
                percent.text = $"{v * 10:0}%";
                changed(v / 10);
            });
            return slider;
        }
    }
}
