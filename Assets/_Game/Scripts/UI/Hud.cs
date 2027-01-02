using UnityEngine;
using UnityEngine.UI;

namespace Dawn
{
    public sealed class Hud
    {
        private const float BarWidth = 372;
        private const float CellGap = 12;
        private const int MaxOwned = 27;
        private const int OwnedPerRow = 9;
        private const float SpellGap = 116;

        private readonly CanvasGroup _group;
        private readonly Image[] _cells;
        private readonly Image[] _cellFlash;
        private readonly Image _healthGlow;
        private readonly Image _shield;
        private readonly Image[] _spellPlate;
        private readonly Image[] _spellBack;
        private readonly Image[] _spellFill;
        private readonly Text[] _spellText;
        private readonly Text[] _spellLevel;
        private readonly Text[] _spellKey;
        private readonly float[] _spellDenied;
        private int _phoenixIcon = -1;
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
        private const string MoveHint = "이동 <b>WASD</b>     공격 <b>왼쪽 클릭</b>     회피 <b>Space</b>     마법 <b>Q E R</b>     새벽빛 <b>오른쪽 클릭</b>";
        private const string ParryHint = "패링 <b>F</b>     보스의 공격이 닿기 바로 직전에 누르세요";

        private readonly CanvasGroup _hint;
        private readonly Text _hintText;
        private readonly RectTransform _corner;
        private float _shownScore;
        private float _chainPop;
        private int _lastChain;
        private float _hurt;
        private int _healthShown;
        private int _scoreShown = -1;
        private bool _readyShown;

        private readonly Image _bossArt;
        private Enemy _boss;
        public Enemy Boss
        {
            get => _boss;
            set
            {
                _boss = value;
                if (value != null) _bossArt.sprite = UiKit.BossArt(value.Kind);
            }
        }
        public bool Visible { get; set; }
        public bool HintVisible { get; set; }

        public Hud(Transform canvas)
        {
            RectTransform root = UiKit.Stretch("Hud", canvas);
            _group = UiKit.Group(root.gameObject);
            for (int i = 0; i < _digits.Length; i++) _digits[i] = i.ToString();
            Vector2 bl = Vector2.zero, tl = new Vector2(0, 1), tr = Vector2.one, left = new Vector2(0, 0.5f);

            Vector2 mid = Vector2.one / 2;
            var shadow = new Color(0.004f, 0.02f, 0.065f, 0.87f);
            UiKit.Image("Dusk", root, bl, bl, new Vector2(-680, -385), new Vector2(1640, 915), shadow, UiKit.Soft);
            UiKit.Image("PlaceShade", root, tl, tl, new Vector2(-450, 250), new Vector2(1080, 570), shadow, UiKit.Soft);
            UiKit.Image("ScoreShade", root, tr, tr, new Vector2(357, 224), new Vector2(830, 570), shadow, UiKit.Soft);
            UiKit.Image("Sun", root, tl, mid, new Vector2(55, -78), new Vector2(38, 62), UiKit.Gold, UiKit.Star);
            _corner = UiKit.Rect("Vitals", root, bl, bl, new Vector2(56, 48), new Vector2(BarWidth, 120));
            _healthGlow = UiKit.Image("HealthGlow", _corner, bl, left, new Vector2(-40, 74), new Vector2(BarWidth + 80, 110), new Color(1, 0.3f, 0.25f, 0), UiKit.Soft);
            int hearts = Game.Config.player.hearts;
            _cells = new Image[hearts];
            _cellFlash = new Image[hearts];
            float cell = (BarWidth - CellGap * (hearts - 1)) / hearts;
            for (int i = 0; i < hearts; i++)
            {
                float x = i * (cell + CellGap);
                UiKit.Image("CellBack", _corner, bl, left, new Vector2(x - 4, 74), new Vector2(cell + 8, 38), new Color(0.03f, 0.03f, 0.06f, 0.82f), UiKit.Facet);
                UiKit.Image("CellEmpty", _corner, bl, left, new Vector2(x, 74), new Vector2(cell, 30), new Color(1, 0.36f, 0.3f, 0.13f), UiKit.Facet);
                _cells[i] = UiKit.Image("Cell", _corner, bl, left, new Vector2(x, 74), new Vector2(cell, 30), UiKit.Gold, UiKit.Facet);
                _cellFlash[i] = UiKit.Image("CellFlash", _corner, bl, Vector2.one / 2, new Vector2(x + cell / 2, 74), new Vector2(cell, 30), Color.clear);
            }
            _shield = UiKit.Image("Shield", _corner, bl, Vector2.one / 2, new Vector2(BarWidth + 34, 74), new Vector2(46, 46), Color.clear);
            _shield.sprite = UiKit.Icon(UpgradeKind.Shield);
            _shield.type = UnityEngine.UI.Image.Type.Filled;
            _shield.fillMethod = UnityEngine.UI.Image.FillMethod.Vertical;

            int slots = Game.Config.magic.maxSpells;
            _spellPlate = new Image[slots];
            _spellBack = new Image[slots];
            _spellFill = new Image[slots];
            _spellText = new Text[slots];
            _spellLevel = new Text[slots];
            _spellKey = new Text[slots];
            _spellDenied = new float[slots];
            for (int i = 0; i < slots; i++)
            {
                var at = new Vector2(44 + i * SpellGap, 172);
                _spellPlate[i] = UiKit.Image("SpellPlate", _corner, bl, mid, at, new Vector2(90, 90), Color.clear);
                UiKit.Image("SpellSeat", _corner, bl, mid, at, new Vector2(82, 82), new Color(0.03f, 0.05f, 0.11f, 0.95f));
                _spellBack[i] = UiKit.Image("SpellBack", _corner, bl, mid, at, new Vector2(80, 80), Color.clear);
                _spellFill[i] = UiKit.Image("SpellFill", _corner, bl, mid, at, new Vector2(80, 80), Color.clear);
                _spellFill[i].type = UnityEngine.UI.Image.Type.Filled;
                _spellFill[i].fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
                _spellFill[i].fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
                _spellText[i] = UiKit.Label("SpellTime", _corner, bl, mid, at, new Vector2(80, 50), 38, UiKit.Ivory, TextAnchor.MiddleCenter, true);
                _spellLevel[i] = UiKit.Label("SpellLevel", _corner, bl, mid, at + new Vector2(0, -56), new Vector2(90, 24), 13, UiKit.Ivory, TextAnchor.MiddleCenter, true);
                Vector2 badge = at + new Vector2(-40, 42);
                UiKit.Image("KeyFrame", _corner, bl, mid, badge, new Vector2(56, 56), UiKit.Gold, UiKit.Diamond);
                UiKit.Image("KeySeat", _corner, bl, mid, badge, new Vector2(49, 49), UiKit.Ink, UiKit.Diamond);
                _spellKey[i] = UiKit.Label("SpellKey", _corner, bl, mid, badge, new Vector2(48, 40), 23, UiKit.Ivory, TextAnchor.MiddleCenter, true, UpgradeText.SpellKeys[i]);
            }

            Vector2 br = new Vector2(1, 0);
            for (int i = 0; i < MaxOwned; i++)
            {
                var at = new Vector2(-78 - i % OwnedPerRow * 58, 76 + i / OwnedPerRow * 72);
                _ownedIcons[i] = UiKit.Image("Owned", root, br, Vector2.one / 2, at, new Vector2(49, 49), Color.clear);
                _ownedLevels[i] = UiKit.Label("OwnedLevel", root, br, Vector2.one / 2, at + new Vector2(0, -34), new Vector2(58, 24), 13, UiKit.Ivory, TextAnchor.MiddleCenter, true);
                _ownedLevels[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            UiKit.Image("BurstBack", _corner, bl, left, new Vector2(-3, 40), new Vector2(BarWidth * 0.72f + 6, 13), new Color(0.03f, 0.03f, 0.06f, 0.78f));
            _burst = UiKit.Image("Burst", _corner, bl, left, new Vector2(0, 40), new Vector2(0, 7), new Color(0.62f, 0.88f, 1));
            _burstText = UiKit.Label("BurstText", _corner, bl, left, new Vector2(BarWidth * 0.72f + 16, 40), new Vector2(320, 34), 21, new Color(0.75f, 0.92f, 1), TextAnchor.MiddleLeft, true);
            for (int i = 0; i < _dashes.Length; i++)
                _dashes[i] = UiKit.Image("Dash", _corner, bl, Vector2.one / 2, new Vector2(9 + i * 28, 10), new Vector2(20, 20), UiKit.Ivory, UiKit.Diamond);

            _place = UiKit.Label("Place", root, tl, tl, new Vector2(87, -40), new Vector2(700, 40), 28, UiKit.Ivory, TextAnchor.UpperLeft, true);
            _place.font = UiKit.Display;
            _wave = UiKit.Label("Wave", root, tl, tl, new Vector2(89, -83), new Vector2(700, 36), 22, new Color(1, 0.957f, 0.863f, 0.75f), TextAnchor.UpperLeft);

            _score = UiKit.Label("Score", root, tr, tr, new Vector2(-56, -40), new Vector2(500, 50), 38, UiKit.Ivory, TextAnchor.UpperRight, true);
            _chain = UiKit.Label("Chain", root, tr, tr, new Vector2(-56, -90), new Vector2(500, 40), 25, UiKit.Gold, TextAnchor.UpperRight, true);
            _chainBar = UiKit.Image("ChainBar", root, tr, tr, new Vector2(-56, -128), new Vector2(180, 4), UiKit.Gold);

            Vector2 top = new Vector2(0.5f, 1);
            RectTransform boss = UiKit.Rect("Boss", root, top, top, new Vector2(0, -20), new Vector2(860, 80));
            _bossGroup = UiKit.Group(boss.gameObject);
            UiKit.Image("Shadow", boss, mid, mid, Vector2.zero, new Vector2(1340, 228), shadow, UiKit.Soft);
            foreach (int side in new[] { -1, 1 })
                UiKit.Image("Seal", boss, mid, mid, new Vector2(448 * side, -22), new Vector2(27, 37), UiKit.Gold, UiKit.Star);
            _bossName = UiKit.Label("Name", boss, top, top, Vector2.zero, new Vector2(860, 42), 30, UiKit.Ivory, TextAnchor.UpperCenter, true);
            UiKit.Image("Bezel", boss, mid, mid, new Vector2(-507, -8), Vector2.one * 90, UiKit.Gold);
            _bossArt = UiKit.Image("BossFace", boss, mid, mid, new Vector2(-507, -8), Vector2.one * 86, Color.white);
            UiKit.Image("Back", boss, new Vector2(0, 0), left, new Vector2(-3, 18), new Vector2(866, 20), new Color(0.03f, 0.03f, 0.06f, 0.8f));
            _bossLag = UiKit.Image("Lag", boss, new Vector2(0, 0), left, new Vector2(0, 18), new Vector2(860, 14), new Color(1, 0.9f, 0.7f, 0.8f));
            _bossBar = UiKit.Image("Bar", boss, new Vector2(0, 0), left, new Vector2(0, 18), new Vector2(860, 14), new Color(0.89f, 0.22f, 0.32f));
            UiKit.Image("Half", boss, new Vector2(0.5f, 0), Vector2.one / 2, new Vector2(0, 18), new Vector2(12, 12), UiKit.Ivory, UiKit.Diamond);

            Vector2 bottom = new Vector2(0.5f, 0);
            RectTransform hint = UiKit.Rect("Hint", root, bottom, bottom, new Vector2(0, 66), new Vector2(1000, 44));
            _hint = UiKit.Group(hint.gameObject);
            UiKit.Image("Back", hint, Vector2.one / 2, Vector2.one / 2, Vector2.zero, new Vector2(1100, 110), new Color(0, 0, 0, 0.6f), UiKit.Soft);
            _hintText = UiKit.Label("Text", hint, Vector2.one / 2, Vector2.one / 2, Vector2.zero, new Vector2(1000, 44), 25, UiKit.Ivory, TextAnchor.MiddleCenter, false, MoveHint);
        }

        /// <summary>아래쪽 조작 안내를 띄운다.</summary>
        public void ShowHint(bool parry)
        {
            _hintText.text = parry ? ParryHint : MoveHint;
            HintVisible = true;
        }

        public void SetPlace(string place, string wave)
        {
            _place.text = place;
            _wave.text = wave;
        }

        public void OnPlayerHurt() => _hurt = 1;

        /// <summary>빈 칸이거나 아직 준비되지 않은 마법을 눌렀다.</summary>
        public void OnSpellDenied(int slot)
        {
            if (slot < _spellDenied.Length) _spellDenied[slot] = 1;
        }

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
            TickMagic(run, raw);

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

        private void TickMagic(RunState run, float raw)
        {
            ShieldAbility shield = Game.Magic.Shield;
            _shield.color = shield.Owned ? new Color(1, 0.93f, 0.72f, shield.Ready ? 1 : 0.4f) : Color.clear;
            _shield.fillAmount = shield.Charge;

            for (int slot = 0; slot < _spellPlate.Length; slot++)
            {
                Spell spell = Game.Magic.SpellAt(slot);
                bool ready = spell != null && spell.Ready;
                _spellDenied[slot] = Mathf.MoveTowards(_spellDenied[slot], 0, raw * 4);
                _spellPlate[slot].color = Color.Lerp(ready ? UiKit.Gold : new Color(0.16f, 0.21f, 0.31f, 0.95f), UiKit.Danger, _spellDenied[slot]);
                _spellKey[slot].color = ready ? UiKit.Ivory : new Color(1, 0.957f, 0.863f, 0.7f);
                string text = "";
                if (spell == null) _spellBack[slot].color = _spellFill[slot].color = Color.clear;
                else
                {
                    Color color = Game.Config.Upgrade(spell.Kind).color;
                    _spellBack[slot].sprite = _spellFill[slot].sprite = UiKit.Icon(spell.Kind);
                    _spellBack[slot].color = new Color(0.29f, 0.33f, 0.4f);
                    _spellFill[slot].color = ready ? Color.white : new Color(color.r, color.g, color.b, 0.55f);
                    _spellFill[slot].fillAmount = spell.Charge;
                    int left = Mathf.CeilToInt(spell.SecondsLeft);
                    text = ready ? "" : left < _digits.Length ? _digits[left] : "";
                }
                if (_spellText[slot].text != text) _spellText[slot].text = text;
            }

            if (_phoenixIcon >= 0) _ownedIcons[_phoenixIcon].color = Game.Magic.Phoenix.Ready ? Color.white : new Color(0.4f, 0.42f, 0.5f, 0.7f);
            int total = 0;
            foreach (UpgradeDefinition upgrade in run.Owned) total += run.Level(upgrade.kind);
            if (total == _ownedShown) return;
            _ownedShown = total;
            _phoenixIcon = -1;
            for (int i = 0; i < _spellLevel.Length; i++)
            {
                UpgradeDefinition upgrade = run.SpellAt(i);
                _spellLevel[i].text = upgrade != null ? new string('●', run.Level(upgrade.kind)) : "";
                if (upgrade != null) _spellLevel[i].color = upgrade.color;
            }
            int icon = 0;
            foreach (UpgradeDefinition upgrade in run.Owned)
            {
                if (upgrade.slot == UpgradeSlot.Spell || icon >= MaxOwned) continue;
                if (upgrade.kind == UpgradeKind.Phoenix) _phoenixIcon = icon;
                _ownedIcons[icon].sprite = UiKit.Icon(upgrade.kind);
                _ownedIcons[icon].color = Color.white;
                _ownedLevels[icon].text = new string('●', run.Level(upgrade.kind));
                _ownedLevels[icon].color = upgrade.color;
                icon++;
            }
            for (; icon < MaxOwned; icon++)
            {
                _ownedIcons[icon].color = Color.clear;
                _ownedLevels[icon].text = "";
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
