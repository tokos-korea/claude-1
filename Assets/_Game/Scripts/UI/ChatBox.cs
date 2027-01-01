using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dawn
{
    /// <summary>Enter로 여는 채팅창. 열려 있거나 그림이 떠 있는 동안 게임은 멈춘다.</summary>
    public sealed class ChatBox
    {
        private readonly ChatSettings _settings;
        private readonly GameObject _blocker;
        private readonly GameObject _bar;
        private readonly Image _picture;
        private readonly RawImage _art;
        private readonly AspectRatioFitter _fit;
        private readonly Text _line;
        private readonly Text _sent;
        private Keyboard _keyboard;
        private string _text = "";
        private float _pictureLeft;
        private float _sentLeft;
        private float _blink;

        public bool Typing { get; private set; }
        public bool PictureShown => _pictureLeft > 0;
        public bool Busy => Typing || PictureShown;

        public ChatBox(Transform canvas, ChatSettings settings)
        {
            _settings = settings;
            Vector2 bottom = new Vector2(0.5f, 0), left = new Vector2(0, 0.5f);

            Image blocker = UiKit.Stretch("ChatBlocker", canvas).gameObject.AddComponent<Image>();
            blocker.color = Color.clear;
            _blocker = blocker.gameObject;

            _sent = UiKit.Label("ChatSent", canvas, bottom, bottom, new Vector2(0, 206), new Vector2(900, 44), 27, UiKit.Ivory, TextAnchor.MiddleCenter);
            _sent.supportRichText = false;

            Image bar = UiKit.Image("Chat", canvas, bottom, bottom, new Vector2(0, 138), new Vector2(760, 58), new Color(0.012f, 0.031f, 0.09f, 0.92f));
            _bar = bar.gameObject;
            UiKit.Image("Edge", bar.transform, left, left, Vector2.zero, new Vector2(4, 58), UiKit.Gold);
            _line = UiKit.Label("Line", bar.transform, left, left, new Vector2(22, 0), new Vector2(720, 50), 27, UiKit.Ivory, TextAnchor.MiddleLeft);
            _line.supportRichText = false;

            RectTransform picture = UiKit.Stretch("ChatPicture", canvas);
            _picture = picture.gameObject.AddComponent<Image>();
            RectTransform frame = UiKit.Stretch("Art", picture);
            _art = frame.gameObject.AddComponent<RawImage>();
            _art.raycastTarget = false;
            _fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            _fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            Refresh();
        }

        public void Open()
        {
            if (Busy) return;
            Typing = true;
            _text = "";
            _blink = 0;
            _keyboard = Keyboard.current;
            if (_keyboard != null) _keyboard.onTextInput += Type;
            Refresh();
        }

        public void Close()
        {
            Typing = false;
            if (_keyboard != null) _keyboard.onTextInput -= Type;
            _keyboard = null;
            Refresh();
        }

        public void Type(char c)
        {
            if (!Typing || char.IsControl(c) || _text.Length >= _settings.maxLength) return;
            _text += c;
        }

        public void Submit()
        {
            string said = _text.Trim();
            Close();
            if (said.Length == 0) return;
            _sent.text = said;
            _sentLeft = _settings.messageTime;
            foreach (ChatSecret secret in _settings.secrets)
                if (string.Equals(said, secret.word, System.StringComparison.OrdinalIgnoreCase)) ShowPicture(secret);
            Refresh();
        }

        private void ShowPicture(ChatSecret secret)
        {
            _pictureLeft = _settings.secretTime;
            _picture.color = secret.background;
            _art.texture = secret.image;
            _fit.aspectRatio = (float)secret.image.width / secret.image.height;
        }

        public void Tick(float raw)
        {
            if (PictureShown)
            {
                _pictureLeft -= raw;
                if (!PictureShown) Refresh();
                return;
            }
            _sentLeft -= raw;
            _sent.enabled = _sentLeft > 0;
            if (Game.Input is PlayerInput) ReadKeys();
            if (!Typing) return;
            _blink += raw;
            _line.text = _text + (Mathf.Repeat(_blink, 1) < 0.55f ? "|" : "");
        }

        private void ReadKeys()
        {
            Keyboard key = Keyboard.current;
            if (key == null) return;
            bool enter = (key.enterKey.wasPressedThisFrame && !key.altKey.isPressed) || key.numpadEnterKey.wasPressedThisFrame;
            if (!Typing)
            {
                if (enter) Open();
                return;
            }
            if (enter) Submit();
            else if (key.escapeKey.wasPressedThisFrame) Close();
            else if (key.backspaceKey.wasPressedThisFrame && _text.Length > 0) _text = _text.Substring(0, _text.Length - 1);
        }

        private void Refresh()
        {
            _blocker.SetActive(Busy);
            _bar.SetActive(Typing);
            _picture.gameObject.SetActive(PictureShown);
        }
    }
}
