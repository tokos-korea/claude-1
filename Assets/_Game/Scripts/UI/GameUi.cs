using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Dawn
{
    public enum Panel { None, Title, Pause, Results }

    public sealed class GameUi
    {
        private readonly RectTransform _canvas;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private readonly UiButton _titleDisplay, _pauseDisplay;
        private bool? _lastFull;

        internal static void SetFullscreen(bool full)
        {
            var monitor = Screen.mainWindowDisplayInfo;
            int width = monitor.width > 0 ? monitor.width : Screen.currentResolution.width;
            int height = monitor.height > 0 ? monitor.height : Screen.currentResolution.height;
            if (full)
                Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
            else
            {
                int unit = Mathf.Max(1, Mathf.Min(100, width / 20, height / 12));
                Screen.SetResolution(16 * unit, 9 * unit, FullScreenMode.Windowed);
            }
        }

        private static void SwitchDisplay() => SetFullscreen(!Screen.fullScreen);
#endif
        private readonly Image _black;
        private readonly Image _white;
        private readonly Image _barTop;
        private readonly Image _barBottom;
        private readonly Image _reticle;
        private readonly CanvasGroup _banner;
        private readonly Text _bannerTitle;
        private readonly RectTransform _bossPlate;
        private readonly Image _bossArt;
        private readonly Text _bannerSubtitle;
        private readonly Image _bannerLine;
        private readonly CanvasGroup _title;
        private readonly CanvasGroup _pause;
        private readonly CanvasGroup _results;
        private readonly Text _resultNames;
        private readonly Text _resultStats;
        private readonly CanvasGroup _choice;
        private readonly UpgradeCard[] _cards = new UpgradeCard[3];
        private float _blackGoal = 1;
        private float _blackSpeed = 2;
        private float _bannerTime;
        private float _bannerLength;
        private float _letterbox;
        private float _choiceGoal;

        public Hud Hud { get; }
        public ChatBox Chat { get; }
        public SettingsPanel Settings { get; }
        public UiButton PauseLean { get; }
        public DamageNumbers Numbers { get; }
        public Panel Current { get; private set; }
        public bool Letterbox { get; set; }
        public float Black => _black.color.a;

        public event Action StartRequested;
        public event Action ResumeRequested;
        public event Action TitleRequested;
#if !UNITY_WEBGL || UNITY_EDITOR
        public event Action QuitRequested;
#endif
        public event Action<int> Chosen;

        public GameUi(Transform parent)
        {
            var go = new GameObject("Canvas");
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.6f;
            go.AddComponent<GraphicRaycaster>();
            _canvas = go.GetComponent<RectTransform>();

            var events = new GameObject("EventSystem");
            events.transform.SetParent(parent, false);
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            Vector2 mid = Vector2.one / 2, left = new Vector2(0, 0.5f), top = new Vector2(0.5f, 1), bottom = new Vector2(0.5f, 0);
            _white = UiKit.Stretch("White", _canvas).gameObject.AddComponent<Image>();
            _white.color = Color.clear;
            _white.raycastTarget = false;
            _white.enabled = false;
            Numbers = new DamageNumbers(_canvas);
            Hud = new Hud(_canvas);
            _reticle = UiKit.Image("Reticle", _canvas, Vector2.zero, mid, Vector2.zero, new Vector2(46, 46), new Color(1, 0.9f, 0.7f, 0.9f), UiKit.Draw(64, p =>
                Mathf.Clamp01((0.07f - Mathf.Abs(p.magnitude - 0.8f)) * 32) * (Mathf.Abs(p.x) > 0.24f && Mathf.Abs(p.y) > 0.24f ? 1 : 0) + Mathf.Clamp01((0.12f - p.magnitude) * 32)));

            _barTop = UiKit.Image("BarTop", _canvas, top, top, Vector2.zero, new Vector2(4000, 0), Color.black);
            _barBottom = UiKit.Image("BarBottom", _canvas, bottom, bottom, Vector2.zero, new Vector2(4000, 0), Color.black);

            RectTransform banner = UiKit.Rect("Banner", _canvas, mid, mid, new Vector2(0, 110), new Vector2(1400, 260));
            _banner = UiKit.Group(banner.gameObject);
            _bossPlate = UiKit.Rect("BossPortrait", banner, mid, mid, Vector2.zero, Vector2.one * 420);
            UiKit.Image("Ink", _bossPlate, mid, mid, Vector2.zero, Vector2.one * 750, new Color(0.02f,0.01f,0.06f,0.93f), UiKit.Soft);
            UiKit.Image("Border", _bossPlate, mid, mid, Vector2.zero, Vector2.one * 426, UiKit.Gold);
            _bossArt = UiKit.Image("Face", _bossPlate, mid, mid, Vector2.zero, Vector2.one * 420, Color.white);
            foreach (int side in new[] {-1, 1})
                UiKit.Flourish(_bossPlate, mid, new Vector2(0, side * 214), 465, UiKit.Gold);
            _bossPlate.gameObject.SetActive(false);
            UiKit.Image("Shade", banner, mid, mid, new Vector2(0, 0), new Vector2(1800, 520), new Color(0, 0, 0, 0.62f), UiKit.Soft);
            _bannerTitle = UiKit.Label("Title", banner, mid, mid, new Vector2(0, 34), new Vector2(1500, 110), 84, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            _bannerLine = UiKit.Image("Line", banner, mid, mid, new Vector2(0, -34), new Vector2(0, 3), UiKit.Gold);
            _bannerSubtitle = UiKit.Label("Subtitle", banner, mid, mid, new Vector2(0, -72), new Vector2(1500, 50), 30, new Color(1, 0.957f, 0.863f, 0.9f), TextAnchor.MiddleCenter);

            RectTransform choice = UiKit.Stretch("Choice", _canvas);
            _choice = UiKit.Group(choice.gameObject);
            Image veil = UiKit.Stretch("Veil", choice).gameObject.AddComponent<Image>();
            veil.color = new Color(0.012f, 0.035f, 0.095f, 0.8f);
            veil.raycastTarget = false;
            UiKit.Label("Heading", choice, mid, mid, new Vector2(0, 330), new Vector2(1200, 80), 50, UiKit.Ivory, TextAnchor.MiddleCenter, true, "축복을 하나 고르세요");
            UiKit.Flourish(choice, mid, new Vector2(0, 279), 550, UiKit.Gold);
            for (int i = 0; i < _cards.Length; i++)
            {
                int index = i;
                _cards[i] = UpgradeCard.Create(choice, i);
                _cards[i].Clicked = () => Chosen?.Invoke(index);
                _cards[i].gameObject.SetActive(false);
            }

            RectTransform title = UiKit.Stretch("Title", _canvas);
            _title = UiKit.Group(title.gameObject);
            Vector2 menu = new Vector2(0.235f, 0.5f);
            UiKit.Painting(title, "Daybreak", mid, Vector2.zero);
            UiKit.Image("Shade", title, left, left, Vector2.zero, new Vector2(1180, 2400), new Color(0.008f, 0.026f, 0.085f, 0.44f), UiKit.Fade);
            UiKit.Painting(title, "Wordmark", menu, new Vector2(0, 210), 755);
            UiKit.Label("Line2", title, menu, mid, new Vector2(0, 12), new Vector2(680, 58), 31, UiKit.Ivory, TextAnchor.MiddleCenter, false, "밤을 베어, 아침을 되찾아라");
            UiKit.Flourish(title, menu, new Vector2(0, -40), 430, UiKit.Gold);
            UiButton.Create(title, menu, new Vector2(-190, -123), "시작하기", 40, () => StartRequested?.Invoke());
            UiButton.Create(title, menu, new Vector2(-190, -210), "설정", 32, () => Settings.Show(true));
#if !UNITY_WEBGL || UNITY_EDITOR
            UiButton.Create(title, menu, new Vector2(-190, -285), "끝내기", 32, () => QuitRequested?.Invoke());
#endif
            UiKit.Image("Foot", title, Vector2.zero, mid, new Vector2(380, -70), new Vector2(2850, 690), new Color(0.01f, 0.025f, 0.07f, 0.92f), UiKit.Soft);
            UiKit.Image("FootEnd", title, Vector2.zero, mid, new Vector2(1000, 52), new Vector2(760, 200), new Color(0.01f, 0.025f, 0.07f, 0.9f), UiKit.Soft);
            UiKit.Label("Keys", title, Vector2.zero, Vector2.zero, new Vector2(65, 44), new Vector2(1300, 40), 23, new Color(0.83f, 0.89f, 1), TextAnchor.LowerLeft, false,
                "이동  <b>WASD</b>     공격  <b>왼쪽 클릭</b>     회피  <b>Space</b>     마법  <b>Q E R</b>     새벽빛  <b>오른쪽 클릭</b>     패링  <b>F</b>     채팅  <b>Enter</b>");
            Settings = new SettingsPanel(title, menu, new Vector2(0, -62));

            RectTransform pause = UiKit.Stretch("Pause", _canvas);
            _pause = UiKit.Group(pause.gameObject);
            Image dim = UiKit.Stretch("Dim", pause).gameObject.AddComponent<Image>();
            dim.color = new Color(0.015f, 0.04f, 0.115f, 0.75f);
            UiKit.Image("PortraitFrame", pause, left, mid, new Vector2(312, 300), new Vector2(148, 148), UiKit.Gold);
            UiKit.Image("Warden", pause, left, mid, new Vector2(312, 300), new Vector2(144, 144), Color.white, UiKit.Portrait);
            UiKit.Label("Heading", pause, left, mid, new Vector2(312, 168), new Vector2(540, 90), 68, UiKit.Ivory, TextAnchor.MiddleCenter, true, "잠시 멈춤");
            UiKit.Flourish(pause, left, new Vector2(312, 112), 380, UiKit.Gold);
            UiButton.Create(pause, left, new Vector2(122, 52), "계속하기", 38, () => ResumeRequested?.Invoke());
            UiButton.Create(pause, left, new Vector2(122, -18), "타이틀로", 32, () => TitleRequested?.Invoke());
            PauseLean = SettingsPanel.LeanButton(pause, left, new Vector2(122, -80));
#if !UNITY_WEBGL || UNITY_EDITOR
            UiButton.Create(pause, left, new Vector2(122, -142), "끝내기", 32, () => QuitRequested?.Invoke());
#endif
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            _titleDisplay = UiButton.Create(title, menu, new Vector2(-190, -360), "화면 전환", 28, SwitchDisplay);
            _pauseDisplay = UiButton.Create(pause, left, new Vector2(122, -202), "화면 전환", 28, SwitchDisplay);
#endif

            RectTransform results = UiKit.Stretch("Results", _canvas);
            _results = UiKit.Group(results.gameObject);
            UiKit.Image("Shade", results, left, left, Vector2.zero, new Vector2(1250, 2400), new Color(0.012f, 0.031f, 0.09f, 0.94f), UiKit.Fade);
            UiKit.Label("Heading", results, left, left, new Vector2(134, 270), new Vector2(1100, 130), 84, UiKit.Ivory, TextAnchor.MiddleLeft, true, "아침이 밝았다");
            UiKit.Flourish(results, left, new Vector2(340, 190), 470, UiKit.Gold);
            _resultNames = UiKit.Label("Names", results, left, left, new Vector2(138, 20), new Vector2(300, 280), 32, new Color(1, 0.957f, 0.863f, 0.82f), TextAnchor.MiddleLeft, false,
                "점수<size=46>\u200A</size>\n시간\n쓰러뜨린 적\n최고 연타\n완벽한 회피\n패링\n쓰러진 횟수");
            _resultNames.lineSpacing = 1.2f;
            _resultStats = UiKit.Label("Stats", results, left, left, new Vector2(372, 20), new Vector2(900, 280), 32, UiKit.Ivory, TextAnchor.MiddleLeft);
            _resultStats.lineSpacing = 1.2f;
            UiButton.Create(results, left, new Vector2(122, -210), "타이틀로", 38, () => TitleRequested?.Invoke());

            RectTransform black = UiKit.Stretch("Black", _canvas);
            _black = black.gameObject.AddComponent<Image>();
            _black.color = Color.black;
            _black.raycastTarget = false;
            Chat = new ChatBox(_canvas, Game.Config.chat);
        }

        public void Show(Panel panel)
        {
            Current = panel;
            Settings.Show(false);
            PauseLean.Caption = SettingsPanel.LeanCaption;
        }

        /// <summary>화면 전체가 하얗게 번쩍인다. 후처리가 없는 웹에서도 보인다.</summary>
        public void Flash(float strength) => _white.color = new Color(0.93f, 0.97f, 1, Mathf.Max(_white.color.a, strength));

        public void FadeTo(float black, float seconds)
        {
            _blackGoal = black;
            _blackSpeed = 1 / Mathf.Max(0.01f, seconds);
        }

        public void Banner(string title, string subtitle, float seconds, Color color, float height = 110, EnemyKind? portrait = null)
        {
            _bossPlate.gameObject.SetActive(portrait.HasValue);
            if (portrait.HasValue) _bossArt.sprite = UiKit.BossArt(portrait.Value);
            float x = portrait.HasValue ? -Mathf.Min(615, _canvas.rect.width * 0.29f) : 0;
            _banner.GetComponent<RectTransform>().anchoredPosition = new Vector2(x, height);
            _bannerTitle.fontSize = portrait.HasValue ? 66 : 84;
            _bannerTitle.text = title;
            _bannerTitle.color = color;
            _bannerSubtitle.text = subtitle;
            _bannerTime = 0;
            _bannerLength = seconds;
        }

        public void ShowChoice(List<UpgradeDefinition> offer)
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                if (i < offer.Count) _cards[i].Show(offer[i], i, Game.Run.Level(offer[i].kind));
                else _cards[i].gameObject.SetActive(false);
            }
            _choiceGoal = 1;
        }

        public void HideChoice(int chosen)
        {
            for (int i = 0; i < _cards.Length; i++)
                if (_cards[i].gameObject.activeSelf) _cards[i].Dismiss(i == chosen);
            _choiceGoal = 0;
        }

        public void ClearChoice()
        {
            foreach (UpgradeCard card in _cards) card.gameObject.SetActive(false);
            _choiceGoal = 0;
            _choice.alpha = 0;
        }

        public void SetResults(RunState run)
        {
            int seconds = Mathf.RoundToInt(run.PlayTime);
            _resultStats.text = $"<b><size=46>{run.Score:N0}</size>\n{seconds / 60}분 {seconds % 60:00}초\n{run.Kills}\n{run.BestChain}\n{run.PerfectDodges}\n{run.Parries}\n{run.Deaths}</b>";
        }

        public void Tick(float raw)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (Keyboard.current?.f11Key.wasPressedThisFrame == true) SwitchDisplay();
            if (_lastFull != Screen.fullScreen)
            {
                _lastFull = Screen.fullScreen;
                Debug.Log($"[Dawn] {Screen.fullScreenMode} {Screen.width}x{Screen.height}");
                string caption = Screen.fullScreen ? "창 모드  F11" : "전체 화면  F11";
                _titleDisplay.Caption = caption;
                _pauseDisplay.Caption = caption;
            }
#endif
            Color black = _black.color;
            black.a = Mathf.MoveTowards(black.a, _blackGoal, raw * _blackSpeed);
            _black.color = black;
            _black.enabled = black.a > 0;

            Color white = _white.color;
            white.a = Mathf.MoveTowards(white.a * Mathf.Exp(-17 * raw), 0, raw * 0.3f);
            _white.color = white;
            _white.enabled = white.a > 0;

            _letterbox = Mathf.MoveTowards(_letterbox, Letterbox ? 1 : 0, raw * 2.2f);
            float bar = Mathf.SmoothStep(0, 1, _letterbox) * 118;
            _barTop.rectTransform.sizeDelta = new Vector2(4000, bar);
            _barBottom.rectTransform.sizeDelta = new Vector2(4000, bar);

            _bannerTime += raw;
            float show = _bannerLength <= 0 ? 0 : Mathf.Min(Mathf.Clamp01(_bannerTime / 0.35f), Mathf.Clamp01((_bannerLength - _bannerTime) / 0.5f));
            _banner.alpha = show;
            float open = CombatMath.EaseOut(_bannerTime / 0.9f);
            _bannerLine.rectTransform.sizeDelta = new Vector2(420 * open, 3);
            if (_bossPlate.gameObject.activeSelf)
                _bossPlate.anchoredPosition = new Vector2(0, Mathf.Lerp(394, 342, open));
            _banner.transform.localScale = Vector3.one * Mathf.Lerp(1.07f, 1, open);

            _choice.alpha = Mathf.MoveTowards(_choice.alpha, _choiceGoal, raw * 4);
            _choice.blocksRaycasts = _choiceGoal > 0;
            _choice.interactable = _choiceGoal > 0;
            Panels(_title, Panel.Title, raw);
            Panels(_pause, Panel.Pause, raw * 2.5f);
            Panels(_results, Panel.Results, raw);
            TickReticle();

            Chat.Tick(raw);
            Hud.Tick(raw);
            Numbers.Tick(raw);
        }

        private void TickReticle()
        {
            Mouse mouse = Mouse.current;
            bool fighting = Game.Director.State == GameState.Fighting && Current == Panel.None && !Chat.Busy && mouse != null;
            _reticle.enabled = fighting && Game.Input is PlayerInput;
            Cursor.visible = !_reticle.enabled;
            if (!_reticle.enabled) return;
            Vector2 p = mouse.position.ReadValue();
            Vector2 size = _canvas.rect.size;
            _reticle.rectTransform.anchoredPosition = new Vector2(p.x / Screen.width * size.x, p.y / Screen.height * size.y);
            _reticle.rectTransform.localScale = Vector3.one * (mouse.leftButton.isPressed ? 0.8f : 1);
        }

        private void Panels(CanvasGroup group, Panel panel, float raw)
        {
            bool on = Current == panel;
            group.alpha = Mathf.MoveTowards(group.alpha, on ? 1 : 0, raw * 2.4f);
            group.blocksRaycasts = on;
            group.interactable = on;
            bool active = group.alpha > 0 || on;
            if (group.gameObject.activeSelf != active) group.gameObject.SetActive(active);
        }
    }
}
