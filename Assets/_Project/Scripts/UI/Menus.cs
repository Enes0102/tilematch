using System;
using System.Collections.Generic;
using Game.Audio;
using Game.Fx;
using Game.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public abstract class FullScreenView : MonoBehaviour
    {
        private CanvasGroup group;
        private Coroutine routine;

        protected RectTransform DecorHolder;
        private bool decorBuilt;

        public bool IsOpen { get; private set; }

        protected static T CreateRoot<T>(RectTransform parent, string name, string artName = "bg_menu", bool page = false) where T : FullScreenView
        {
            var rt = UiKit.Rect(name, parent);
            UiKit.Stretch(rt);
            var view = rt.gameObject.AddComponent<T>();
            view.group = rt.gameObject.AddComponent<CanvasGroup>();

            if (page)
            {
                // A plain crimson page (profile, settings): an opaque gradient, no decor.
                var pageBack = UiKit.Img(rt, "Background", PageKit.Background, Color.white, 1f, false);
                UiKit.Stretch(pageBack.rectTransform);
                pageBack.raycastTarget = true;
                view.DecorHolder = UiKit.Rect("Decor", rt);
                UiKit.Stretch(view.DecorHolder);
                rt.gameObject.SetActive(false);
                return view;
            }

            var backgroundArt = UiArt.Get(artName) ?? UiArt.Get("bg_menu");
            if (backgroundArt != null)
            {
                // The artist's picture is square: scale it to cover the screen and let the edges go off-screen.
                var picture = UiKit.Img(rt, "Background", backgroundArt, Color.white, 1f, false);
                picture.raycastTarget = true;
                var pictureRect = picture.rectTransform;
                pictureRect.anchorMin = new Vector2(0.5f, 0.5f);
                pictureRect.anchorMax = new Vector2(0.5f, 0.5f);
                pictureRect.pivot = new Vector2(0.5f, 0.5f);
                var fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = backgroundArt.rect.width / backgroundArt.rect.height;
                view.DecorHolder = UiKit.Rect("Decor", rt);
                UiKit.Stretch(view.DecorHolder);
                rt.gameObject.SetActive(false);
                return view;
            }

            var background = UiKit.Img(rt, "Background", UiKit.CreateBackgroundSprite(), Color.white, 1f, false);
            UiKit.Stretch(background.rectTransform);
            background.raycastTarget = true;

            var bubbles = new[]
            {
                new Vector3(-0.32f, 0.82f, 620f), new Vector3(0.38f, 0.58f, 480f), new Vector3(-0.28f, 0.3f, 560f),
                new Vector3(0.3f, 0.08f, 700f), new Vector3(-0.1f, 0.96f, 380f)
            };
            for (var i = 0; i < bubbles.Length; i++)
            {
                var bubble = UiKit.Img(rt, "Bubble" + i, UiSprites.SoftCircle, new Color(1f, 0.98f, 0.75f, 0.30f), 1f, false);
                UiKit.Place(bubble.rectTransform, new Vector2(0.5f + bubbles[i].x, bubbles[i].y), new Vector2(bubbles[i].z, bubbles[i].z), Vector2.zero);
            }

            // Little glints scattered over the background.
            var glints = new[]
            {
                new Vector3(0.12f, 0.9f, 46f), new Vector3(0.86f, 0.78f, 34f), new Vector3(0.08f, 0.52f, 30f),
                new Vector3(0.92f, 0.36f, 42f), new Vector3(0.2f, 0.14f, 36f), new Vector3(0.78f, 0.05f, 32f), new Vector3(0.5f, 0.62f, 26f)
            };
            for (var i = 0; i < glints.Length; i++)
            {
                var glint = UiKit.Img(rt, "Glint" + i, UiSprites.Sparkle4, new Color(1f, 1f, 1f, 0.8f), 1f, false);
                UiKit.Place(glint.rectTransform, new Vector2(glints[i].x, glints[i].y), new Vector2(glints[i].z, glints[i].z), Vector2.zero);
                var twinkle = glint.gameObject.AddComponent<Twinkle>();
                twinkle.Speed = 1.3f + (i % 3) * 0.5f;
                twinkle.Phase = i * 1.9f;
            }

            view.DecorHolder = UiKit.Rect("Decor", rt);
            UiKit.Stretch(view.DecorHolder);

            rt.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Fills the screen with floating fruit tiles (built once, from the game's own tile art).</summary>
        public void SetDecor(Sprite baseSprite, IReadOnlyList<Sprite> faces, Vector4[] spots)
        {
            if (decorBuilt || baseSprite == null || faces == null || faces.Count == 0)
            {
                return;
            }

            decorBuilt = true;
            FloatingCards.Create(DecorHolder, "Cards", baseSprite, faces, spots, Color.white, 0);
        }

        protected void Open(bool fadeIn = true)
        {
            IsOpen = true;
            gameObject.SetActive(true);
            Tween.Stop(this, ref routine);
            if (!fadeIn)
            {
                group.alpha = 1f;
                return;
            }

            group.alpha = 0f;
            routine = Tween.Run(this, 0.25f, EaseType.OutQuad, k => group.alpha = k, null, true);
        }

        public void CloseImmediate()
        {
            IsOpen = false;
            Tween.Stop(this, ref routine);
            gameObject.SetActive(false);
        }
    }

    public sealed class MainMenuView : FullScreenView
    {
        private PressButton playButton;
        private PressButton levelsButton;
        private Image playGlow;
        private AvatarView avatar;
        private bool pulsing;

        private PressButton dailyButton;
        private TextMeshProUGUI streakLabel;
        private TextMeshProUGUI coinLabel;
        private RectTransform streakFlameLit;
        private RectTransform streakFlameDim;
        private CanvasGroup notice;
        private TextMeshProUGUI noticeLabel;
        private Coroutine noticeRoutine;

        public event Action PlayClicked;
        public event Action LevelsClicked;
        public event Action DailyClicked;
        public event Action ProfileClicked;
        public event Action SettingsClicked;
        public event Action StreakClicked;

        public void SetDecor(Sprite baseSprite, IReadOnlyList<Sprite> faces)
        {
            // The full-screen picture already fills the scene: no floating tiles on top of it.
            if (UiArt.Get("bg_home") != null)
            {
                return;
            }

            SetDecor(baseSprite, faces, FloatingCards.MenuSpots);
        }

        // A cream capsule with an icon that overhangs its left end (a coin, or a lit and a dimmed flame to switch between) and a number.
        private TextMeshProUGUI BuildTopPill(RectTransform bar, string name, float x, out RectTransform flameLit, out RectTransform flameDim, bool coin, out PressButton button)
        {
            var root = UiKit.Rect(name, bar);
            UiKit.Place(root, new Vector2(0.5f, 1f), new Vector2(280f, 96f), new Vector2(x, -112f));

            // The streak capsule can be pressed (it opens the streak page); the coin capsule is only for show.
            var visual = root;
            button = null;
            if (!coin)
            {
                var hit = root.gameObject.AddComponent<Image>();
                hit.color = new Color(0f, 0f, 0f, 0f);
                hit.raycastTarget = true;
                button = root.gameObject.AddComponent<PressButton>();
                visual = UiKit.Rect("Visual", root);
                UiKit.Stretch(visual);
                var group = visual.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                var disabled = UiKit.Rect("Disabled", visual);
                disabled.gameObject.SetActive(false);
                button.Setup(root, visual, group, disabled.gameObject, null, null);
            }

            var shadow = UiKit.Img(visual, "Shadow", UiSprites.SoftShadow, new Color(0.05f, 0.1f, 0.2f, 0.3f));
            UiKit.Stretch(shadow.rectTransform, -10, -22, -10, 4);
            UiKit.SlicedArt(visual, "Rim", UiSprites.Capsule, 96f, Palette.Hex("D9A455"));
            var plate = UiKit.SlicedArt(visual, "Plate", UiSprites.Capsule, 86f, Palette.Hex("FFF1D6"));
            UiKit.Stretch(plate.rectTransform, 5, 5, 5, 7);

            flameLit = null;
            flameDim = null;
            if (coin)
            {
                var icon = GameIcons.Coin(visual, "Coin", 112f);
                UiKit.Place(icon, new Vector2(0.5f, 0.5f), new Vector2(112f, 112f), new Vector2(-108f, 2f));
            }
            else
            {
                flameLit = GameIcons.FlameIcon(visual, "FlameLit", 108f, true);
                UiKit.Place(flameLit, new Vector2(0.5f, 0.5f), new Vector2(108f, 108f), new Vector2(-108f, 4f));
                flameDim = GameIcons.FlameIcon(visual, "FlameDim", 108f, false);
                UiKit.Place(flameDim, new Vector2(0.5f, 0.5f), new Vector2(108f, 108f), new Vector2(-108f, 4f));
            }

            var label = UiKit.Label(visual, "Value", "0", 62f, PageKit.Brown, PageKit.Brown, 0f, false, true);
            UiKit.Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(160f, 90f), new Vector2(30f, 0f));
            label.gameObject.AddComponent<CurvedText>();
            return label;
        }

        /// <summary>The picture shown in the corner (the chosen fruit).</summary>
        public void SetProfile(int avatarIndex)
        {
            avatar.Set(avatarIndex);
        }

        /// <summary>Shows the coins, the streak (the flame burns while today's win is in) and whether the daily level is still to play.</summary>
        public void SetStatus(int coins, int streak, bool wonToday, bool dailyCleared)
        {
            coinLabel.SetText("{0}", coins);
            streakLabel.SetText("{0}", streak);
            streakFlameLit.gameObject.SetActive(streak > 0 && wonToday);
            streakFlameDim.gameObject.SetActive(!(streak > 0 && wonToday));
            // Once the day's level is won, the button is dimmed; pressing it says why instead of starting a level.
            dailyButton.Interactable = !dailyCleared;
        }

        /// <summary>A short message in the middle of the screen that fades away by itself.</summary>
        public void ShowNotice(string text)
        {
            noticeLabel.SetText(text);
            notice.gameObject.SetActive(true);
            Tween.Stop(this, ref noticeRoutine);
            noticeRoutine = Tween.Run(this, 2.6f, EaseType.Linear, k =>
            {
                notice.alpha = Mathf.Clamp01(Mathf.Min(k * 14f, (1f - k) * 6f));
            }, () => notice.gameObject.SetActive(false), true);
        }

        /// <summary>Freezes the light on both menu buttons at a point of its run (a negative value releases it). For screenshots.</summary>
        public void ForceSweep(float progress)
        {
            playButton.ForceSweep(progress);
            levelsButton.ForceSweep(progress);
        }

        public static MainMenuView Create(RectTransform parent)
        {
            var view = CreateRoot<MainMenuView>(parent, "MainMenu", "bg_home");
            var root = (RectTransform)view.transform;

            // The picture fills the screen; only the three buttons sit in the lower part, under the scene.
            // A warm halo behind the main button draws the eye to it.
            view.playGlow = UiKit.Img(root, "PlayGlow", UiSprites.SoftCircle, new Color(0.75f, 1f, 0.45f, 0.55f), 1f, false);
            UiKit.Place(view.playGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1000f, 480f), new Vector2(0f, -470f));

            view.playButton = UiKit.Button(root, "Play", new Vector2(700f, 190f), Palette.MintDark, "Play", 104f, UiSprites.Play, false, true);
            UiKit.Place(view.playButton.Root, new Vector2(0.5f, 0.5f), new Vector2(700f, 190f), new Vector2(0f, -470f));
            view.playButton.Clicked += () => view.PlayClicked?.Invoke();
            view.playButton.EnableSweep();
            UiKit.GoldOutline(view.playButton);

            // Under Play, side by side: a warm orange Levels button and a blue Daily button (one extra hard level every day).
            var levels = UiKit.Button(root, "Levels", new Vector2(340f, 170f), Palette.Orange, "Levels", 66f, null, false, true);
            UiKit.Place(levels.Root, new Vector2(0.5f, 0.5f), new Vector2(340f, 170f), new Vector2(-180f, -700f));
            levels.EnableSweep(4.1f);
            UiKit.GoldOutline(levels);
            view.levelsButton = levels;
            levels.Clicked += () => view.LevelsClicked?.Invoke();

            view.dailyButton = UiKit.Button(root, "Daily", new Vector2(340f, 170f), Palette.Blue, "Daily", 66f, GameIcons.Calendar, false, true);
            UiKit.Place(view.dailyButton.Root, new Vector2(0.5f, 0.5f), new Vector2(340f, 170f), new Vector2(180f, -700f));
            view.dailyButton.Clicked += () => view.DailyClicked?.Invoke();
            view.dailyButton.Rejected += () => view.ShowNotice("You already won today's Daily!\nCome back tomorrow.");
            view.dailyButton.EnableSweep(3.7f);
            UiKit.GoldOutline(view.dailyButton);
            // The calendar sits beside the word; both move a little to the right so the picture stays inside the button.
            view.dailyButton.Label.rectTransform.anchoredPosition += new Vector2(34f, 0f);

            // The message for a button that cannot be pressed today.
            var noticeCard = PageKit.Card(root, "Notice", new Vector2(0.5f, 0.5f), new Vector2(900f, 250f), new Vector2(0f, -190f));
            view.notice = noticeCard.gameObject.AddComponent<CanvasGroup>();
            view.notice.blocksRaycasts = false;
            view.noticeLabel = UiKit.Label(noticeCard, "Text", string.Empty, 46f, PageKit.Brown, PageKit.Brown, 0f, false, true);
            UiKit.Stretch(view.noticeLabel.rectTransform);
            noticeCard.gameObject.SetActive(false);

            // The top bar (below any notch): the profile picture, the coins, the streak and the settings gear.
            var bar = UiKit.Rect("TopBar", root);
            UiKit.Stretch(bar);
            bar.gameObject.AddComponent<SafeAreaFitter>();

            var avatarButton = AvatarKit.BuildButton(bar, "Profile", 180f, new Vector2(0f, 1f), new Vector2(106f, -112f), out view.avatar);
            avatarButton.Clicked += () => view.ProfileClicked?.Invoke();

            view.coinLabel = view.BuildTopPill(bar, "CoinPill", -150f, out _, out _, true, out _);
            view.streakLabel = view.BuildTopPill(bar, "StreakPill", 150f, out view.streakFlameLit, out view.streakFlameDim, false, out var streakButton);
            streakButton.Clicked += () => view.StreakClicked?.Invoke();

            var gear = PageKit.RoundIconButton(bar, "Settings", new Vector2(1f, 1f), new Vector2(-92f, -112f), 118f, PageKit.GearIcon);
            gear.Clicked += () => view.SettingsClicked?.Invoke();
            return view;
        }

        public void Show(int levelNumber, int totalStars, int maxStars)
        {
            // The menu shows no title, level or star count any more (they are on the profile page and the Play button).
            // Solid from the first frame: a fade-in would show the game screen behind it for a moment.
            pulsing = true;
            Open(false);
        }

        private void Update()
        {
            if (!IsOpen || !pulsing)
            {
                return;
            }

            var t = Time.unscaledTime;
            var s = 1f + 0.035f * Mathf.Sin(t * 3.5f);
            playButton.Root.localScale = new Vector3(s, s, 1f);
            var glow = playGlow.color;
            glow.a = 0.4f + 0.2f * Mathf.Sin(t * 3.5f);
            playGlow.color = glow;
        }
    }

    public sealed class LevelSelectView : FullScreenView
    {
        private const int Columns = 5;
        private const int PerPage = 25;
        private const float CellX = 200f;
        private const float CellY = 240f;

        private static readonly Color StarOff = new Color(0.1f, 0.3f, 0.34f, 1f);

        private PressButton[] cells = new PressButton[0];
        private Image[][] cellStars = new Image[0][];
        private CanvasGroup[] hardBadges = new CanvasGroup[0];
        private GameObject[] plates = new GameObject[0];
        private GameObject[] locks = new GameObject[0];
        private RectTransform grid;
        private TextMeshProUGUI starsLabel;
        private TextMeshProUGUI pageLabel;
        private PressButton previousButton;
        private PressButton nextButton;
        private int page;
        private int pageCount = 1;

        public event Action<int> LevelChosen;
        public event Action BackClicked;

        public void SetDecor(Sprite baseSprite, IReadOnlyList<Sprite> faces)
        {
            SetDecor(baseSprite, faces, FloatingCards.LevelSelectSpots);
        }

        public static LevelSelectView Create(RectTransform parent)
        {
            var view = CreateRoot<LevelSelectView>(parent, "LevelSelect");
            var root = (RectTransform)view.transform;

            UiKit.Place(UiKit.Ribbon(root, "Title", new Vector2(560f, 150f), Palette.Orange, "Levels", 92f), new Vector2(0.5f, 0.5f), new Vector2(560f, 150f), new Vector2(0f, 1000f));

            // The total star count sits on a dark pill with a gold star, so it reads clearly over any background.
            var starsPlate = UiKit.Img(root, "StarsPlate", UiSprites.Round, new Color(0.05f, 0.27f, 0.22f, 0.92f), 0.5f);
            UiKit.Place(starsPlate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(560f, 110f), new Vector2(0f, 715f));
            var starsIcon = UiKit.Img(starsPlate.rectTransform, "Icon", UiSprites.Star, Palette.Yellow, 1f, false);
            UiKit.Place(starsIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(76f, 76f), new Vector2(-200f, 0f));
            view.starsLabel = UiKit.Label(starsPlate.rectTransform, "Stars", "0 / 300", 66f, Palette.Cream);
            UiKit.Place(view.starsLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(380f, 96f), new Vector2(35f, 0f));

            view.grid = UiKit.Rect("Grid", root);
            UiKit.Place(view.grid, new Vector2(0.5f, 0.5f), new Vector2(1000f, 1200f), new Vector2(0f, 40f));

            var back = UiKit.Button(root, "Back", new Vector2(520f, 140f), Palette.Blue, "Back", 78f);
            UiKit.Place(back.Root, new Vector2(0.5f, 0.5f), new Vector2(520f, 140f), new Vector2(0f, -900f));
            back.Clicked += () => view.BackClicked?.Invoke();

            // Levels come 30 to a page: arrows either side of Back, and the page number below the grid.
            view.previousButton = UiKit.Button(root, "Previous", new Vector2(150f, 140f), Palette.Blue, "<", 90f);
            UiKit.Place(view.previousButton.Root, new Vector2(0.5f, 0.5f), new Vector2(150f, 140f), new Vector2(-420f, -900f));
            view.previousButton.Clicked += () => view.SetPage(view.page - 1);
            view.nextButton = UiKit.Button(root, "Next", new Vector2(150f, 140f), Palette.Blue, ">", 90f);
            UiKit.Place(view.nextButton.Root, new Vector2(0.5f, 0.5f), new Vector2(150f, 140f), new Vector2(420f, -900f));
            view.nextButton.Clicked += () => view.SetPage(view.page + 1);
            view.pageLabel = UiKit.Label(root, "Page", "1 / 1", 54f, Palette.Forest, Palette.Forest, 0f, false);
            UiKit.Place(view.pageLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(500f, 70f), new Vector2(0f, -690f));
            return view;
        }

        private void SetPage(int value)
        {
            page = Mathf.Clamp(value, 0, pageCount - 1);
            for (var i = 0; i < cells.Length; i++)
            {
                cells[i].Root.gameObject.SetActive(i / PerPage == page);
            }

            previousButton.Interactable = page > 0;
            nextButton.Interactable = page < pageCount - 1;
            previousButton.Root.gameObject.SetActive(pageCount > 1);
            nextButton.Root.gameObject.SetActive(pageCount > 1);
            pageLabel.gameObject.SetActive(pageCount > 1);
            pageLabel.SetText((page + 1) + " / " + pageCount);
        }

        public void Show(int levelCount, int unlocked, Func<int, int> starsOf, Func<int, bool> clearedOf, int focusLevel = -1)
        {
            Build(levelCount);
            var total = 0;
            for (var i = 0; i < levelCount; i++)
            {
                var open = i < unlocked;
                var cleared = clearedOf(i);
                var stars = starsOf(i);
                total += stars;
                var cell = cells[i];
                cell.Interactable = open;
                var done = cleared || i < unlocked - 1;
                var hard = LevelPresets.IsHard(i);
                var color = !open ? Palette.Gray
                    : hard ? Palette.HardRed
                    : done ? Palette.MintDark : Palette.Orange;
                UiKit.Recolor(cell, color);
                var ring = cell.Root.Find("Visual/Outline");
                if (hard && open && ring != null)
                {
                    ring.GetComponent<Image>().color = Palette.Yellow;
                }

                if (hardBadges[i] != null)
                {
                    hardBadges[i].alpha = open ? 1f : 0.65f;
                }

                locks[i].SetActive(!open);
                plates[i].SetActive(open);
                cell.Label.color = open ? Palette.Cream : new Color(0.9f, 0.93f, 0.9f, 0.75f);
                for (var s = 0; s < cellStars[i].Length; s++)
                {
                    UiKit.SetStar(cellStars[i][s], s < stars && cleared, StarOff);
                    cellStars[i][s].gameObject.SetActive(open);
                }
            }

            starsLabel.SetText(total + " / " + (levelCount * 3));
            pageCount = Mathf.Max(1, (levelCount + PerPage - 1) / PerPage);
            // Open on the page of the level the player is up to.
            SetPage((Mathf.Clamp(focusLevel < 0 ? unlocked : focusLevel, 1, levelCount) - 1) / PerPage);
            Open();
        }

        private void Build(int levelCount)
        {
            if (cells.Length == levelCount)
            {
                return;
            }

            for (var i = grid.childCount - 1; i >= 0; i--)
            {
                Destroy(grid.GetChild(i).gameObject);
            }

            cells = new PressButton[levelCount];
            hardBadges = new CanvasGroup[levelCount];
            plates = new GameObject[levelCount];
            locks = new GameObject[levelCount];
            cellStars = new Image[levelCount][];
            var rows = (Mathf.Min(levelCount, PerPage) + Columns - 1) / Columns;
            for (var i = 0; i < levelCount; i++)
            {
                var index = i;
                var local = i % PerPage;
                var column = local % Columns;
                var row = local / Columns;
                var x = (column - (Columns - 1) * 0.5f) * CellX;
                var y = ((rows - 1) * 0.5f - row) * CellY + 20f;

                var cell = UiKit.Button(grid, "Level" + (i + 1), new Vector2(160f, 150f), Palette.MintDark, (i + 1).ToString(), 80f, null, true);
                UiKit.Place(cell.Root, new Vector2(0.5f, 0.5f), new Vector2(160f, 150f), new Vector2(x, y));
                cell.Clicked += () => LevelChosen?.Invoke(index);
                cells[i] = cell;

                // A dark plate under the button holds the stars like a little shelf.
                var plateArt = UiArt.Get("star_plate");
                var plate = plateArt != null
                    ? UiKit.Img(cell.Root, "StarPlate", plateArt, Color.white, 1f, false)
                    : UiKit.Img(cell.Root, "StarPlate", UiSprites.Round, new Color(0.02f, 0.24f, 0.3f, 0.6f), 0.35f);
                UiKit.Place(plate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(150f, 50f), new Vector2(0f, -126f));
                plates[i] = plate.gameObject;

                cellStars[i] = new Image[3];
                for (var s = 0; s < 3; s++)
                {
                    var star = UiKit.Img(cell.Root, "Star" + s, UiSprites.Star, StarOff, 1f, false);
                    UiKit.Place(star.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(44f, 44f), new Vector2((s - 1) * 46f, -124f + Mathf.Abs(s - 1) * 4f));
                    cellStars[i][s] = star;
                }

                // Locked levels get a padlock badge.
                var padlock = UiKit.Rect("Lock", cell.Root);
                UiKit.Place(padlock, new Vector2(0f, 1f), new Vector2(78f, 78f), new Vector2(4f, -4f));
                var darkBadge = UiArt.Get("badge_dark");
                if (darkBadge != null)
                {
                    var padBadge = UiKit.Img(padlock, "Badge", darkBadge, Color.white, 1f, false);
                    UiKit.Stretch(padBadge.rectTransform, -8, -8, -8, -8);
                }
                else
                {
                    var padRing = UiKit.Img(padlock, "Ring", UiSprites.Circle, new Color(0.88f, 0.94f, 0.98f, 1f), 1f, false);
                    UiKit.Stretch(padRing.rectTransform, -6, -6, -6, -6);
                    var padBack = UiKit.Img(padlock, "Back", UiSprites.Circle, new Color(0.2f, 0.3f, 0.45f, 1f), 1f, false);
                    UiKit.Stretch(padBack.rectTransform);
                }

                var padIcon = UiKit.LockIcon(padlock, "Icon", 50f, Palette.Yellow, new Color(0.82f, 0.88f, 0.94f, 1f), new Color(0.08f, 0.14f, 0.26f, 1f));
                UiKit.Place(padIcon, new Vector2(0.5f, 0.5f), new Vector2(50f, 50f), new Vector2(0f, 0f));
                locks[i] = padlock.gameObject;

                if (LevelPresets.IsHard(i))
                {
                    var badge = UiKit.Rect("HardBadge", cell.Root);
                    UiKit.Place(badge, new Vector2(1f, 1f), new Vector2(82f, 82f), new Vector2(-2f, -2f));
                    var redBadge = UiArt.Get("badge_red");
                    if (redBadge != null)
                    {
                        var hardBadgeImage = UiKit.Img(badge, "Badge", redBadge, Color.white, 1f, false);
                        UiKit.Stretch(hardBadgeImage.rectTransform, -8, -8, -8, -8);
                    }
                    else
                    {
                        var badgeRing = UiKit.Img(badge, "Ring", UiSprites.Circle, Palette.Yellow, 1f, false);
                        UiKit.Stretch(badgeRing.rectTransform, -6, -6, -6, -6);
                        var badgeBack = UiKit.Img(badge, "Back", UiSprites.Circle, Palette.HardDark, 1f, false);
                        UiKit.Stretch(badgeBack.rectTransform);
                    }

                    var skull = UiKit.SkullIcon(badge, "Skull", 60f, Palette.Bone, Palette.HardDark);
                    UiKit.Place(skull, new Vector2(0.5f, 0.5f), new Vector2(60f, 60f), new Vector2(0f, 2f));
                    hardBadges[i] = badge.gameObject.AddComponent<CanvasGroup>();
                }
            }
        }
    }
}
