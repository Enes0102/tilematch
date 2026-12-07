using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.Audio;
using Game.Board;
using Game.Fx;
using Game.Level;
using Game.Tray;
using Game.UI;
using UnityEngine;

namespace Game.Core
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        private sealed class MatchInfo
        {
            public int Combo = 1;
            public int Delta;
        }

        private enum Phase
        {
            Menu,
            Playing,
            Paused,
            Ended
        }

        [SerializeField] private LevelDatabase levelDatabase;
        [SerializeField] private LevelData levelData;
        [SerializeField] private GameConfig config;
        [SerializeField] private Camera gameCamera;

        private PointerInput pointerInput;
        private GameObject levelRoot;
        private GameController controller;
        private BoardView boardView;
        private TrayView trayView;
        private GameUi ui;
        private ParticlePool particles;
        private CameraShake cameraShake;
        private MatchInfo currentMatch;
        private Phase phase;
        private int levelIndex;
        private float inputUnlockTime;
        private float maxScore = 1f;
        private bool warningActive;
        private string captureDirectory;
        private bool captureMenus;
        private bool cornerTest = true;
        private bool burstSeen;
        private Coroutine endRoutine;
        private Coroutine magicRoutine;
        private readonly int[] powerCounts = new int[3];
        private readonly int[] shownCounts = new int[3];
        private readonly bool[] shownUsable = new bool[3];
        private readonly System.Random powerRandom = new System.Random();
        private float busyUntil;
        private float powerRefreshTime;

        // The daily level: one extra hard level a day, made from the date while the game runs.
        private bool firstAttempt = true;
        private bool dailyMode;
        private LevelData dailyData;
        private Coroutine dailyRoutine;
        private Action pendingStart;
        private int winCoins;
        private string winStreakText;

        // TEST ONLY: opens every level in the level select screen. Set to false before release.
        private const bool UnlockAllLevelsForTesting = false;

        public ScreenLayout Layout { get; private set; }

        private void Awake()
        {
#if !UNITY_WEBGL
            // In a browser the page's own display rhythm gives the smoothest result; forcing a target there makes Unity
            // draw frames from a timer instead, which shows up as small stutters.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
#endif

            if (FpsCounter.Wanted())
            {
                gameObject.AddComponent<FpsCounter>();
            }

            if (gameCamera == null)
            {
                gameCamera = Camera.main;
            }

            if (config == null)
            {
                config = ScriptableObject.CreateInstance<GameConfig>();
            }

            pointerInput = gameObject.AddComponent<PointerInput>();
            AudioManager.Create(transform, config.SoundBank, config.MasterVolume, config.PitchVariation);

            if (gameCamera != null)
            {
                cameraShake = gameCamera.GetComponent<CameraShake>();
                if (cameraShake == null)
                {
                    cameraShake = gameCamera.gameObject.AddComponent<CameraShake>();
                }

                var backgroundGo = new GameObject("Background");
                backgroundGo.transform.SetParent(transform, false);
                backgroundGo.AddComponent<BackgroundView>().Build(gameCamera, config);

                var particleGo = new GameObject("Particles");
                particleGo.transform.SetParent(transform, false);
                particles = particleGo.AddComponent<ParticlePool>();
                particles.Build(240, 16000);

                ui = GameUi.Create(transform, gameCamera, config);
                ui.Hud.PauseClicked += OpenPause;
                ui.Hud.PowerUpClicked += OnPowerUp;
                ui.Pause.ResumeClicked += ClosePause;
                ui.Pause.RestartClicked += RestartLevel;
                ui.Win.NextClicked += OnNextClicked;
                ui.Lose.RetryClicked += RestartLevel;
                ui.Pause.MenuClicked += GoToMenu;
                ui.Lose.MenuClicked += GoToMenu;
                ui.Menu.PlayClicked += PlayFromMenu;
                ui.Menu.LevelsClicked += OpenLevelSelect;
                ui.Menu.DailyClicked += OnDailyClicked;
                ui.Menu.ProfileClicked += OpenProfile;
                ui.Menu.SettingsClicked += OpenSettings;
                ui.Menu.StreakClicked += OpenStreak;
                ui.Streak.CloseClicked += CloseStreak;
                ui.Profile.CloseClicked += CloseProfile;
                ui.Profile.EditClicked += OpenProfileEdit;
                ui.ProfileEdit.Saved += OnProfileSaved;
                ui.Settings.CloseClicked += CloseSettings;
                ui.Shop.BuyClicked += OnShopBuy;
                ui.Shop.StartClicked += OnShopStart;
                ui.Shop.CloseClicked += OnShopClosed;
                ui.Levels.BackClicked += ShowMenu;
                ui.Levels.LevelChosen += OnLevelChosen;
            }

            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-capture")
                {
                    captureDirectory = args[i + 1];
                }
                else if (args[i] == "-capturemenu")
                {
                    captureDirectory = args[i + 1];
                    captureMenus = true;
                }
            }

            // The loading screen goes up in the very first frame, so the empty game screen never shows behind it.
            if (ui != null && string.IsNullOrEmpty(captureDirectory))
            {
                ui.Splash.Play(ShowMenu);
            }
        }

        private void OnEnable()
        {
            if (pointerInput != null)
            {
                pointerInput.Pressed += OnPressed;
            }
        }

        private void OnDisable()
        {
            if (pointerInput != null)
            {
                pointerInput.Pressed -= OnPressed;
            }
        }

        private void Start()
        {
            if (!string.IsNullOrEmpty(captureDirectory))
            {
                Application.runInBackground = true;
                StartCoroutine(captureMenus ? MenuCaptureRoutine(captureDirectory) : CaptureRoutine(captureDirectory));
                return;
            }

            // The loading screen (started in Awake) is up for a moment, then the main menu opens.
            AudioManager.PlayMusic(MusicId.Menu);
        }

        private int LevelCount => levelDatabase != null && levelDatabase.Count > 0 ? levelDatabase.Count : 1;

        private int winStars;
        private int[] winReward = new int[SaveData.PowerKinds];

        private void EndLevel()
        {
            StopAllLevelRoutines();
            Unsubscribe();
            if (levelRoot != null)
            {
                Destroy(levelRoot);
                levelRoot = null;
            }

            controller = null;
            boardView = null;
            trayView = null;
            currentMatch = null;
            warningActive = false;
            Time.timeScale = 1f;
            particles.Clear();
            ui.FloatText.Clear();
            ui.Glow.SetCombo(0);
            ui.Hud.SetCombo(0);
            ui.Pause.CloseImmediate();
            ui.Win.CloseImmediate();
            ui.Lose.CloseImmediate();
        }

        private void ShowMenu()
        {
            EndLevel();
            dailyMode = false;
            phase = Phase.Menu;
            AudioManager.PlayMusic(MusicId.Menu);
            AudioManager.DuckMusic(1f);
            ui.Levels.CloseImmediate();
            SetupMenuDecor();
            ui.Menu.SetProfile(SaveData.GetAvatar());
            var unlocked = SaveData.GetUnlocked(LevelCount);
            ui.Menu.Show(unlocked, SaveData.TotalStars(LevelCount), LevelCount * SaveData.MaxStars);
            var today = Today();
            ui.Menu.SetStatus(SaveData.GetCoins(), SaveData.GetStreak(today), SaveData.WonToday(today), SaveData.IsDailyCleared(today));
        }

        private void OpenProfile()
        {
            ui.Profile.Show(SaveData.GetProfileName(), SaveData.GetAvatar(), SaveData.GetUnlocked(LevelCount),
                SaveData.GetFirstTryWins(), SaveData.GetBestStreak(Today()), SaveData.GetDailyWins());
        }

        private void CloseProfile()
        {
            ui.Profile.CloseImmediate();
        }

        private void OpenProfileEdit()
        {
            ui.ProfileEdit.Show(SaveData.GetProfileName(), SaveData.GetAvatar());
        }

        private void OnProfileSaved(string newName, int avatarIndex)
        {
            SaveData.SetProfileName(newName);
            SaveData.SetAvatar(avatarIndex);
            ui.Profile.SetIdentity(SaveData.GetProfileName(), SaveData.GetAvatar());
            ui.Menu.SetProfile(SaveData.GetAvatar());
        }

        private void OpenStreak()
        {
            var today = Today();
            var week = SaveData.StreakWeek(today, out var todayIndex);
            ui.Streak.Show(SaveData.GetStreak(today), SaveData.WonToday(today), week, todayIndex);
        }

        private void CloseStreak()
        {
            ui.Streak.CloseImmediate();
        }

        private void OpenSettings()
        {
            ui.Settings.Show();
        }

        private void CloseSettings()
        {
            ui.Settings.CloseImmediate();
        }

        // The date the streak and the daily level go by: the device's local date.
        private static int Today()
        {
            return SaveData.TodayKey(DateTime.Now);
        }

        private static int[] ReadPowerCounts()
        {
            var counts = new int[SaveData.PowerKinds];
            for (var i = 0; i < counts.Length; i++)
            {
                counts[i] = SaveData.GetPower(i);
            }

            return counts;
        }

        // Before a level starts, a player who can afford a power-up gets the shop first; the level starts from its Start button.
        private void BeginLevel(Action start)
        {
            // Every level that begins here is a fresh first attempt (a restart or a retry goes around this).
            Action fresh = () =>
            {
                firstAttempt = true;
                start();
            };

            if (SaveData.GetCoins() >= CoinSettings.CheapestPrice)
            {
                pendingStart = fresh;
                ui.Shop.Show(SaveData.GetCoins(), ReadPowerCounts());
                return;
            }

            fresh();
        }

        private void OnShopBuy(int kind)
        {
            if (!SaveData.TrySpendCoins(CoinSettings.PriceOf(kind)))
            {
                return;
            }

            SaveData.SetPower(kind, SaveData.GetPower(kind) + 1);
            AudioManager.Play(SoundId.Star, 0.9f, 1.2f);
            ui.Shop.Refresh(SaveData.GetCoins(), ReadPowerCounts());
        }

        private void OnShopStart()
        {
            var start = pendingStart;
            pendingStart = null;
            ui.Shop.Close(start);
        }

        // Giving up at the shop: nothing starts, back to the menu.
        private void OnShopClosed()
        {
            pendingStart = null;
            ui.Shop.CloseImmediate();
            ShowMenu();
        }

        private void OnDailyClicked()
        {
            if (SaveData.IsDailyCleared(Today()) || dailyRoutine != null)
            {
                return;
            }

            BeginLevel(() => dailyRoutine = StartCoroutine(DailyRoutine()));
        }

        // The level of the day is made right now (the loading screen is up while it is), then played like any other level.
        private IEnumerator DailyRoutine()
        {
            var tileSet = levelDatabase != null && levelDatabase.Count > 0 ? levelDatabase.Get(0).TileSet : levelData != null ? levelData.TileSet : null;
            ui.Menu.CloseImmediate();
            ui.Splash.Play(null);
            yield return null;
            yield return null;

            var watch = System.Diagnostics.Stopwatch.StartNew();
            var generated = DailyLevel.Create(Today());
            watch.Stop();
            Debug.Log("GameBootstrap: gunluk seviye " + watch.ElapsedMilliseconds + " ms, " + generated.Placements.Count + " tas");

            if (dailyData != null)
            {
                Destroy(dailyData);
            }

            dailyData = LevelData.Create(tileSet, generated.Placements);
            while (ui.Splash.IsOpen)
            {
                yield return null;
            }

            dailyMode = true;
            dailyRoutine = null;
            StartLevel();
        }

        private void SetupMenuDecor()
        {
            var set = levelDatabase != null && levelDatabase.Count > 0 ? levelDatabase.Get(0).TileSet : levelData != null ? levelData.TileSet : null;
            if (set == null || set.Count == 0)
            {
                return;
            }

            var faces = new List<Sprite>(set.Count);
            for (var i = 0; i < set.Count; i++)
            {
                faces.Add(set.Get(i).Sprite);
            }

            ui.SetDecor(set.BaseSprite, faces);
        }

        private void GoToMenu()
        {
            ShowMenu();
        }

        private void PlayFromMenu()
        {
            levelIndex = SaveData.GetUnlocked(LevelCount) - 1;
            dailyMode = false;
            BeginLevel(StartLevel);
        }

        private void OpenLevelSelect()
        {
            ui.Menu.CloseImmediate();
            var reached = SaveData.GetUnlocked(LevelCount);
            ui.Levels.Show(LevelCount, UnlockAllLevelsForTesting ? LevelCount : reached, SaveData.GetStars, SaveData.IsCleared, reached);
        }

        private void OnLevelChosen(int index)
        {
            levelIndex = index;
            dailyMode = false;
            BeginLevel(StartLevel);
        }

        private void LoadPowerInventory()
        {
            for (var i = 0; i < powerCounts.Length; i++)
            {
                powerCounts[i] = SaveData.GetPower(i);
            }
        }

        private void SpendPower(PowerUpKind kind)
        {
            var i = (int)kind;
            powerCounts[i] = Mathf.Max(0, powerCounts[i] - 1);
            SaveData.SetPower(i, powerCounts[i]);
        }

        private static string PowerName(int kind)
        {
            return kind == 0 ? "Undo" : kind == 1 ? "Shuffle" : "Wand";
        }

        private static string RewardText(int[] granted)
        {
            var names = new[] { "Undo", "Shuffle", "Wand" };
            var parts = new List<string>();
            for (var i = 0; i < granted.Length; i++)
            {
                if (granted[i] > 0)
                {
                    parts.Add("+" + granted[i] + " " + names[i]);
                }
            }

            return parts.Count == 0 ? string.Empty : string.Join("   ", parts);
        }

        private void Update()
        {
            if (controller == null || ui == null)
            {
                return;
            }

            if (phase == Phase.Playing)
            {
                controller.Tick(Time.deltaTime);
            }

            ui.Hud.SetComboTimer(controller.ComboTimeRemaining01);

            if (Time.unscaledTime >= powerRefreshTime)
            {
                powerRefreshTime = Time.unscaledTime + 0.1f;
                RefreshPowerUps();
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void StartLevel()
        {
            var activeData = levelData;
            if (dailyMode)
            {
                activeData = dailyData;
            }
            else if (levelDatabase != null && levelDatabase.Count > 0)
            {
                levelIndex = Mathf.Clamp(levelIndex, 0, levelDatabase.Count - 1);
                levelData = levelDatabase.Get(levelIndex);
                activeData = levelData;
            }

            if (activeData == null || activeData.TileSet == null || gameCamera == null)
            {
                Debug.LogError("GameBootstrap: levelData, TileSet veya kamera eksik.");
                return;
            }

            Time.timeScale = 1f;
            StopAllLevelRoutines();
            Unsubscribe();

            if (levelRoot != null)
            {
                Destroy(levelRoot);
            }

            ui.Menu.CloseImmediate();
            ui.Levels.CloseImmediate();
            ui.Pause.CloseImmediate();
            ui.Win.CloseImmediate();
            ui.Lose.CloseImmediate();
            particles.Clear();
            ui.FloatText.Clear();
            warningActive = false;
            currentMatch = null;
            phase = Phase.Playing;

            var placements = new List<TilePlacement>(activeData.Placements);
            var board = new BoardModel(placements);
            var tray = new TrayModel();
            controller = new GameController(board, tray, config.ScoreSettings);
            controller.TilePicked += OnTilePicked;
            controller.MatchMade += OnMatchMade;
            controller.ComboChanged += OnComboChanged;
            controller.ScoreChanged += OnScoreChanged;
            controller.LevelWon += OnLevelWon;
            controller.LevelLost += OnLevelLost;

            levelRoot = new GameObject("LevelRoot");

            var viewHeight = gameCamera.orthographicSize * 2f;
            var viewWidth = viewHeight * gameCamera.aspect;
            Layout = ScreenLayout.Compute(gameCamera.transform.position, viewWidth, viewHeight, NormalizedSafeArea(), config, tray.Capacity);

            var boardGo = new GameObject("Board");
            boardGo.transform.SetParent(levelRoot.transform, false);
            boardView = boardGo.AddComponent<BoardView>();
            boardView.Build(board, activeData.TileSet, config, Layout.Board.center, Layout.Board.size);

            var trayGo = new GameObject("Tray");
            trayGo.transform.SetParent(levelRoot.transform, false);
            trayView = trayGo.AddComponent<TrayView>();
            trayView.Build(tray.Capacity, config, Layout.Tray.center, Layout.Tray.width, boardView.TileWorldSize);

            maxScore = EstimateMaxScore(placements.Count);
            var hard = dailyMode || LevelPresets.IsHard(levelIndex);
            if (dailyMode)
            {
                ui.Hud.ResetForLevel("Daily", maxScore);
            }
            else
            {
                ui.Hud.ResetForLevel(levelIndex + 1, maxScore);
            }

            ui.Glow.SetCombo(0);
            ui.Hud.SetHard(hard);
            if (dailyMode)
            {
                ui.Banner.Show("Daily", hard);
            }
            else
            {
                ui.Banner.Show(levelIndex + 1, hard);
            }

            AudioManager.PlayMusic(hard ? MusicId.Hard : MusicId.Game);
            AudioManager.DuckMusic(1f);
            inputUnlockTime = Time.time + boardView.IntroDuration * 0.9f;
            busyUntil = 0f;
            LoadPowerInventory();
            RefreshPowerUps(true);
        }

        private void StopAllLevelRoutines()
        {
            if (endRoutine != null)
            {
                StopCoroutine(endRoutine);
                endRoutine = null;
            }

            if (magicRoutine != null)
            {
                StopCoroutine(magicRoutine);
                magicRoutine = null;
            }
        }

        private void Unsubscribe()
        {
            if (controller == null)
            {
                return;
            }

            controller.TilePicked -= OnTilePicked;
            controller.MatchMade -= OnMatchMade;
            controller.ComboChanged -= OnComboChanged;
            controller.ScoreChanged -= OnScoreChanged;
            controller.LevelWon -= OnLevelWon;
            controller.LevelLost -= OnLevelLost;
        }

        private float EstimateMaxScore(int tileCount)
        {
            var settings = config.ScoreSettings ?? ScoreSettings.Default;
            var matches = tileCount / TrayModel.MatchSize;
            var total = settings.LevelCompleteBonus;
            for (var i = 1; i <= matches; i++)
            {
                var combo = Mathf.Min(i, 6);
                total += settings.BasePoints + Mathf.Min((combo - 1) * settings.ComboBonusPerStep, settings.MaxComboBonus);
            }

            return Mathf.Max(1f, total);
        }

        private int StarsFor(int score)
        {
            var stars = 0;
            for (var i = 0; i < 3; i++)
            {
                if (score >= maxScore * GameHud.StarThreshold(i) - 0.5f)
                {
                    stars++;
                }
            }

            return stars;
        }

        private static Rect NormalizedSafeArea()
        {
            if (Screen.width <= 0 || Screen.height <= 0)
            {
                return new Rect(0f, 0f, 1f, 1f);
            }

            var safe = Screen.safeArea;
            return new Rect(safe.x / Screen.width, safe.y / Screen.height, safe.width / Screen.width, safe.height / Screen.height);
        }

        private void OnPressed(Vector2 screenPosition)
        {
            if (controller == null || phase != Phase.Playing || ui.ModalOpen || Time.time < inputUnlockTime || magicRoutine != null || Time.time < busyUntil)
            {
                return;
            }

            if (controller.State != GameState.Playing)
            {
                return;
            }

            var world = (Vector2)gameCamera.ScreenToWorldPoint(screenPosition);
            var tile = boardView.PickAt(world);
            if (tile != null)
            {
                controller.TryPick(tile);
            }
        }

        private bool PowerUsable(PowerUpKind kind)
        {
            if (controller == null || phase != Phase.Playing || controller.State != GameState.Playing
                || ui.ModalOpen || magicRoutine != null || Time.time < busyUntil || Time.time < inputUnlockTime)
            {
                return false;
            }

            switch (kind)
            {
                case PowerUpKind.Undo:
                    return controller.CanUndo;
                case PowerUpKind.Shuffle:
                    return controller.CanShuffle;
                default:
                    return controller.TryFindMagicType(out _);
            }
        }

        private void RefreshPowerUps(bool force = false)
        {
            for (var i = 0; i < powerCounts.Length; i++)
            {
                var kind = (PowerUpKind)i;
                var usable = powerCounts[i] > 0 && PowerUsable(kind);
                if (force || powerCounts[i] != shownCounts[i] || usable != shownUsable[i])
                {
                    shownCounts[i] = powerCounts[i];
                    shownUsable[i] = usable;
                    ui.Hud.SetPowerUp(kind, powerCounts[i], usable);
                }
            }
        }

        private void OnPowerUp(PowerUpKind kind)
        {
            var i = (int)kind;
            if (powerCounts[i] <= 0 || !PowerUsable(kind))
            {
                return;
            }

            switch (kind)
            {
                case PowerUpKind.Undo:
                    UseUndo();
                    break;
                case PowerUpKind.Shuffle:
                    UseShuffle();
                    break;
                default:
                    UseMagic();
                    break;
            }

            RefreshPowerUps();
        }

        private void UseUndo()
        {
            var tile = controller.TryUndo();
            if (tile == null)
            {
                return;
            }

            SpendPower(PowerUpKind.Undo);
            var view = trayView.Detach(tile);
            if (view != null)
            {
                boardView.Reattach(view);
            }

            boardView.Refresh();
            AudioManager.Play(SoundId.Tap, 0.9f, 0.75f);
            busyUntil = Time.time + 0.35f;
            warningActive = controller.Tray.Count >= controller.Tray.Capacity - 1;
            trayView.SetWarning(warningActive);
        }

        private void UseShuffle()
        {
            if (!controller.TryShuffle(powerRandom))
            {
                return;
            }

            SpendPower(PowerUpKind.Shuffle);
            boardView.RefreshFaces();
            AudioManager.Play(SoundId.Land, 0.9f, 1.2f);
            busyUntil = Time.time + 0.45f;
        }

        private void UseMagic()
        {
            if (!controller.TryFindMagicType(out var type))
            {
                return;
            }

            SpendPower(PowerUpKind.Magic);
            magicRoutine = StartCoroutine(MagicRoutine(type));
        }

        private IEnumerator MagicRoutine(int type)
        {
            AudioManager.Play(SoundId.Star, 0.9f, 1.1f);
            while (controller.State == GameState.Playing)
            {
                var tile = controller.FindMagicTile(type);
                if (tile == null || !controller.TryPick(tile, true))
                {
                    break;
                }

                yield return new WaitForSeconds(0.3f);
                if (controller.Tray.CountOfType(type) == 0)
                {
                    break;
                }
            }

            magicRoutine = null;
        }

        private void OnTilePicked(BoardTile tile, int trayIndex)
        {
            var view = boardView.Detach(tile);
            boardView.Refresh();
            AudioManager.Play(SoundId.Tap, 0.8f, 1f + controller.Tray.Count * 0.03f);
            if (view != null)
            {
                // The wand can pull a tile out from under others or out of the ice: show it plainly on its way to the tray.
                view.SetBlocked(false, true);
                view.SetFrozen(false, true);
                trayView.Receive(view, trayIndex, OnTileLanded);
            }

            var nearlyFull = controller.Tray.Count >= controller.Tray.Capacity - 1;
            if (nearlyFull && !warningActive)
            {
                AudioManager.Play(SoundId.Warning, 0.8f);
            }

            warningActive = nearlyFull;
            trayView.SetWarning(nearlyFull);
        }

        private void OnTileLanded()
        {
            AudioManager.Play(SoundId.Land, 0.7f);
        }

        private void OnMatchMade(IReadOnlyList<BoardTile> matched)
        {
            var info = new MatchInfo();
            currentMatch = info;
            var color = boardView.ColorOf(matched[0].TypeIndex);
            trayView.ResolveMatch(matched, point => OnBurst(info, point, color));
        }

        private void OnBurst(MatchInfo info, Vector3 point, Color color)
        {
            burstSeen = true;
            var combo = Mathf.Max(1, info.Combo);
            var size = boardView != null ? boardView.TileWorldSize * 0.4f : 0.4f;
            particles.Burst(point, color, 14 + Mathf.Min(combo, 8) * 2, 6.5f, size);
            if (info.Delta > 0)
            {
                var textColor = Color.Lerp(Palette.Yellow, Palette.Orange, Mathf.Clamp01((combo - 1) / 5f));
                ui.FloatText.Spawn(point + Vector3.up * 0.5f, info.Delta, textColor, 84f + Mathf.Min(combo, 8) * 7f);
            }

            AudioManager.Play(SoundId.Match, 1f, Mathf.Min(1.6f, 1f + (combo - 1) * 0.06f), false);
            if (combo >= 3)
            {
                cameraShake.Shake(0.05f + 0.012f * Mathf.Min(combo, 10), 0.26f);
            }
        }

        private void OnComboChanged(int combo)
        {
            if (combo > 0 && currentMatch != null)
            {
                currentMatch.Combo = combo;
            }

            ui.Hud.SetCombo(combo);
            ui.Glow.SetCombo(combo);
        }

        private void OnScoreChanged(int total, int delta)
        {
            if (currentMatch != null && currentMatch.Delta == 0 && controller.State == GameState.Playing)
            {
                currentMatch.Delta = delta;
            }

            ui.Hud.SetScore(total, delta > 0);
        }

        private void OnLevelWon()
        {
            phase = Phase.Ended;
            AudioManager.DuckMusic(0.25f);
            winStars = StarsFor(controller.Score);
            var today = Today();
            if (dailyMode)
            {
                var wasCleared = SaveData.IsDailyCleared(today);
                winReward = SaveData.CompleteDaily(today, winStars);
                winCoins = wasCleared ? 0 : CoinSettings.DailyReward;
            }
            else
            {
                var firstClear = !SaveData.IsCleared(levelIndex);
                SaveData.CountFirstTryWin(levelIndex, firstAttempt);
                winReward = SaveData.Complete(levelIndex, winStars, LevelCount);
                winCoins = CoinSettings.LevelReward(winStars, firstClear, LevelPresets.IsHard(levelIndex));
            }

            SaveData.AddCoins(winCoins);

            // Any level won counts for today's streak; every fifth day brings a random power-up.
            var streak = SaveData.RegisterWin(today);
            winStreakText = "Streak: " + streak.Count + (streak.Count == 1 ? " day" : " days");
            if (streak.RewardKind >= 0)
            {
                winStreakText += "   +1 " + PowerName(streak.RewardKind);
            }

            LoadPowerInventory();
            endRoutine = StartCoroutine(WinRoutine());
        }

        private void OnLevelLost()
        {
            firstAttempt = false;
            phase = Phase.Ended;
            AudioManager.DuckMusic(0.25f);
            endRoutine = StartCoroutine(LoseRoutine());
        }

        private IEnumerator WinRoutine()
        {
            ui.Hud.SetCombo(0);
            ui.Glow.SetCombo(0);
            trayView.SetWarning(false);
            while (!trayView.IsSettled)
            {
                yield return null;
            }

            yield return new WaitForSeconds(0.35f);
            AudioManager.Play(SoundId.Win);
            var halfHeight = gameCamera.orthographicSize;
            var width = halfHeight * 2f * gameCamera.aspect;
            var origin = gameCamera.transform.position;
            particles.Confetti(origin, width, origin.y + halfHeight + 0.5f, 90);
            ui.Win.Show(controller.Score, winStars, RewardText(winReward), dailyMode || LevelPresets.IsHard(levelIndex), winCoins, winStreakText, dailyMode ? "Daily Complete!" : null);
            yield return new WaitForSeconds(0.7f);
            particles.Confetti(origin, width, origin.y + halfHeight + 0.5f, 70);
        }

        private IEnumerator LoseRoutine()
        {
            ui.Hud.SetCombo(0);
            ui.Glow.SetCombo(0);
            while (!trayView.IsSettled)
            {
                yield return null;
            }

            yield return new WaitForSeconds(0.2f);
            AudioManager.Play(SoundId.Lose);
            trayView.WobbleAll();
            cameraShake.Shake(0.1f, 0.35f);
            yield return new WaitForSeconds(0.8f);
            ui.Lose.Show(controller.Score);
        }

        private void OpenPause()
        {
            if (phase != Phase.Playing || ui.ModalOpen)
            {
                return;
            }

            phase = Phase.Paused;
            Time.timeScale = 0f;
            ui.Pause.Show();
        }

        private void ClosePause()
        {
            if (phase != Phase.Paused)
            {
                return;
            }

            Time.timeScale = 1f;
            phase = Phase.Playing;
            ui.Pause.Close();
        }

        private void RestartLevel()
        {
            firstAttempt = false;
            StartLevel();
        }

        private void OnNextClicked()
        {
            ui.Win.Close(() =>
            {
                // After the daily level the way leads back to the menu.
                if (dailyMode || levelIndex + 1 >= LevelCount)
                {
                    ShowMenu();
                    return;
                }

                levelIndex++;
                BeginLevel(StartLevel);
            });
        }

        private IEnumerator CaptureWait(float seconds)
        {
            var t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private IEnumerator Shot(string label)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory, label + ".png"));
            yield return null;
            yield return null;
        }

        // Visual check of the menu screens with fake data; never touches the save.
        private IEnumerator MenuCaptureRoutine(string directory)
        {
            Directory.CreateDirectory(directory);
            yield return null;

            // The loading screen, halfway through its bar.
            ui.Splash.Play(null);
            yield return CaptureWait(0.9f);
            yield return Shot("m0_splash");
            yield return CaptureWait(1.0f);

            ShowMenu();
            yield return CaptureWait(0.7f);
            yield return Shot("m1_menu");
            foreach (var phase in new[] { 0.04f, 0.3f, 0.55f, 0.8f, 0.97f })
            {
                ui.Menu.ForceSweep(phase);
                yield return CaptureWait(0.25f);
                yield return Shot("sweep" + Mathf.RoundToInt(phase * 100f));
            }

            ui.Menu.ForceSweep(-1f);

            // The streak page, once with a running streak and once with none, and the menu with the day's level already won.
            ui.Streak.Show(3, true, new[] { true, true, true, false, false, false, false }, 2);
            yield return CaptureWait(0.7f);
            yield return Shot("m12_streak");
            ui.Streak.Show(0, false, new bool[7], 4);
            yield return CaptureWait(0.5f);
            yield return Shot("m12b_streak_none");
            ui.Streak.CloseImmediate();
            ui.Menu.SetStatus(250, 3, true, true);
            ui.Menu.ShowNotice("You already won today's Daily!\nCome back tomorrow.");
            yield return CaptureWait(0.5f);
            yield return Shot("m1b_menu_daily_done");
            yield return CaptureWait(2.4f);
            ShowMenu();
            yield return CaptureWait(0.4f);

            // The profile, its edit window and the settings page, with made-up numbers.
            ui.Profile.Show("Cannes035", 3, 121, 141, 23, 7);
            yield return CaptureWait(0.7f);
            yield return Shot("m10_profile");
            ui.ProfileEdit.Show("Cannes035", 3);
            yield return CaptureWait(0.8f);
            yield return Shot("m10b_profile_edit");
            ui.ProfileEdit.CloseImmediate();
            ui.Profile.CloseImmediate();
            ui.Settings.Show();
            yield return CaptureWait(0.7f);
            yield return Shot("m11_settings");

            // Both switches off for a moment (the saved choice is put back right after the picture).
            var musicWas = AudioManager.MusicMuted;
            var soundWas = AudioManager.SoundMuted;
            AudioManager.SetMusicMuted(true);
            AudioManager.SetSoundMuted(true);
            ui.Settings.Show();
            yield return CaptureWait(0.5f);
            yield return Shot("m11b_settings_off");
            AudioManager.SetMusicMuted(musicWas);
            AudioManager.SetSoundMuted(soundWas);
            ui.Settings.CloseImmediate();

            ui.Menu.CloseImmediate();
            ui.Levels.Show(LevelCount, 12, i => i % 4, i => i < 11);
            yield return CaptureWait(0.7f);
            yield return Shot("m2_levels");
            ui.Levels.CloseImmediate();

            var sampleLevels = new[] { 3, 4, 29 };
            for (var s = 0; s < sampleLevels.Length; s++)
            {
                levelIndex = Mathf.Min(sampleLevels[s], LevelCount - 1);
                StartLevel();
                yield return CaptureWait(0.85f);
                yield return Shot("banner" + (levelIndex + 1));
                yield return CaptureWait(boardView.IntroDuration + 0.5f);
                yield return Shot("lvl" + (levelIndex + 1));
            }

            levelIndex = 0;
            StartLevel();
            yield return CaptureWait(boardView.IntroDuration + 1f);
            yield return Shot("m3_game_hud");

            // Three quick matches with the wand, so the combo pill, its timer and the score bar can be seen.
            for (var m = 0; m < 3; m++)
            {
                if (!controller.TryFindMagicType(out var comboType))
                {
                    break;
                }

                while (controller.State == GameState.Playing)
                {
                    var comboTile = controller.FindMagicTile(comboType);
                    if (comboTile == null || !controller.TryPick(comboTile, true))
                    {
                        break;
                    }

                    yield return CaptureWait(0.25f);
                    if (controller.Tray.CountOfType(comboType) == 0)
                    {
                        break;
                    }
                }

                yield return CaptureWait(0.5f);
            }

            yield return CaptureWait(0.3f);
            yield return Shot("combo");
            for (var k = 0; k < 5; k++)
            {
                var pickTile = FindDistinctOpenTile();
                if (pickTile != null)
                {
                    controller.TryPick(pickTile);
                }

                yield return CaptureWait(0.7f);
            }

            yield return Shot("tray5");
            OpenPause();
            yield return CaptureWait(0.8f);
            yield return Shot("m4_pause");
            ui.Pause.CloseImmediate();

            ui.Win.Show(1234, 3, "+1 Undo   +1 Shuffle");
            yield return CaptureWait(3.2f);
            yield return Shot("m5_win");
            ui.Win.CloseImmediate();

            ui.Lose.Show(456);
            yield return CaptureWait(0.8f);
            yield return Shot("m6_lose");
            ui.Lose.CloseImmediate();

            // The power-up shop and a win panel with coins and a streak (fake numbers, nothing is saved).
            ui.Shop.Show(120, new[] { 1, 2, 0 });
            yield return CaptureWait(0.8f);
            yield return Shot("m7_shop");
            ui.Shop.CloseImmediate();

            ui.Win.Show(1234, 3, "+1 Undo   +1 Wand", true, 50, "Streak: 5 days   +1 Shuffle", "Daily Complete!");
            yield return CaptureWait(3.2f);
            yield return Shot("m8_win_daily");
            ui.Win.CloseImmediate();

            // The same panel with short lines, to check that the coin and the flame stay beside their text.
            ui.Win.Show(800, 2, string.Empty, false, 20, "Streak: 1 day");
            yield return CaptureWait(3.2f);
            yield return Shot("m8b_win_short");
            ui.Win.CloseImmediate();

            // The daily level of today, made the same way as in the game.
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var generated = DailyLevel.Create(Today());
            watch.Stop();
            Debug.Log("Capture: gunluk seviye " + watch.ElapsedMilliseconds + " ms, " + generated.Placements.Count + " tas");
            var tileSet = levelDatabase.Get(0).TileSet;
            dailyData = LevelData.Create(tileSet, generated.Placements);
            dailyMode = true;
            StartLevel();
            yield return CaptureWait(0.85f);
            yield return Shot("m9_daily_banner");
            yield return CaptureWait(boardView.IntroDuration + 0.8f);
            yield return Shot("m9_daily_board");
            dailyMode = false;

            yield return CaptureWait(0.3f);
            Application.Quit();
        }

        private IEnumerator CaptureRoutine(string directory)
        {
            Directory.CreateDirectory(directory);
            yield return null;
            var count = levelDatabase != null ? levelDatabase.Count : 1;

            levelIndex = Mathf.Min(4, count - 1);
            StartLevel();
            yield return CaptureWait(0.55f);
            yield return Shot("01_level5_intro_drop");
            yield return CaptureWait(boardView.IntroDuration + 1.2f);
            yield return Shot("02_level5_ready");

            levelIndex = 0;
            StartLevel();
            yield return CaptureWait(0.6f);
            yield return Shot("03_level1_intro_drop");
            yield return CaptureWait(boardView.IntroDuration + 1.2f);
            yield return Shot("04_level1_ready");

            var placements = new List<TilePlacement>(levelData.Placements);
            if (LevelSolver.TrySolve(placements, controller.Tray.Capacity, 200000, out var order, out _))
            {
                var shotFlight = false;
                var shotBurst = false;
                var shotCombo = false;
                var shotPause = false;
                for (var step = 0; step < order.Count && controller.State == GameState.Playing; step++)
                {
                    burstSeen = false;
                    controller.TryPick(controller.Board.Tiles[order[step]]);
                    if (step == 3 && !shotFlight)
                    {
                        shotFlight = true;
                        yield return CaptureWait(0.12f);
                        yield return Shot("05_play_flying");
                    }

                    var waited = 0f;
                    while (waited < 0.5f)
                    {
                        waited += Time.unscaledDeltaTime;
                        if (burstSeen && !shotBurst)
                        {
                            shotBurst = true;
                            yield return CaptureWait(0.03f);
                            yield return Shot("06_match_burst");
                        }

                        yield return null;
                    }

                    if (controller.Combo >= 3 && !shotCombo)
                    {
                        shotCombo = true;
                        yield return Shot("07_combo_badge");
                    }

                    if (step == 12 && !shotPause)
                    {
                        shotPause = true;
                        OpenPause();
                        yield return CaptureWait(0.8f);
                        yield return Shot("08_pause");
                        ClosePause();
                        yield return CaptureWait(0.4f);
                    }
                }

                yield return CaptureWait(1.6f);
                yield return Shot("09_win_panel_early");
                yield return CaptureWait(2.6f);
                yield return Shot("10_win_panel_stars");
            }

            levelIndex = Mathf.Min(1, count - 1);
            StartLevel();
            yield return CaptureWait(boardView.IntroDuration + 1f);
            var guard = 0;
            while (controller.State == GameState.Playing && guard++ < 40)
            {
                var tile = FindDistinctOpenTile();
                if (tile == null)
                {
                    break;
                }

                controller.TryPick(tile);
                yield return CaptureWait(0.35f);
                if (controller.Tray.Count == controller.Tray.Capacity - 1)
                {
                    yield return CaptureWait(0.3f);
                    yield return Shot("11_tray_warning");
                }
            }

            yield return CaptureWait(2.2f);
            yield return Shot("12_lose_panel");
            yield return CaptureWait(0.3f);
            Application.Quit();
        }

        private BoardTile FindDistinctOpenTile()
        {
            var tiles = controller.Board.Tiles;
            BoardTile fallback = null;
            for (var i = 0; i < tiles.Count; i++)
            {
                var tile = tiles[i];
                if (tile.IsRemoved || tile.IsBlocked)
                {
                    continue;
                }

                var inTray = controller.Tray.CountOfType(tile.TypeIndex);
                if (inTray == 0)
                {
                    return tile;
                }

                if (inTray == 1 && fallback == null)
                {
                    fallback = tile;
                }
            }

            return fallback;
        }
    }
}
