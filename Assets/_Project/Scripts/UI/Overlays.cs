using System;
using Game.Audio;
using Game.Core;
using Game.Fx;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public abstract class OverlayBase : MonoBehaviour
    {
        protected Image Dim;
        protected RectTransform Panel;
        private Coroutine routine;

        public bool IsOpen { get; private set; }

        private bool decorBuilt;

        /// <summary>Fruit tiles peeking out from behind the panel, and optionally a rotating sunburst behind everything.</summary>
        public void SetDecor(Sprite baseSprite, System.Collections.Generic.IReadOnlyList<Sprite> faces, Color tint, bool rays)
        {
            if (decorBuilt || baseSprite == null || faces == null || faces.Count == 0)
            {
                return;
            }

            decorBuilt = true;
            var cards = FloatingCards.Create(Panel, "Cards", baseSprite, faces, FloatingCards.PanelSpots, tint, 3);
            cards.transform.SetAsFirstSibling();
            if (rays)
            {
                var burst = UiKit.Img(Panel, "Rays", UiSprites.Rays, new Color(1f, 0.9f, 0.45f, 0.5f), 1f, false);
                UiKit.Place(burst.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(2000f, 2000f), new Vector2(0f, 180f));
                burst.gameObject.AddComponent<Spinner>().DegreesPerSecond = 9f;
                burst.transform.SetAsFirstSibling();
            }
        }

        protected static T CreateRoot<T>(RectTransform parent, string name, Vector2 panelSize, float dimAlpha) where T : OverlayBase
        {
            var rt = UiKit.Rect(name, parent);
            UiKit.Stretch(rt);
            var overlay = rt.gameObject.AddComponent<T>();
            overlay.Dim = rt.gameObject.AddComponent<Image>();
            overlay.Dim.color = new Color(0.04f, 0.12f, 0.05f, 0f);
            overlay.Dim.raycastTarget = true;
            overlay.DimTarget = dimAlpha;
            overlay.Panel = UiKit.Panel(rt, "Panel", panelSize, Palette.Cream);
            rt.gameObject.SetActive(false);
            return overlay;
        }

        private float DimTarget { get; set; }

        protected void Open()
        {
            IsOpen = true;
            gameObject.SetActive(true);
            Tween.Stop(this, ref routine);
            Dim.color = new Color(0.04f, 0.12f, 0.05f, 0f);
            Panel.localScale = Vector3.one * 0.55f;
            routine = Tween.Run(this, 0.42f, EaseType.OutBack, k =>
            {
                var s = Mathf.LerpUnclamped(0.55f, 1f, k);
                Panel.localScale = new Vector3(s, s, 1f);
                Dim.color = new Color(0.04f, 0.12f, 0.05f, DimTarget * Mathf.Clamp01(k * 1.6f));
            }, null, true);
        }

        public void Close(Action done = null)
        {
            if (!IsOpen)
            {
                done?.Invoke();
                return;
            }

            IsOpen = false;
            Tween.Stop(this, ref routine);
            routine = Tween.Run(this, 0.22f, EaseType.InBack, k =>
            {
                var s = Mathf.LerpUnclamped(1f, 0.6f, k);
                Panel.localScale = new Vector3(s, s, 1f);
                Dim.color = new Color(0.04f, 0.12f, 0.05f, DimTarget * (1f - k));
            }, () =>
            {
                gameObject.SetActive(false);
                done?.Invoke();
            }, true);
        }

        public void CloseImmediate()
        {
            IsOpen = false;
            Tween.Stop(this, ref routine);
            gameObject.SetActive(false);
        }
    }

    public sealed class PauseView : OverlayBase
    {
        private PressButton soundButton;

        public event Action ResumeClicked;
        public event Action RestartClicked;
        public event Action MenuClicked;

        public static PauseView Create(RectTransform parent)
        {
            var view = CreateRoot<PauseView>(parent, "PauseOverlay", new Vector2(780f, 1100f), 0.62f);
            var panel = view.Panel;
            UiKit.Ribbon(panel, "Ribbon", new Vector2(600f, 150f), Palette.Blue, "Paused", 78f).anchoredPosition = new Vector2(0f, 550f);

            var resume = UiKit.Button(panel, "Resume", new Vector2(560f, 140f), Palette.MintDark, "Resume", 68f, UiSprites.Play);
            UiKit.Place(resume.Root, new Vector2(0.5f, 0.5f), new Vector2(560f, 140f), new Vector2(0f, 150f));
            resume.Clicked += () => view.ResumeClicked?.Invoke();

            var restart = UiKit.Button(panel, "Restart", new Vector2(560f, 140f), Palette.Orange, "Restart", 68f, UiSprites.Retry);
            UiKit.Place(restart.Root, new Vector2(0.5f, 0.5f), new Vector2(560f, 140f), new Vector2(0f, -45f));
            restart.Clicked += () => view.RestartClicked?.Invoke();

            view.soundButton = UiKit.Button(panel, "Sound", new Vector2(560f, 140f), Palette.Blue, "Sound On", 64f, UiSprites.SoundOn);
            UiKit.Place(view.soundButton.Root, new Vector2(0.5f, 0.5f), new Vector2(560f, 140f), new Vector2(0f, -240f));

            var menu = UiKit.Button(panel, "Menu", new Vector2(560f, 140f), Palette.Red, "Menu", 68f);
            UiKit.Place(menu.Root, new Vector2(0.5f, 0.5f), new Vector2(560f, 140f), new Vector2(0f, -435f));
            menu.Clicked += () => view.MenuClicked?.Invoke();
            view.soundButton.Clicked += () => AudioManager.SetMuted(!AudioManager.Muted);
            AudioManager.MuteChanged += view.OnMuteChanged;
            return view;
        }

        private void OnDestroy()
        {
            AudioManager.MuteChanged -= OnMuteChanged;
        }

        private void OnMuteChanged(bool muted)
        {
            RefreshSound();
        }

        private void RefreshSound()
        {
            var muted = AudioManager.Muted;
            soundButton.Label.SetText(muted ? "Sound Off" : "Sound On");
            soundButton.Icon.sprite = muted ? UiSprites.SoundOff : UiSprites.SoundOn;
        }

        public void Show()
        {
            RefreshSound();
            Open();
        }
    }

    public sealed class WinView : OverlayBase
    {
        private readonly Image[] gold = new Image[3];
        private readonly RectTransform[] starRects = new RectTransform[3];
        private TextMeshProUGUI scoreLabel;
        private TextMeshProUGUI rewardLabel;
        private TextMeshProUGUI coinsLabel;
        private TextMeshProUGUI streakLabel;
        private RectTransform streakFlame;
        private RectTransform coinIcon;
        private IconBesideText coinRow;
        private IconBesideText streakRow;
        private TextMeshProUGUI ribbonLabel;
        private PressButton nextButton;
        private bool pulsing;

        public event Action NextClicked;

        public static WinView Create(RectTransform parent)
        {
            var view = CreateRoot<WinView>(parent, "WinOverlay", new Vector2(840f, 1200f), 0.55f);
            var panel = view.Panel;
            var ribbon = UiKit.Ribbon(panel, "Ribbon", new Vector2(760f, 168f), Palette.Orange, "Level Complete!", 84f);
            ribbon.anchoredPosition = new Vector2(0f, 630f);
            view.ribbonLabel = ribbon.Find("Label").GetComponent<TextMeshProUGUI>();

            var sizes = new[] { 210f, 270f, 210f };
            var xs = new[] { -240f, 0f, 240f };
            var ys = new[] { 235f, 290f, 235f };
            for (var i = 0; i < 3; i++)
            {
                var star = UiKit.Rect("Star" + i, panel);
                UiKit.Place(star, new Vector2(0.5f, 0.5f), new Vector2(sizes[i], sizes[i]), new Vector2(xs[i], ys[i]));
                star.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 10f : i == 2 ? -10f : 0f);
                UiKit.BuildStar(star, sizes[i], out _, out var fill);
                fill.rectTransform.localScale = Vector3.zero;
                view.gold[i] = fill;
                view.starRects[i] = fill.rectTransform;
            }

            var caption = UiKit.Label(panel, "Caption", "SCORE", 52f, Palette.Forest, Palette.Forest, 0f, false);
            UiKit.Place(caption.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(600f, 70f), new Vector2(0f, 55f));
            view.scoreLabel = UiKit.Label(panel, "Score", "0", 140f, Palette.Orange, Palette.ForestDark, 0.3f);
            UiKit.Place(view.scoreLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(700f, 170f), new Vector2(0f, -40f));

            view.rewardLabel = UiKit.Label(panel, "Reward", string.Empty, 50f, Palette.Forest, Palette.Forest, 0f, false);
            UiKit.Place(view.rewardLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(760f, 80f), new Vector2(0f, -170f));

            // The coins won, with a coin beside the number.
            view.coinsLabel = UiKit.Label(panel, "Coins", string.Empty, 62f, Palette.Orange, Palette.ForestDark, 0.24f, true, true);
            // The coin and the number are placed as one group in Show, centred whatever the number is.
            UiKit.Place(view.coinsLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(300f, 84f), new Vector2(125f, -250f));
            view.coinIcon = GameIcons.Coin(panel, "CoinIcon", 76f);
            UiKit.Place(view.coinIcon, new Vector2(0.5f, 0.5f), new Vector2(76f, 76f), new Vector2(-70f, -250f));
            view.coinRow = AddRow(view.coinsLabel, view.coinIcon, 76f, -250f, 84f, 0f);

            // The daily streak, with a flame beside it.
            view.streakLabel = UiKit.Label(panel, "Streak", string.Empty, 50f, Palette.Forest, Palette.Forest, 0f, false);
            UiKit.Place(view.streakLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(560f, 70f), new Vector2(40f, -330f));
            view.streakFlame = GameIcons.FlameIcon(panel, "StreakFlame", 78f);
            UiKit.Place(view.streakFlame, new Vector2(0.5f, 0.5f), new Vector2(78f, 78f), new Vector2(-310f, -326f));
            view.streakRow = AddRow(view.streakLabel, view.streakFlame, 78f, -330f, 70f, 4f);

            view.nextButton = UiKit.Button(panel, "Next", new Vector2(580f, 160f), Palette.Orange, "Next", 84f, UiSprites.Play, centreText: true);
            UiKit.Place(view.nextButton.Root, new Vector2(0.5f, 0.5f), new Vector2(580f, 160f), new Vector2(0f, -475f));
            view.nextButton.Clicked += () => view.NextClicked?.Invoke();
            return view;
        }

        public void Show(int score, int stars, string reward, bool hard = false, int coins = 0, string streakText = null, string title = null)
        {
            ribbonLabel.SetText(title ?? (hard ? "Hard Level Clear!" : "Level Complete!"));
            rewardLabel.SetText(reward ?? string.Empty);
            var coinText = coins > 0 ? "+" + coins : string.Empty;
            coinsLabel.SetText(coinText);
            coinIcon.gameObject.SetActive(coins > 0);
            streakLabel.SetText(streakText ?? string.Empty);
            streakFlame.gameObject.SetActive(!string.IsNullOrEmpty(streakText));

            pulsing = false;
            scoreLabel.SetText("{0}", 0);
            nextButton.Root.localScale = Vector3.zero;
            nextButton.Interactable = false;
            for (var i = 0; i < 3; i++)
            {
                starRects[i].localScale = Vector3.zero;
            }

            Open();

            // The panel is on screen now, so the lines can be measured and the icons put right beside them.
            coinRow.Apply();
            streakRow.Apply();
            Tween.Run(this, 1.1f, EaseType.OutCubic, k => scoreLabel.SetText("{0}", Mathf.RoundToInt(score * k)), null, true, 0.55f);
            for (var i = 0; i < stars; i++)
            {
                var index = i;
                Tween.Run(this, 0.6f, EaseType.OutElastic, k =>
                {
                    var s = Mathf.LerpUnclamped(0f, 1f, k);
                    starRects[index].localScale = new Vector3(s, s, 1f);
                }, null, true, 0.75f + i * 0.45f);
                Tween.Run(this, 0.01f, EaseType.Linear, null, () => AudioManager.Play(SoundId.Star, 1f, 1f + index * 0.14f, false), true, 0.75f + i * 0.45f);
            }

            var buttonDelay = 0.75f + Mathf.Max(0, stars) * 0.45f + 0.15f;
            Tween.Run(this, 0.45f, EaseType.OutBack, k =>
            {
                var s = Mathf.LerpUnclamped(0f, 1f, k);
                nextButton.Root.localScale = new Vector3(s, s, 1f);
            }, () =>
            {
                nextButton.Interactable = true;
                pulsing = true;
            }, true, buttonDelay);
        }

        // An icon and a line of text side by side, the pair centred on the panel (see IconBesideText).
        private static IconBesideText AddRow(TextMeshProUGUI label, RectTransform icon, float iconSize, float y, float labelHeight, float iconLift)
        {
            var row = label.gameObject.AddComponent<IconBesideText>();
            row.Icon = icon;
            row.Label = label;
            row.IconSize = iconSize;
            row.Gap = 14f;
            row.IconLift = iconLift;
            row.CentreGroup = true;
            row.RowY = y;
            row.LabelHeight = labelHeight;
            return row;
        }

        private void Update()
        {
            if (pulsing && IsOpen)
            {
                var s = 1f + 0.045f * Mathf.Sin(Time.unscaledTime * 4.5f);
                nextButton.Root.localScale = new Vector3(s, s, 1f);
            }
        }
    }

    public sealed class LoseView : OverlayBase
    {
        private TextMeshProUGUI scoreLabel;
        private PressButton retryButton;
        private bool pulsing;

        public event Action RetryClicked;
        public event Action MenuClicked;

        public static LoseView Create(RectTransform parent)
        {
            var view = CreateRoot<LoseView>(parent, "LoseOverlay", new Vector2(800f, 940f), 0.5f);
            var panel = view.Panel;
            UiKit.Ribbon(panel, "Ribbon", new Vector2(700f, 160f), Palette.Red, "Out of Space!", 78f).anchoredPosition = new Vector2(0f, 470f);

            var sub = UiKit.Label(panel, "Sub", "The tray is full", 56f, Palette.Forest, Palette.Forest, 0f, false);
            UiKit.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(700f, 80f), new Vector2(0f, 250f));
            var caption = UiKit.Label(panel, "Caption", "SCORE", 44f, Palette.Forest, Palette.Forest, 0f, false);
            UiKit.Place(caption.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(600f, 60f), new Vector2(0f, 150f));
            view.scoreLabel = UiKit.Label(panel, "Score", "0", 120f, Palette.Orange, Palette.ForestDark, 0.3f);
            UiKit.Place(view.scoreLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(700f, 150f), new Vector2(0f, 50f));

            view.retryButton = UiKit.Button(panel, "Retry", new Vector2(540f, 150f), Palette.MintDark, "Retry", 78f, UiSprites.Retry, centreText: true);
            UiKit.Place(view.retryButton.Root, new Vector2(0.5f, 0.5f), new Vector2(540f, 150f), new Vector2(0f, -140f));
            view.retryButton.Clicked += () => view.RetryClicked?.Invoke();

            var menu = UiKit.Button(panel, "Menu", new Vector2(440f, 120f), Palette.Blue, "Menu", 64f);
            UiKit.Place(menu.Root, new Vector2(0.5f, 0.5f), new Vector2(440f, 120f), new Vector2(0f, -330f));
            menu.Clicked += () => view.MenuClicked?.Invoke();
            return view;
        }

        public void Show(int score)
        {
            scoreLabel.SetText("{0}", score);
            retryButton.Root.localScale = Vector3.one;
            pulsing = true;
            Open();
        }

        private void Update()
        {
            if (pulsing && IsOpen)
            {
                var s = 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 4.5f);
                retryButton.Root.localScale = new Vector3(s, s, 1f);
            }
        }
    }

    public sealed class LevelBanner : MonoBehaviour
    {
        private RectTransform ribbon;
        private RectTransform normalRibbon;
        private RectTransform hardRibbon;
        private TextMeshProUGUI normalLabel;
        private TextMeshProUGUI hardLabel;
        private Coroutine routine;

        public static LevelBanner Create(RectTransform parent)
        {
            var holder = UiKit.Rect("LevelBanner", parent);
            UiKit.Stretch(holder);
            var banner = holder.gameObject.AddComponent<LevelBanner>();

            banner.normalRibbon = UiKit.Ribbon(holder, "Ribbon", new Vector2(620f, 170f), Palette.Blue, "Level 1", 96f);
            banner.normalLabel = banner.normalRibbon.Find("Label").GetComponent<TextMeshProUGUI>();

            banner.hardRibbon = UiKit.Ribbon(holder, "HardRibbon", new Vector2(800f, 290f), Palette.HardRed, string.Empty, 90f);
            // Both lines and the two skulls follow the arch of the red band, like the text on every other ribbon.
            var arch = banner.hardRibbon.GetComponent<RibbonArch>();
            var curvature = arch != null ? arch.Curvature : 0f;
            var hardTitle = UiKit.Label(banner.hardRibbon, "HardTitle", "HARD", 118f, Palette.Yellow, Palette.HardDark, 0.3f, true, true);
            UiKit.Place(hardTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(560f, 130f), new Vector2(0f, 50f));
            hardTitle.gameObject.AddComponent<CurvedText>().Curvature = curvature;
            banner.hardLabel = UiKit.Label(banner.hardRibbon, "HardLevel", "Level 5", 84f, Palette.Bone, Palette.HardDark, 0.24f, true, true);
            UiKit.Place(banner.hardLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(560f, 100f), new Vector2(0f, -58f));
            banner.hardLabel.gameObject.AddComponent<CurvedText>().Curvature = curvature;
            for (var i = 0; i < 2; i++)
            {
                var sign = i == 0 ? -1f : 1f;
                var skull = UiKit.SkullIcon(banner.hardRibbon, "Skull" + i, 140f, Palette.Bone, Palette.HardDark);
                var distance = sign * 320f;
                var drop = arch != null ? arch.DropAt(distance) : 0f;
                UiKit.Place(skull, new Vector2(0.5f, 0.5f), new Vector2(140f, 140f), new Vector2(distance, 6f - drop));
                skull.localRotation = Quaternion.Euler(0f, 0f, arch != null ? arch.AngleAt(distance) : 0f);
            }

            foreach (var r in new[] { banner.normalRibbon, banner.hardRibbon })
            {
                r.anchorMin = new Vector2(0.5f, 0.56f);
                r.anchorMax = new Vector2(0.5f, 0.56f);
                r.anchoredPosition = new Vector2(-1500f, 0f);
            }

            banner.ribbon = banner.normalRibbon;
            return banner;
        }

        public void Show(int level, bool hard = false)
        {
            Show("Level " + level, hard);
        }

        /// <summary>Slides the banner in with any text ("Daily" for the daily level).</summary>
        public void Show(string text, bool hard = false)
        {
            normalRibbon.anchoredPosition = new Vector2(-1500f, 0f);
            hardRibbon.anchoredPosition = new Vector2(-1500f, 0f);
            ribbon = hard ? hardRibbon : normalRibbon;
            if (hard)
            {
                hardLabel.SetText(text);
            }
            else
            {
                normalLabel.SetText(text);
            }

            Tween.Stop(this, ref routine);
            ribbon.anchoredPosition = new Vector2(-1500f, 0f);
            routine = Tween.Run(this, 0.55f, EaseType.OutBack, k =>
            {
                ribbon.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-1500f, 0f, k), 0f);
            }, () =>
            {
                routine = Tween.Run(this, 0.4f, EaseType.InBack, k =>
                {
                    ribbon.anchoredPosition = new Vector2(Mathf.LerpUnclamped(0f, 1500f, k), 0f);
                }, null, true, 0.85f);
            }, true);
        }
    }
}
