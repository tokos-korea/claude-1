using UnityEngine;
using UnityEngine.UI;

namespace Dawn
{
    public sealed class Hud
    {
        private const float BarWidth = 372;
        private const float CellGap = 12;
        private const int MaxOwned = 16;

        private readonly CanvasGroup _group;
        private readonly Image[] _cells;
        private readonly Image[] _cellFlash;
        private readonly Image _healthGlow;
        private readonly Image _shield;
        private readonly Image[] _spellPlate = new Image[4];
        private readonly Image[] _spellBack = new Image[4];
        private readonly Image[] _spellFill = new Image[4];
        private readonly Text[] _spellText = new Text[4];
        private readonly Text _spellKey;
        private readonly Image[] _ownedIcons = new Image[MaxOwned];
        private readonly Text[] _ownedLevels = new Text[MaxOwned];
        private readonly string[] _digits = new string[31];
        private int _ownedShown = -1;
        private readonly Image _burst;
        private readonly Text _burstText;
        private readonly Image[] _dashes = new Image[6];
        private readonly Text _place;
        private readonly Text _wave;
        private readonly Text _score;
        private readonly Text _chain;
        private readonly Image _chainBar;
        private readonly CanvasGroup _bossGroup;
        private readonly Text _bossName;
        private readonly Image _bossBar;
        private readonly Image _bossLag;
        private readonly CanvasGroup _hint;
        private readonly RectTransform _corner;
        private float _shownScore;
        private float _chainPop;
        private int _lastChain;
        private float _hurt;
        private int _healthShown;
        private int _scoreShown = -1;
        private bool _readyShown;

        public Enemy Boss { get; set; }
        public bool Visible { get; set; }
        public bool HintVisible { get; set; }

        public Hud(Transform canvas)
        {
            RectTransform root = UiKit.Stretch("Hud", canvas);
            _group = UiKit.Group(root.gameObject);
            for (int i = 0; i < _digits.Length; i++) _digits[i] = i.ToString();
            Vector2 bl = Vector2.zero, tl = new Vector2(0, 1), tr = Vector2.one, left = new Vector2(0, 0.5f);

            _corner = UiKit.Rect("Vitals", root, bl, bl, new Vector2(56, 48), new Vector2(BarWidth, 120));
            _healthGlow = UiKit.Image("HealthGlow", _corner, bl, left, new Vector2(-40, 74), new Vector2(BarWidth + 80, 110), new Color(1, 0.3f, 0.25f, 0), UiKit.Soft);
            int hearts = Game.Config.player.hearts;
            _cells = new Image[hearts];
            _cellFlash = new Image[hearts];
            float cell = (BarWidth - CellGap * (hearts - 1)) / hearts;
            for (int i = 0; i < hearts; i++)
            {
                float x = i * (cell + CellGap);
                UiKit.Image("CellBack", _corner, bl, left, new Vector2(x - 4, 74), new Vector2(cell + 8, 38), new Color(0.03f, 0.03f, 0.06f, 0.82f));
                UiKit.Image("CellEmpty", _corner, bl, left, new Vector2(x, 74), new Vector2(cell, 30), new Color(1, 0.36f, 0.3f, 0.13f));
                _cells[i] = UiKit.Image("Cell", _corner, bl, left, new Vector2(x, 74), new Vector2(cell, 30), UiKit.Gold);
                _cellFlash[i] = UiKit.Image("CellFlash", _corner, bl, Vector2.one / 2, new Vector2(x + cell / 2, 74), new Vector2(cell, 30), Color.clear);
            }
            _shield = UiKit.Image("Shield", _corner, bl, Vector2.one / 2, new Vector2(BarWidth + 34, 74), new Vector2(46, 46), Color.clear);
            _shield.sprite = UiKit.Icon(UpgradeKind.Shield);
            _shield.type = UnityEngine.UI.Image.Type.Filled;
            _shield.fillMethod = UnityEngine.UI.Image.FillMethod.Vertical;

            _spellKey = UiKit.Label("SpellKey", _corner, bl, left, new Vector2(0, 156), new Vector2(48, 60), 40, UiKit.Ivory, TextAnchor.MiddleLeft, true, "E");
            for (int i = 0; i < _spellBack.Length; i++)
            {
                var at = new Vector2(88 + i * 98, 156);
                Image plate = UiKit.Image("SpellPlate", _corner, bl, Vector2.one / 2, at, new Vector2(86, 86), new Color(0.04f, 0.05f, 0.09f, 0));
                _spellPlate[i] = plate;
                _spellBack[i] = UiKit.Image("SpellBack", _corner, bl, Vector2.one / 2, at, new Vector2(70, 70), Color.clear);
                _spellFill[i] = UiKit.Image("SpellFill", _corner, bl, Vector2.one / 2, at, new Vector2(70, 70), Color.clear);
                _spellFill[i].type = UnityEngine.UI.Image.Type.Filled;
                _spellFill[i].fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
                _spellFill[i].fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
                _spellText[i] = UiKit.Label("SpellTime", _corner, bl, Vector2.one / 2, at, new Vector2(80, 50), 36, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            }

            Vector2 br = new Vector2(1, 0);
            for (int i = 0; i < MaxOwned; i++)
            {
                var at = new Vector2(-78 - i % 8 * 58, 76 + i / 8 * 72);
                _ownedIcons[i] = UiKit.Image("Owned", root, br, Vector2.one / 2, at, new Vector2(42, 42), Color.clear);
                _ownedLevels[i] = UiKit.Label("OwnedLevel", root, br, Vector2.one / 2, at + new Vector2(0, -32), new Vector2(60, 24), 17, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            }
            UiKit.Image("BurstBack", _corner, bl, left, new Vector2(-3, 40), new Vector2(BarWidth * 0.72f + 6, 13), new Color(0.03f, 0.03f, 0.06f, 0.78f));
            _burst = UiKit.Image("Burst", _corner, bl, left, new Vector2(0, 40), new Vector2(0, 7), new Color(0.62f, 0.88f, 1));
            _burstText = UiKit.Label("BurstText", _corner, bl, left, new Vector2(BarWidth * 0.72f + 16, 40), new Vector2(320, 34), 21, new Color(0.75f, 0.92f, 1), TextAnchor.MiddleLeft, true);
            for (int i = 0; i < _dashes.Length; i++)
                _dashes[i] = UiKit.Image("Dash", _corner, bl, Vector2.one / 2, new Vector2(9 + i * 28, 10), new Vector2(20, 20), UiKit.Ivory, UiKit.Diamond);

            _place = UiKit.Label("Place", root, tl, tl, new Vector2(56, -44), new Vector2(700, 40), 28, UiKit.Ivory, TextAnchor.UpperLeft, true);
            _wave = UiKit.Label("Wave", root, tl, tl, new Vector2(56, -84), new Vector2(700, 36), 22, new Color(1, 0.957f, 0.863f, 0.75f), TextAnchor.UpperLeft);

            _score = UiKit.Label("Score", root, tr, tr, new Vector2(-56, -40), new Vector2(500, 50), 38, UiKit.Ivory, TextAnchor.UpperRight, true);
            _chain = UiKit.Label("Chain", root, tr, tr, new Vector2(-56, -90), new Vector2(500, 40), 25, UiKit.Gold, TextAnchor.UpperRight, true);
            _chainBar = UiKit.Image("ChainBar", root, tr, tr, new Vector2(-56, -128), new Vector2(180, 4), UiKit.Gold);

            Vector2 top = new Vector2(0.5f, 1);
            RectTransform boss = UiKit.Rect("Boss", root, top, top, new Vector2(0, -52), new Vector2(860, 80));
            _bossGroup = UiKit.Group(boss.gameObject);
            _bossName = UiKit.Label("Name", boss, top, top, Vector2.zero, new Vector2(860, 42), 30, UiKit.Ivory, TextAnchor.UpperCenter, true);
            UiKit.Image("Back", boss, new Vector2(0, 0), left, new Vector2(-3, 18), new Vector2(866, 20), new Color(0.03f, 0.03f, 0.06f, 0.8f));
            _bossLag = UiKit.Image("Lag", boss, new Vector2(0, 0), left, new Vector2(0, 18), new Vector2(860, 14), new Color(1, 0.9f, 0.7f, 0.8f));
            _bossBar = UiKit.Image("Bar", boss, new Vector2(0, 0), left, new Vector2(0, 18), new Vector2(860, 14), new Color(0.95f, 0.24f, 0.27f));
            UiKit.Image("Half", boss, new Vector2(0.5f, 0), Vector2.one / 2, new Vector2(0, 18), new Vector2(12, 12), UiKit.Ivory, UiKit.Diamond);

            Vector2 bottom = new Vector2(0.5f, 0);
            RectTransform hint = UiKit.Rect("Hint", root, bottom, bottom, new Vector2(0, 66), new Vector2(1000, 44));
            _hint = UiKit.Group(hint.gameObject);
            UiKit.Image("Back", hint, Vector2.one / 2, Vector2.one / 2, Vector2.zero, new Vector2(1100, 110), new Color(0, 0, 0, 0.6f), UiKit.Soft);
            UiKit.Label("Text", hint, Vector2.one / 2, Vector2.one / 2, Vector2.zero, new Vector2(1000, 44), 25, UiKit.Ivory, TextAnchor.MiddleCenter, false,
                "이동 <b>WASD</b>     공격 <b>왼쪽 클릭</b>     회피 <b>Space</b>     마법 <b>E</b>     새벽빛 <b>오른쪽 클릭</b>");
        }

        public void SetPlace(string place, string wave)
        {
            _place.text = place;
            _wave.text = wave;
        }

        public void OnPlayerHurt() => _hurt = 1;

        public void Snap()
        {
            _shownScore = Game.Run.Score;
            _healthShown = Mathf.RoundToInt(Game.Player.Health.Current);
        }

        public void Tick(float raw)
        {
            _group.alpha = Mathf.MoveTowards(_group.alpha, Visible ? 1 : 0, raw * 3.5f);
            if (_group.alpha <= 0) return;
            PlayerController player = Game.Player;
            RunState run = Game.Run;

            int health = Mathf.RoundToInt(player.Health.Current);
            for (int i = Mathf.Min(health, _healthShown); i < Mathf.Max(health, _healthShown) && i < _cells.Length; i++)
                _cellFlash[i].color = health < _healthShown ? new Color(1, 0.4f, 0.3f, 1) : new Color(1, 0.95f, 0.8f, 1);
            _healthShown = health;
            bool low = health <= 1;
            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i].enabled = i < health;
                _cells[i].color = low ? UiKit.Danger : UiKit.Gold;
                Color flash = _cellFlash[i].color;
                flash.a = Mathf.MoveTowards(flash.a, 0, raw * 1.8f);
                _cellFlash[i].color = flash;
                _cellFlash[i].rectTransform.localScale = Vector3.one * (1 + (1 - flash.a) * 0.7f);
            }
            _hurt = Mathf.MoveTowards(_hurt, 0, raw * 2.4f);
            _healthGlow.color = new Color(1, 0.3f, 0.25f, Mathf.Max(_hurt * 0.7f, low ? 0.2f + 0.14f * Mathf.Sin(Time.unscaledTime * 6) : 0));
            _corner.anchoredPosition = new Vector2(56 + Mathf.Sin(_hurt * 40) * _hurt * 11, 48);
            TickMagic(run);

            SetWidth(_burst, BarWidth * 0.72f * player.BurstRatio);
            bool ready = player.BurstReady;
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 7);
            _burst.color = ready ? Color.Lerp(new Color(0.62f, 0.88f, 1), Color.white, pulse) : new Color(0.42f, 0.68f, 0.9f);
            if (ready != _readyShown)
            {
                _readyShown = ready;
                _burstText.text = ready ? "새벽빛  오른쪽 클릭" : "";
            }
            _burstText.color = new Color(0.8f, 0.94f, 1, pulse);

            for (int i = 0; i < _dashes.Length; i++)
            {
                bool used = i < player.MaxDashes;
                _dashes[i].enabled = used;
                if (!used) continue;
                float fill = Mathf.Clamp01(player.DashEnergy - i);
                _dashes[i].color = new Color(1, 0.957f, 0.863f, fill >= 1 ? 1 : 0.2f + fill * 0.25f);
                _dashes[i].rectTransform.localScale = Vector3.one * (fill >= 1 ? 1 : 0.55f + fill * 0.3f);
            }

            _shownScore = Mathf.MoveTowards(_shownScore, run.Score, Mathf.Max(400, (run.Score - _shownScore) * 6) * raw);
            int score = Mathf.RoundToInt(_shownScore);
            if (score != _scoreShown)
            {
                _scoreShown = score;
                _score.text = score.ToString("N0");
            }
            if (run.Chain != _lastChain)
            {
                if (run.Chain > _lastChain) _chainPop = 1;
                _lastChain = run.Chain;
                _chain.text = run.Chain > 1 ? $"{run.Chain} 연타   ×{run.Multiplier}" : "";
            }
            _chainPop = Mathf.MoveTowards(_chainPop, 0, raw * 6);
            _chain.rectTransform.localScale = Vector3.one * (1 + _chainPop * 0.16f);
            SetWidth(_chainBar, run.Chain > 1 ? 180 * run.ChainRatio : 0);

            bool showBoss = Boss != null && !Boss.Health.Dead;
            _bossGroup.alpha = Mathf.MoveTowards(_bossGroup.alpha, showBoss ? 1 : 0, raw * 2);
            if (Boss != null)
            {
                _bossName.text = Boss.Name;
                SetWidth(_bossBar, 860 * Boss.Health.Ratio);
                SetWidth(_bossLag, Mathf.Max(860 * Boss.Health.Ratio, Mathf.Lerp(_bossLag.rectTransform.sizeDelta.x, 860 * Boss.Health.Ratio, 1 - Mathf.Exp(-3 * raw))));
            }
            _hint.alpha = Mathf.MoveTowards(_hint.alpha, HintVisible ? 1 : 0, raw * 1.5f);
        }

        private void TickMagic(RunState run)
        {
            ShieldAbility shield = Game.Magic.Shield;
            _shield.color = shield.Owned ? new Color(1, 0.93f, 0.72f, shield.Ready ? 1 : 0.4f) : Color.clear;
            _shield.fillAmount = shield.Charge;

            Spell next = Game.Magic.Next;
            int slot = 0;
            foreach (Spell spell in Game.Magic.Spells)
            {
                if (!spell.Owned) continue;
                Color color = Game.Config.Upgrade(spell.Kind).color;
                bool chosen = spell == next;
                _spellBack[slot].sprite = _spellFill[slot].sprite = UiKit.Icon(spell.Kind);
                _spellPlate[slot].color = new Color(0.04f, 0.05f, 0.09f, 0.6f);
                _spellBack[slot].color = new Color(color.r, color.g, color.b, 0.25f);
                _spellFill[slot].color = spell.Ready ? color : new Color(color.r, color.g, color.b, 0.4f);
                _spellFill[slot].fillAmount = spell.Charge;
                _spellBack[slot].rectTransform.localScale = _spellFill[slot].rectTransform.localScale = Vector3.one * (chosen ? 1.12f : 0.86f);
                int left = Mathf.CeilToInt(spell.SecondsLeft);
                string text = spell.Ready ? "" : left < _digits.Length ? _digits[left] : "";
                if (_spellText[slot].text != text) _spellText[slot].text = text;
                slot++;
            }
            for (; slot < _spellBack.Length; slot++)
            {
                _spellPlate[slot].color = _spellBack[slot].color = _spellFill[slot].color = Color.clear;
                if (_spellText[slot].text != "") _spellText[slot].text = "";
            }
            _spellKey.color = next != null ? UiKit.Ivory : new Color(1, 0.957f, 0.863f, 0.35f);

            int total = 0;
            foreach (UpgradeDefinition upgrade in run.Owned) total += run.Level(upgrade.kind);
            if (total == _ownedShown) return;
            _ownedShown = total;
            for (int i = 0; i < MaxOwned; i++)
            {
                bool used = i < run.Owned.Count;
                _ownedIcons[i].color = used ? run.Owned[i].color : Color.clear;
                _ownedLevels[i].text = used ? new string('●', run.Level(run.Owned[i].kind)) : "";
                if (!used) continue;
                _ownedIcons[i].sprite = UiKit.Icon(run.Owned[i].kind);
                _ownedLevels[i].color = run.Owned[i].color;
            }
        }

        private static void SetWidth(Image image, float width)
        {
            Vector2 size = image.rectTransform.sizeDelta;
            size.x = width;
            image.rectTransform.sizeDelta = size;
        }
    }
}
