using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Dawn
{
    /// <summary>게임의 시작점. 모든 부분을 만들고, 정해진 순서로 갱신하고, 장면의 흐름을 이끈다.</summary>
    public sealed class GameDirector : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Light sun;

        private IslandBuilder _island;
        private bool _trapsArmed;
        private bool _paused;
        private System.Random _random;
        private Coroutine _flow;
        private ChapterDefinition _chapter;
        private bool _playerDown;
        private bool _bossDefeated;
        private bool _startPressed;
        private bool _titlePressed;
        private int _choice = -1;
        private bool _waveEnding;
        private int _startWave;
        private float _captureTimer;
        private int _captureIndex;
        private int _captureFrames;
        private int _frames;
        private int _slowFrames;
        private float _frameSum;
        private float _clock;

        public GameState State { get; private set; } = GameState.Loading;
        public int ChapterIndex { get; private set; }
        public int WaveIndex { get; private set; }
        /// <summary>적의 공격 패턴 단계.</summary>
        public int Threat => _chapter != null ? _chapter.threat : 1;
        public float AttackRate => _chapter != null ? _chapter.attackRate : 1;
        public float EnemyHealth => _chapter != null ? _chapter.enemyHealth : 1;
        public int MaxAttackers => _chapter != null ? _chapter.maxAttackers : 1;
        /// <summary>처음부터 엔딩까지 끝낸 횟수.</summary>
        public int Completions { get; private set; }
        public Color Accent
        {
            get
            {
                Color c = _chapter != null ? _chapter.palette.accent : Color.white;
                float peak = Mathf.Max(c.maxColorComponent, 0.01f);
                return new Color(c.r / peak, c.g / peak, c.b / peak, 0.8f);
            }
        }

        private void Awake()
        {
            DevOptions.ReadCommandLine();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // Respect explicit window flags used by capture and automated runs.
            if (!DevOptions.Autoplay && !System.Array.Exists(System.Environment.GetCommandLineArgs(),
                arg => arg.StartsWith("-screen-", System.StringComparison.OrdinalIgnoreCase) || arg == "-popupwindow"))
                GameUi.SetFullscreen(true);
#endif
            if (DevOptions.Fast)
            {
                Time.captureDeltaTime = 1f / 30;
                QualitySettings.vSyncCount = 0;
                AudioListener.volume = 0;
            }
            Application.targetFrameRate = DevOptions.Autoplay && Time.captureDeltaTime > 0 ? -1 : 60;
            _random = new System.Random(DevOptions.Autoplay ? DevOptions.Seed : System.Environment.TickCount);
            if (DevOptions.Autoplay) UnityEngine.Random.InitState(DevOptions.Seed);

            Transform root = transform;
            Game.Clear();
            Game.Config = config;
            Game.Director = this;
            Game.Run = new RunState(config.feel, config.magic.maxSpells);
            Game.Arena = new Arena();
            Game.Time = new TimeDirector();
            Game.Input = DevOptions.Autoplay ? new BotInput() : new PlayerInput();
            Game.Audio = new AudioDirector(config.feel, root);
            Game.Sky = new SkyDirector(config, sun, root);
            Game.Fx = new FxSystem(config, root);
            Game.Player = new PlayerController(config, root);
            Game.Camera = new CameraRig(mainCamera);
            Game.Screen = new ScreenFx(config, root);
            Game.Telegraphs = new TelegraphSystem(config, root);
            Game.Projectiles = new ProjectileSystem(config, root);
            Game.Hazards = new HazardSystem();
            Game.Magic = new MagicSystem(config, root);
            Game.Horde = new EnemySystem(root);
            Game.Ui = new GameUi(root);
            _island = new IslandBuilder(config);

            Game.Ui.StartRequested += () => _startPressed = true;
            Game.Ui.TitleRequested += OnTitleRequested;
            Game.Ui.ResumeRequested += () => SetPaused(false);
#if !UNITY_WEBGL || UNITY_EDITOR
            Game.Ui.QuitRequested += Quit;
#endif
            Game.Ui.Chosen += index => _choice = index;
        }

        private void Start() => _flow = StartCoroutine(Flow());

        private void Update()
        {
            float raw = TimeDirector.RawDelta;
            _clock += raw;
            Game.Time.Tick(raw);
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Game.Input.Tick(dt);

            if (State == GameState.Fighting && Game.Input.PausePressed) SetPaused(!_paused);
            Game.Time.Paused = _paused || Game.Ui.Chat.Busy;
            if (!Game.Time.Paused)
            {
                if (State == GameState.Fighting) Game.Run.Tick(dt);
                Game.Player.Tick(dt);
                Game.Horde.Tick(dt);
                Game.Hazards.Tick(dt);
                if (_trapsArmed && Game.Player.Alive) _island.Traps.Tick(dt);
                Game.Magic.Tick(dt);
                Game.Telegraphs.Tick(dt);
                Game.Projectiles.Tick(dt);
                _island.Tick(dt);
                Game.Sky.Tick(raw);
                Game.Fx.Tick(dt, raw);
                Game.Camera.Tick(raw);
            }
            Game.Screen.Danger = State == GameState.Fighting && Game.Player.Alive && Game.Player.Health.Current <= 1 ? 1 : 0;
            Game.Screen.Tick(raw);
            Game.Audio.Tick(raw);
            Game.Ui.Tick(raw);
            Capture(raw);
            if (DevOptions.Autoplay) Measure();
        }

        /// <summary>자동 플레이 때 전투 중 프레임 시간을 모은다.</summary>
        private void Measure()
        {
            if (State == GameState.Fighting)
            {
                _frames++;
                _frameSum += Time.unscaledDeltaTime;
                if (Time.unscaledDeltaTime > 0.02f) _slowFrames++;
            }
            if (DevOptions.QuitAfter <= 0 || Time.realtimeSinceStartup < DevOptions.QuitAfter) return;
            DevOptions.QuitAfter = 0;
            Report("시간 제한");
            Quit();
        }

        private void Report(string reason) =>
            Debug.Log($"[Dawn] {reason}: 전체 {_clock:0}초, 맞음 {Game.Run.HurtCount}, 점수 {Game.Run.Score}, 전투 {Game.Run.PlayTime:0}초, 처치 {Game.Run.Kills}, 쓰러짐 {Game.Run.Deaths}, 체력 {Game.Player.Health.Current:0}, 전투 프레임 평균 {_frameSum * 1000 / Mathf.Max(1, _frames):0.0}ms, 20ms 넘은 비율 {100f * _slowFrames / Mathf.Max(1, _frames):0.0}%, 화면 {Screen.width}x{Screen.height}, 해상도 배율 {Game.Screen.RenderScale:0.0}");

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && State == GameState.Fighting && Game.Input is PlayerInput && !_paused) SetPaused(true);
        }

        private void OnDestroy()
        {
            Game.Ui?.Chat.Close();
            Game.Screen?.Dispose();
            Game.Audio?.Dispose();
            _island?.Clear();
            Time.timeScale = 1;
            Cursor.visible = true;
            Game.Clear();
        }

        private IEnumerator Flow()
        {
            while (true)
            {
                yield return TitleScreen();
                BeginRun();
                bool finished = false;
                while (!finished)
                {
                    yield return PlayChapter(ChapterIndex);
                    if (DevOptions.Autoplay) Report($"섬 {ChapterIndex + 1} {(_playerDown ? $"쓰러짐 (전투 {WaveIndex + 1})" : "끝")}");
                    if (_playerDown)
                    {
                        yield return Defeat();
                        continue;
                    }
                    if (DevOptions.QuitAtChapterEnd) Quit();
                    ChapterIndex++;
                    finished = ChapterIndex >= config.chapters.Length;
                }
                yield return Ending();
            }
        }

        private void BeginRun()
        {
            Game.Run = new RunState(config.feel, config.magic.maxSpells);
            Game.Player = Rebuild(Game.Player);
            Game.Player.ResetForNewRun();
            Game.Magic.Clear();
            Game.Magic.Visible = true;
            Game.Run.Take(config.Upgrade(config.magic.startingSpell));
            Game.Magic.Refresh();
            ChapterIndex = Mathf.Clamp(DevOptions.StartChapter, 0, config.chapters.Length - 1);
            _startWave = DevOptions.StartWave;
            GiveDevUpgrades();
        }

        /// <summary>중간부터 시작하는 검사에서, 그때까지 얻었을 만큼의 능력을 준다.</summary>
        private void GiveDevUpgrades()
        {
            if (!string.IsNullOrEmpty(DevOptions.Upgrades))
            {
                foreach (string item in DevOptions.Upgrades.Split(','))
                {
                    var kind = (UpgradeKind)System.Enum.Parse(typeof(UpgradeKind), item.Substring(0, item.Length - 1));
                    while (Game.Run.Level(kind) < item[item.Length - 1] - '0') Game.Run.Take(config.Upgrade(kind));
                }
                return;
            }
            int picks = Mathf.Min(_startWave, config.chapters[ChapterIndex].waves.Length);
            for (int i = 0; i < ChapterIndex; i++) picks += config.chapters[i].waves.Length + (config.chapters[i].endsWithBoss ? 1 : 0);
            for (int i = 0; i < picks; i++)
            {
                List<UpgradeDefinition> offer = Game.Run.Offer(config.upgrades, 3, _random);
                if (offer.Count > 0) Game.Run.Take(offer[0]);
            }
        }

        private PlayerController Rebuild(PlayerController old)
        {
            old.Destroy();
            return new PlayerController(config, transform);
        }

        private void BuildChapter(int index)
        {
            _trapsArmed = false;
            _chapter = config.chapters[index];
            Game.Horde.Clear();
            Game.Projectiles.Clear();
            Game.Hazards.Clear();
            Game.Telegraphs.Clear();
            Game.Magic.Clear();
            _island.Build(_chapter, Game.Arena);
            Game.Sky.Show(_chapter.palette, 0);
        }

        private IEnumerator TitleScreen()
        {
            State = GameState.Title;
            Game.Magic.Visible = false;
            Game.Ui.ClearChoice();
            Game.Ui.Hud.Visible = false;
            Game.Ui.Hud.Boss = null;
            Game.Ui.Letterbox = false;
            Game.Screen.GrayGoal = 0;
            BuildChapter(0);
            _island.SetFire(1, true);
            Game.Player.Controllable = false;
            Game.Player.Place(Vector3.zero, new Vector3(-0.35f, 0, -1).normalized);
            Game.Camera.ShowTitle(true);
            Game.Audio.SetMusic(Music.Calm);
            yield return null;
            Game.Ui.FadeTo(0, 1.4f);
            Game.Ui.Show(Panel.Title);
            _startPressed = false;
            yield return Wait(0.5f);
            while (!_startPressed && !Game.Input.ConfirmPressed) yield return null;
            Game.Audio.Play(Sfx.Bell);
            Game.Ui.Show(Panel.None);
            State = GameState.Cinematic;
            Game.Ui.FadeTo(1, 0.8f);
            yield return Wait(0.9f);
        }

        private IEnumerator PlayChapter(int index)
        {
            State = GameState.Cinematic;
            _playerDown = false;
            _bossDefeated = false;
            BuildChapter(index);
            WaveIndex = 0;
            Game.Screen.GrayGoal = 0;
            Game.Player.Controllable = false;
            Game.Player.Place(new Vector3(0, 0, -4.5f), Vector3.forward);
            Game.Player.Health.Refill();
            Game.Magic.Refresh();
            Game.Ui.Hud.Snap();
            Game.Camera.Focus(new Vector3(0, 2.2f, 2), 21, -22, 30, 0.1f);
            Game.Camera.Tick(100);
            Game.Camera.Focus(new Vector3(0, 1.4f, 0), 30, -6, 25, 2.6f);
            Game.Audio.SetMusic(Music.Calm);
            Game.Ui.Letterbox = true;
            Game.Ui.FadeTo(0, 1.1f);
            yield return Wait(0.5f);
            Game.Ui.Banner(_chapter.title, _chapter.subtitle, 2.8f, UiKit.Ivory);
            yield return Wait(2.5f);
            Game.Ui.Letterbox = false;
            Game.Camera.Follow();
            Game.Ui.Hud.Visible = true;
            Game.Ui.Hud.HintVisible = false;
            if (index == 0 && Game.Run.Deaths == 0) Game.Ui.Hud.ShowHint(false);

            int first = _startWave;
            _startWave = 0;
            for (int i = first; i < _chapter.waves.Length; i++)
            {
                WaveIndex = i;
                yield return Wave(i);
                if (_playerDown) yield break;
                yield return ChooseUpgrade();
            }
            if (_chapter.endsWithBoss)
            {
                yield return BossFight();
                if (_playerDown || index == config.chapters.Length - 1) yield break;
                Game.Ui.Letterbox = false;
                Game.Camera.Follow();
                yield return Wait(0.8f);
                Game.Ui.Hud.Visible = true;
                yield return ChooseUpgrade();
            }
            State = GameState.Cinematic;
            Game.Player.Controllable = false;
            Game.Audio.Play(Sfx.Bell);
            Game.Ui.Banner("불씨가 되살아났다", "다음 섬으로", 2.2f, UiKit.Gold, 230);
            Game.Fx.Burst(Game.Player.Position, 6);
            yield return Wait(1.7f);
            Game.Ui.Hud.Visible = false;
            Game.Ui.FadeTo(1, 0.7f);
            yield return Wait(0.8f);
        }

        private IEnumerator Wave(int index)
        {
            WaveDefinition wave = _chapter.waves[index];
            var runner = new WaveRunner(wave, _random);
            int total = _chapter.waves.Length + (_chapter.endsWithBoss ? 1 : 0);
            Game.Ui.Hud.SetPlace(_chapter.title, $"전투 {index + 1} / {total}");
            Game.Player.Controllable = true;
            State = GameState.Fighting;
            _waveEnding = false;
            Game.Audio.SetMusic(Music.Battle);
            _trapsArmed = true;
            _island.Seals.SetActive(true);
            yield return GameWait(0.7f);
            float hint = 9;
            while (true)
            {
                if (!DevOptions.EmptyWaves && runner.TrySpawn(Time.deltaTime, Game.Horde.Alive, out EnemyKind kind))
                    Game.Horde.Spawn(kind, Game.Arena.SpawnPoint(_random, Game.Player.Position, 6));
                _waveEnding = runner.Remaining == 0;
                hint -= Time.deltaTime;
                if (hint <= 0) Game.Ui.Hud.HintVisible = false;
                if (_playerDown || runner.IsCleared(Game.Horde.Alive)) break;
                yield return null;
            }
            _trapsArmed = false;
            _island.Traps.Reset();
            _island.Seals.SetActive(false);
            if (_playerDown) yield break;

            Game.Ui.Hud.HintVisible = false;
            Game.Projectiles.Clear();
            Game.Hazards.Clear();
            Game.Audio.SetMusic(Music.Calm);
            _island.SetFire((index + 1f) / _chapter.waves.Length);
            yield return Wait(0.8f);
            Game.Player.Health.Heal(config.player.heartsPerWave);
            Game.Audio.Play(Sfx.Clear);
            yield return Wait(0.7f);
        }

        private IEnumerator ChooseUpgrade()
        {
            List<UpgradeDefinition> offer = Game.Run.Offer(config.upgrades, 3, _random);
            if (offer.Count == 0) yield break;
            State = GameState.Choosing;
            Game.Player.Controllable = false;
            _choice = -1;
            Game.Ui.ShowChoice(offer);
            yield return Wait(0.45f);
            _choice = -1;
            while (_choice < 0 || _choice >= offer.Count)
            {
                if (Game.Input.ChoicePressed >= 0) _choice = Game.Input.ChoicePressed;
                yield return null;
            }
            UpgradeDefinition picked = offer[_choice];
            Game.Run.Take(picked);
            Game.Magic.OnUpgraded(picked.kind);
            Game.Ui.HideChoice(_choice);
            Game.Audio.Play(Sfx.Choose);
            Game.Fx.Ring(Game.Player.Position, 7, 0.6f, picked.color);
            Game.Fx.Sparkle(Game.Player.Position + Vector3.up, picked.color, 26);
            string name = Game.Run.Level(picked.kind) > 1 ? $"{picked.title} {Game.Run.Level(picked.kind)}단계" : picked.title;
            Game.Ui.Numbers.Text(Game.Player.Position + Vector3.up * 2.6f, name, picked.color, 44);
            yield return Wait(0.5f);
            Game.Ui.ClearChoice();
        }

        private IEnumerator BossFight()
        {
            State = GameState.Cinematic;
            Game.Player.Controllable = false;
            Game.Audio.SetMusic(Music.None);
            BossStats stats = config.Boss(_chapter.boss);
            WaveIndex = _chapter.waves.Length;
            Game.Ui.Hud.SetPlace(_chapter.title, "보스");
            Game.Ui.Hud.Visible = false;
            Game.Player.Place(new Vector3(0, 0, -6), Vector3.forward);
            Game.Camera.Focus(new Vector3(0, 3.1f, 5), 7, -13, 13, stats.introTime);
            Game.Ui.Letterbox = true;
            yield return Wait(0.6f);
            var boss = (BossEnemy)Game.Horde.Spawn(_chapter.boss, new Vector3(0, 0, 5));
            Game.Audio.Play(Sfx.Bell);
            yield return Wait(1.1f);
            Game.Audio.Play(Sfx.Roar);
            Game.Camera.Shake(0.8f);
            Game.Screen.Pulse(1);
            Game.Ui.Banner(boss.Name, stats.subtitle, Mathf.Min(2, stats.introTime - 1.7f), UiKit.Ivory, -270, boss.Kind);
            Game.Audio.SetMusic(Music.Boss);
            yield return Wait(Mathf.Max(0.5f, stats.introTime - 1.7f));

            Game.Ui.Letterbox = false;
            Game.Camera.Follow(3);
            Game.Ui.Hud.Boss = boss;
            Game.Ui.Hud.Visible = true;
            Game.Player.Controllable = true;
            State = GameState.Fighting;
            yield return Wait(0.5f);
            boss.Awaken();
            // 아직 한 번도 성공하지 못했으면 패링을 알려 준다.
            if (Game.Run.Parries == 0) Game.Ui.Hud.ShowHint(true);
            float hint = config.player.parryHintTime;
            while (!_bossDefeated && !_playerDown)
            {
                hint -= Time.deltaTime;
                if (hint <= 0 || Game.Run.Parries > 0) Game.Ui.Hud.HintVisible = false;
                yield return null;
            }
            Game.Ui.Hud.HintVisible = false;
            if (_playerDown) yield break;

            State = GameState.Cinematic;
            Game.Player.Controllable = false;
            Game.Audio.SetMusic(Music.None);
            Game.Ui.Hud.Visible = false;
            Game.Ui.Letterbox = true;
            Game.Horde.KillAll();
            Game.Ui.Hud.Boss = null;
            Game.Camera.Focus(boss.Position + Vector3.up * 1.7f, 18, -16, 13, stats.deathTime);
            float left = stats.deathTime;
            float beat = 0;
            while (left > 0)
            {
                left -= TimeDirector.RawDelta;
                beat -= TimeDirector.RawDelta;
                if (beat <= 0)
                {
                    beat = 0.17f;
                    Vector3 p = boss.Center + UnityEngine.Random.insideUnitSphere * 1.3f;
                    Game.Fx.Death(p, Vector3.up, new Color(1, 0.6f, 0.35f), 0.8f);
                    Game.Camera.Shake(0.35f);
                    Game.Audio.Play(Sfx.HitHeavy, 0.6f, 0.2f);
                }
                yield return null;
            }
            Game.Fx.Burst(boss.Position, 12, true);
            Game.Screen.Flash(1.6f);
            Game.Audio.Play(Sfx.Burst);
            Game.Camera.Shake(1);
        }

        private IEnumerator Defeat()
        {
            State = GameState.Down;
            Game.Run.Deaths++;
            Game.Audio.SetMusic(Music.None);
            Game.Audio.Play(Sfx.Down);
            Game.Screen.GrayGoal = 1;
            Game.Time.SlowMotion(0.15f, 1.6f);
            yield return Wait(1);
            Game.Ui.Hud.Visible = false;
            Game.Ui.Banner("불빛이 흔들린다", "아직 꺼지지 않았다", 2.6f, UiKit.Danger);
            yield return Wait(2.3f);
            Game.Ui.FadeTo(1, 0.7f);
            yield return Wait(0.8f);
            Game.Ui.Hud.Boss = null;
            Game.Horde.Clear();
            // 보스에게 졌으면 보스부터 다시 한다.
            _startWave = WaveIndex >= _chapter.waves.Length ? WaveIndex : WaveIndex >= _chapter.checkpoint ? _chapter.checkpoint : 0;
            Game.Player.ReviveAt(new Vector3(0, 0, -4.5f));
        }

        private IEnumerator Ending()
        {
            State = GameState.Cinematic;
            Game.Magic.Visible = false;
            Game.Projectiles.Clear();
            Game.Ui.Letterbox = true;
            Game.Audio.SetMusic(Music.Dawn);
            Game.Sky.Show(config.endingPalette, 7);
            _island.SetFire(1);
            Game.Player.Place(Vector3.zero, Vector3.forward);
            Game.Camera.ShowEnding();
            yield return Wait(4);
            Game.Ui.Banner("새벽이 온다", "", 3.4f, UiKit.Ivory, 250);
            yield return Wait(5);
            State = GameState.Results;
            Completions++;
            Game.Ui.Letterbox = false;
            Game.Ui.SetResults(Game.Run);
            Game.Ui.Show(Panel.Results);
            _titlePressed = false;
            yield return Wait(1);
            if (DevOptions.QuitAtEnd)
            {
                yield return Wait(4);
                Report("자동 플레이 완료");
                Quit();
            }
            while (!_titlePressed && !Game.Input.ConfirmPressed) yield return null;
            Game.Ui.Show(Panel.None);
            Game.Ui.FadeTo(1, 0.8f);
            yield return Wait(0.9f);
        }

        public void OnEnemyKilled(Enemy enemy)
        {
            Game.Horde.Bury(enemy);
            if (enemy is BossEnemy && State == GameState.Fighting)
            {
                _bossDefeated = true;
                Game.Time.SlowMotion(config.feel.lastKillScale, config.feel.lastKillTime * 1.6f);
                Game.Camera.Punch(2.5f);
                Game.Screen.Flash(1);
                Game.Audio.Play(Sfx.Roar);
                return;
            }
            if (State != GameState.Fighting || !_waveEnding || Game.Horde.Alive > 0) return;
            _waveEnding = false;
            Game.Time.SlowMotion(config.feel.lastKillScale, config.feel.lastKillTime);
            Game.Camera.Punch(2.4f);
            Game.Screen.Pulse(1.2f);
            Game.Screen.Flash(0.35f);
            Game.Audio.Play(Sfx.HitHeavy);
        }

        public void OnBossPhaseTwo(BossEnemy boss)
        {
            Game.Audio.Play(Sfx.Roar);
            Game.Time.SlowMotion(0.25f, 0.9f);
            Game.Camera.Shake(0.9f);
            Game.Camera.Punch(2);
            Game.Ui.Banner(boss.Stats.phaseTwoText, "", 1.7f, UiKit.Danger);
        }

        /// <summary>자동 캡처가 타격 순간을 찍도록 알린다.</summary>
        public void OnPlayerHit(bool heavy)
        {
            if (heavy && _captureTimer < DevOptions.CaptureStep - 1) _captureFrames = 2;
        }

        public void OnPlayerDown() => _playerDown = true;

        private void SetPaused(bool paused)
        {
            Game.Time.Paused = _paused = paused;
            Game.Ui.Show(paused ? Panel.Pause : Panel.None);
        }

        private void OnTitleRequested()
        {
            _titlePressed = true;
            if (!_paused) return;
            SetPaused(false);
            Game.Time.Clear();
            StopCoroutine(_flow);
            Game.Player.Controllable = false;
            State = GameState.Cinematic;
            _flow = StartCoroutine(Flow());
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static IEnumerator Wait(float seconds)
        {
            while (seconds > 0)
            {
                yield return null;
                if (!Game.Time.Paused) seconds -= TimeDirector.RawDelta;
            }
        }

        private static IEnumerator GameWait(float seconds)
        {
            while (seconds > 0)
            {
                yield return null;
                seconds -= Time.deltaTime;
            }
        }

        private void Capture(float raw)
        {
            if (string.IsNullOrEmpty(DevOptions.CaptureFolder)) return;
            _captureTimer -= raw;
            if (_captureFrames > 0 && --_captureFrames == 0) _captureTimer = 0;
            if (_captureTimer > 0) return;
            _captureTimer = DevOptions.CaptureStep;
            Directory.CreateDirectory(DevOptions.CaptureFolder);
            string name = $"{_captureIndex++:000}_{State}_{ChapterIndex + 1}-{WaveIndex + 1}.png";
            ScreenCapture.CaptureScreenshot(Path.Combine(DevOptions.CaptureFolder, name));
        }
    }
}
