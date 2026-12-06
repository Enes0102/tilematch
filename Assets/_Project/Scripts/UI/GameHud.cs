using System;
using Game.Audio;
using Game.Core;
using Game.Fx;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public enum PowerUpKind
    {
        Undo,
        Shuffle,
        Magic
    }

    public sealed class GameHud : MonoBehaviour
    {
        private const float BarWidth = 680f;
        private const float BarHeight = 44f;
        // The artist's frame: its hole is this share of the picture's height, and the ring around it is this share on every side.
        private const float FrameHoleShare = 0.565f;
        private const float FrameRingShare = 0.217f;
        private static readonly float[] StarThresholds = { 0.4f, 0.7f, 0.95f };

        private readonly Image[] starFills = new Image[3];
        private readonly RectTransform[] starRects = new RectTransform[3];
        private readonly bool[] starEarned = new bool[3];
        private readonly PressButton[] powerButtons = new PressButton[3];
        private readonly TextMeshProUGUI[] powerCounts = new TextMeshProUGUI[3];

        private TextMeshProUGUI levelLabel;
        private PressButton levelPill;
        private readonly Image[] starShines = new Image[3];
        private RectTransform hardSkull;
        private TextMeshProUGUI scoreLabel;
        private RectTransform scoreRect;
        private RectTransform fillMask;
        private RectTransform comboRoot;
        private CanvasGroup comboGroup;
        private TextMeshProUGUI comboLabel;
        private Image comboBody;
        private Image comboEdge;
        private RectTransform comboTimerFill;
        private PressButton soundButton;
        private Coroutine scorePunch;
        private Coroutine comboPunch;
        private Coroutine comboFade;

        private float scoreShown;
        private int scoreTarget;
        private float scoreSpeed;
        private float maxScore = 1f;
        private float progressShown;
        private int shownInt = -1;
        private int comboValue;

        public event Action PauseClicked;
        public event Action<PowerUpKind> PowerUpClicked;

        public int StarsEarned
        {
            get
            {
                var count = 0;
                for (var i = 0; i < starEarned.Length; i++)
                {
                    if (starEarned[i])
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public static float StarThreshold(int index)
        {
            return StarThresholds[index];
        }

        public static GameHud Create(RectTransform safeRoot, float hudRatio, float buttonsBottom, float buttonsTop)
        {
            var hudRect = UiKit.Rect("Hud", safeRoot);
            hudRect.anchorMin = new Vector2(0f, 1f - hudRatio);
            hudRect.anchorMax = Vector2.one;
            hudRect.offsetMin = Vector2.zero;
            hudRect.offsetMax = Vector2.zero;
            var hud = hudRect.gameObject.AddComponent<GameHud>();
            IsolateCanvas(hudRect);
            hud.BuildTop(hudRect);

            var buttonsRect = UiKit.Rect("PowerUps", safeRoot);
            buttonsRect.anchorMin = new Vector2(0f, buttonsBottom);
            buttonsRect.anchorMax = new Vector2(1f, buttonsTop);
            buttonsRect.offsetMin = Vector2.zero;
            buttonsRect.offsetMax = Vector2.zero;
            IsolateCanvas(buttonsRect);
            hud.BuildPowerUps(buttonsRect);
            return hud;
        }

        // Its own canvas: when the score bar or a button changes, only this part is rebuilt, not the whole screen.
        private static void IsolateCanvas(RectTransform rect)
        {
            rect.gameObject.AddComponent<Canvas>();
            rect.gameObject.AddComponent<GraphicRaycaster>();
        }

        private const float ComboRestScale = 0.8f;
        private const float TimerHeight = 20f;

        private void BuildTop(RectTransform hud)
        {
            var top = new Vector2(0.5f, 1f);

            var pause = UiKit.Button(hud, "Pause", new Vector2(124f, 124f), Palette.Orange, null, 0f, UiSprites.Pause, true);
            UiKit.Place(pause.Root, new Vector2(0f, 1f), new Vector2(124f, 124f), new Vector2(92f, -88f));
            pause.Clicked += () => PauseClicked?.Invoke();

            soundButton = UiKit.Button(hud, "Sound", new Vector2(124f, 124f), Palette.Blue, null, 0f, AudioManager.Muted ? UiSprites.SoundOff : UiSprites.SoundOn, true);
            UiKit.Place(soundButton.Root, new Vector2(1f, 1f), new Vector2(124f, 124f), new Vector2(-92f, -88f));
            soundButton.Clicked += () => AudioManager.SetMuted(!AudioManager.Muted);
            AudioManager.MuteChanged += OnMuteChanged;

            levelPill = UiKit.Button(hud, "LevelPill", new Vector2(450f, 108f), Palette.Deep, null, 0f, null, false);
            levelPill.PlaySound = false;
            levelPill.Root.GetComponent<Image>().raycastTarget = false;
            UiKit.Place(levelPill.Root, top, new Vector2(450f, 108f), new Vector2(0f, -84f));
            var pill = levelPill.Root;
            levelLabel = UiKit.Label(pill, "LevelLabel", "Level 1", 64f, Palette.Cream, Palette.ForestDark, 0.18f, false);
            UiKit.Stretch(levelLabel.rectTransform);
            levelLabel.rectTransform.anchoredPosition = new Vector2(0f, 3f);
            hardSkull = UiKit.SkullIcon(pill, "HardSkull", 84f, Palette.Bone, Palette.HardDark);
            UiKit.Place(hardSkull, new Vector2(0.5f, 0.5f), new Vector2(84f, 84f), new Vector2(-170f, 3f));
            hardSkull.gameObject.SetActive(false);

            scoreLabel = UiKit.Label(hud, "Score", "0", 100f, Palette.Cream, Palette.ForestDark, 0.24f);
            scoreRect = scoreLabel.rectTransform;
            UiKit.Place(scoreRect, top, new Vector2(700f, 130f), new Vector2(0f, -218f));

            var bar = UiKit.Rect("ProgressBar", hud);
            UiKit.Place(bar, top, new Vector2(BarWidth, BarHeight), new Vector2(0f, -318f));
            var barShadow = UiKit.Img(bar, "Shadow", UiSprites.SoftShadow, new Color(0.02f, 0.14f, 0.2f, 0.35f));
            UiKit.Stretch(barShadow.rectTransform, -16, -26, -16, -2);
            // The artist's bar pictures, when they are there: a frame drawn over the top, a gold pill as the fill.
            var progressTrackArt = UiArt.Get("progress_track");
            var progressFillArt = UiArt.Get("progress_fill");
            var progressArt = progressTrackArt != null && progressFillArt != null;
            if (!progressArt)
            {
                var barFrame = UiKit.Img(bar, "Frame", UiSprites.Round, new Color(0.85f, 1f, 1f, 0.95f), 0.5f);
                UiKit.Stretch(barFrame.rectTransform, -11, -11, -11, -11);
                var barOutline = UiKit.Img(bar, "Outline", UiSprites.Round, Palette.Darken(Palette.Deep, 0.7f), 0.5f);
                UiKit.Stretch(barOutline.rectTransform, -7, -7, -7, -7);
            }

            // A dark teal back in a true capsule shape, exactly the shape of the frame's hole (a sliced round rectangle this
            // small bends into a lens and leaves the corners empty).
            var backColour = new Color(0.04f, 0.26f, 0.32f, 1f);
            var barBack = progressArt
                ? UiKit.SlicedArt(bar, "Back", UiSprites.Capsule, BarHeight, backColour)
                : UiKit.Img(bar, "Back", UiSprites.Round, backColour, 0.5f);
            UiKit.Stretch(barBack.rectTransform);

            fillMask = UiKit.Rect("FillMask", bar);
            fillMask.anchorMin = Vector2.zero;
            fillMask.anchorMax = new Vector2(0f, 1f);
            fillMask.pivot = new Vector2(0f, 0.5f);
            fillMask.offsetMin = Vector2.zero;
            fillMask.offsetMax = Vector2.zero;
            fillMask.gameObject.AddComponent<RectMask2D>();
            var fill = progressArt
                ? UiKit.SlicedArt(fillMask, "Fill", progressFillArt, BarHeight, Color.white)
                : UiKit.Img(fillMask, "Fill", UiSprites.RoundGradient, Palette.Yellow, 0.5f);
            fill.rectTransform.anchorMin = new Vector2(0f, 0f);
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.sizeDelta = new Vector2(BarWidth, 0f);
            fill.rectTransform.anchoredPosition = Vector2.zero;
            if (!progressArt)
            {
                var fillGloss = UiKit.Img(fill.rectTransform, "Gloss", UiSprites.Gloss, Color.white, 0.5f);
                UiKit.Stretch(fillGloss.rectTransform, 2, 2, 2, 2);
            }
            else
            {
                // The frame's hole is the bar itself; the ring reaches beyond it by the same amount on every side.
                var frameHeight = BarHeight / FrameHoleShare;
                var ring = frameHeight * FrameRingShare;
                var frame = UiKit.SlicedArt(bar, "FrameArt", progressTrackArt, frameHeight, Color.white);
                UiKit.Stretch(frame.rectTransform, -ring, -ring, -ring, -ring);
            }

            for (var i = 0; i < 3; i++)
            {
                var star = UiKit.Rect("Star" + i, bar);
                var x = StarThresholds[i] * BarWidth - BarWidth * 0.5f;
                UiKit.Place(star, new Vector2(0.5f, 0.5f), new Vector2(104f, 104f), new Vector2(x, 2f));
                UiKit.BuildStar(star, 104f, out _, out var gold);
                gold.enabled = false;
                var shine = UiKit.Img(star, "Shine", UiSprites.Sparkle4, new Color(1f, 1f, 1f, 0.95f), 1f, false);
                UiKit.Place(shine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(44f, 44f), new Vector2(-16f, 22f));
                shine.gameObject.AddComponent<Twinkle>().Phase = i * 1.3f;
                shine.enabled = false;
                starShines[i] = shine;
                starFills[i] = gold;
                starRects[i] = star;
            }

            comboRoot = UiKit.Rect("Combo", hud);
            UiKit.Place(comboRoot, top, new Vector2(340f, 74f), new Vector2(0f, -414f));
            comboGroup = comboRoot.gameObject.AddComponent<CanvasGroup>();
            comboGroup.alpha = 0f;
            // The pill and its timer sit in a box a little smaller than their full size, so they cover less of the board.
            // (The pop animation scales comboRoot itself, this box only sets the resting size.)
            var comboBox = UiKit.Rect("Box", comboRoot);
            UiKit.Stretch(comboBox);
            comboBox.localScale = new Vector3(ComboRestScale, ComboRestScale, 1f);
            var badgeArt = UiArt.Get("combo_badge");
            if (badgeArt != null)
            {
                var badge = UiKit.SlicedArt(comboBox, "BadgeArt", badgeArt, 94f, Color.white);
                UiKit.Stretch(badge.rectTransform, -8, -10, -8, -4);
            }
            else
            {
                var comboOutline = UiKit.Img(comboBox, "Outline", UiSprites.Round, Palette.ForestDark, 0.4f);
                UiKit.Stretch(comboOutline.rectTransform, -7, -7, -7, -7);
                comboEdge = UiKit.Img(comboBox, "Edge", UiSprites.Round, Palette.Darken(Palette.Orange, 0.3f), 0.4f);
                UiKit.Stretch(comboEdge.rectTransform, 0, -6, 0, 6);
                comboBody = UiKit.Img(comboBox, "Body", UiSprites.RoundGradient, Palette.Orange, 0.4f);
                UiKit.Stretch(comboBody.rectTransform);
                var comboGloss = UiKit.Img(comboBox, "Gloss", UiSprites.Gloss, Color.white, 0.4f);
                UiKit.Stretch(comboGloss.rectTransform, 3, 3, 3, 3);
            }

            comboLabel = UiKit.Label(comboBox, "Label", "Combo x2", 54f, Palette.Cream, Palette.ForestDark, 0.3f, true, true);
            UiKit.Stretch(comboLabel.rectTransform);
            comboLabel.rectTransform.anchoredPosition = new Vector2(0f, 3f);
            if (badgeArt != null)
            {
                // Same area as the badge picture, and centred on the letters themselves.
                UiKit.Stretch(comboLabel.rectTransform, -8, -10, -8, -4);
                comboLabel.gameObject.AddComponent<CurvedText>();
            }

            var timer = UiKit.Rect("Timer", comboBox);
            UiKit.Place(timer, new Vector2(0.5f, 0f), new Vector2(250f, TimerHeight), new Vector2(0f, -30f));
            // The track is drawn in code (a clean dark rim): the artist's track picture has a soft glowing edge that looks
            // blurry at this small size. The fill uses the artist's picture.
            var timerFillArt = UiArt.Get("combo_timer_fill");
            var timerArt = timerFillArt != null;
            // The rail is a clean capsule (the badge picture, tinted dark): a sliced round sprite this small bends into a lens.
            var capsule = UiArt.Get("combo_badge");
            var timerOutline = capsule != null
                ? UiKit.SlicedArt(timer, "Outline", capsule, TimerHeight + 10f, Palette.ForestDark)
                : UiKit.Img(timer, "Outline", UiSprites.Round, Palette.ForestDark, 0.25f);
            UiKit.Stretch(timerOutline.rectTransform, -5, -5, -5, -5);
            var timerBack = capsule != null
                ? UiKit.SlicedArt(timer, "Back", capsule, TimerHeight, new Color(0.1f, 0.25f, 0.08f, 1f))
                : UiKit.Img(timer, "Back", UiSprites.Round, new Color(0.1f, 0.25f, 0.08f, 1f), 0.25f);
            UiKit.Stretch(timerBack.rectTransform);
            var maskRect = UiKit.Rect("Mask", timer);
            maskRect.anchorMin = Vector2.zero;
            maskRect.anchorMax = Vector2.one;
            maskRect.offsetMin = Vector2.zero;
            maskRect.offsetMax = Vector2.zero;
            maskRect.gameObject.AddComponent<RectMask2D>();
            var timerFill = timerArt
                ? UiKit.SlicedArt(maskRect, "Fill", timerFillArt, TimerHeight, Color.white)
                : UiKit.Img(maskRect, "Fill", UiSprites.Round, Palette.Yellow, 0.25f);
            timerFill.rectTransform.anchorMin = Vector2.zero;
            timerFill.rectTransform.anchorMax = Vector2.one;
            timerFill.rectTransform.offsetMin = Vector2.zero;
            timerFill.rectTransform.offsetMax = Vector2.zero;
            comboTimerFill = maskRect;

            comboRoot.gameObject.SetActive(false);
        }

        private void BuildPowerUps(RectTransform zone)
        {
            // A soft dock behind the three buttons ties them together like the tray above.
            var dockShadow = UiKit.Img(zone, "DockShadow", UiSprites.SoftShadow, new Color(0.02f, 0.2f, 0.16f, 0.30f));
            UiKit.Place(dockShadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(880f, 230f), new Vector2(0f, -14f));
            var dockArt = UiArt.Get("dock");
            if (dockArt != null)
            {
                var dockImage = UiKit.Img(zone, "Dock", dockArt, Color.white, 1f, true);
                UiKit.Place(dockImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(870f, 230f), new Vector2(0f, 2f));
                dockImage.pixelsPerUnitMultiplier = Mathf.Max(0.3f, dockArt.border.x / 70f);
            }
            else
            {
                var dockOutline = UiKit.Img(zone, "DockOutline", UiSprites.Round, new Color(0.42f, 0.2f, 0.06f, 1f), 0.5f);
                UiKit.Place(dockOutline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(858f, 224f), new Vector2(0f, -2f));
                var dock = UiKit.Img(zone, "Dock", UiSprites.RoundGradient, new Color(0.95f, 0.58f, 0.2f, 1f), 0.5f);
                UiKit.Place(dock.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(840f, 206f), new Vector2(0f, 4f));
                var dockInset = UiKit.Img(zone, "DockInset", UiSprites.Round, new Color(0.5f, 0.24f, 0.07f, 1f), 0.5f);
                UiKit.Place(dockInset.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(790f, 160f), new Vector2(0f, 0f));
                var dockGloss = UiKit.Img(zone, "DockGloss", UiSprites.Gloss, Color.white, 0.5f);
                UiKit.Place(dockGloss.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(828f, 194f), new Vector2(0f, 4f));
            }

            var kinds = new[] { PowerUpKind.Undo, PowerUpKind.Shuffle, PowerUpKind.Magic };
            var colors = new[] { Palette.Blue, Palette.Orange, Palette.Purple };
            var icons = new[] { UiSprites.Undo, UiSprites.Shuffle, UiSprites.Wand };
            for (var i = 0; i < 3; i++)
            {
                var kind = kinds[i];
                var button = UiKit.Button(zone, kind.ToString(), new Vector2(176f, 176f), colors[i], null, 0f, icons[i], true);
                UiKit.Place(button.Root, new Vector2(0.5f, 0.5f), new Vector2(176f, 176f), new Vector2((i - 1) * 270f, 4f));
                button.Interactable = false;
                button.PlaySound = false;
                button.Clicked += () => PowerUpClicked?.Invoke(kind);
                powerButtons[i] = button;

                var badge = UiKit.Rect("Badge", button.Root);
                UiKit.Place(badge, new Vector2(1f, 1f), new Vector2(66f, 66f), new Vector2(-6f, -6f));
                var badgeArt = UiArt.Get("badge_red");
                if (badgeArt != null)
                {
                    var badgeImage = UiKit.Img(badge, "Body", badgeArt, Color.white, 1f, false);
                    UiKit.Stretch(badgeImage.rectTransform, -10, -10, -10, -10);
                }
                else
                {
                    var badgeOutline = UiKit.Img(badge, "Outline", UiSprites.Circle, Color.white, 1f, false);
                    UiKit.Stretch(badgeOutline.rectTransform, -6, -6, -6, -6);
                    var badgeBody = UiKit.Img(badge, "Body", UiSprites.Circle, Palette.Red, 1f, false);
                    UiKit.Stretch(badgeBody.rectTransform);
                }

                var count = UiKit.Label(badge, "Count", "0", 40f, Palette.Cream, Palette.ForestDark, 0.18f, false);
                UiKit.Stretch(count.rectTransform);
                count.rectTransform.anchoredPosition = new Vector2(0f, 2f);
                powerCounts[i] = count;
            }
        }

        /// <summary>Hard levels get a red level pill with a skull.</summary>
        public void SetHard(bool hard)
        {
            UiKit.Recolor(levelPill, hard ? Palette.HardRed : Palette.Deep);
            hardSkull.gameObject.SetActive(hard);
            levelLabel.rectTransform.anchoredPosition = new Vector2(hard ? 36f : 0f, 3f);
        }

        public void SetPowerUp(PowerUpKind kind, int count, bool usable)
        {
            var i = (int)kind;
            powerCounts[i].SetText("{0}", count);
            powerButtons[i].Interactable = usable && count > 0;
        }

        private void OnMuteChanged(bool muted)
        {
            if (soundButton != null && soundButton.Icon != null)
            {
                soundButton.Icon.sprite = muted ? UiSprites.SoundOff : UiSprites.SoundOn;
            }
        }

        private void OnDestroy()
        {
            AudioManager.MuteChanged -= OnMuteChanged;
        }

        public void ResetForLevel(int levelNumber, float maxPossibleScore)
        {
            levelLabel.SetText("Level {0}", levelNumber);
            ResetCommon(maxPossibleScore);
        }

        /// <summary>For levels that are not numbered (the daily level): the title is shown as it is.</summary>
        public void ResetForLevel(string title, float maxPossibleScore)
        {
            levelLabel.SetText(title);
            ResetCommon(maxPossibleScore);
        }

        private void ResetCommon(float maxPossibleScore)
        {
            maxScore = Mathf.Max(1f, maxPossibleScore);
            scoreShown = 0f;
            scoreTarget = 0;
            shownInt = -1;
            progressShown = 0f;
            ApplyScoreText();
            ApplyProgress();
            for (var i = 0; i < 3; i++)
            {
                starEarned[i] = false;
                starFills[i].enabled = false;
                starShines[i].enabled = false;
                starRects[i].localScale = Vector3.one;
            }

            SetCombo(0, false);
            soundButton.Icon.sprite = AudioManager.Muted ? UiSprites.SoundOff : UiSprites.SoundOn;
        }

        public void SetScore(int total, bool punch)
        {
            if (total < scoreTarget)
            {
                scoreShown = total;
            }

            scoreTarget = total;
            scoreSpeed = Mathf.Max(80f, (scoreTarget - scoreShown) / 0.55f);
            if (punch)
            {
                Tween.Stop(this, ref scorePunch);
                scorePunch = Tween.Run(this, 0.4f, EaseType.Linear, k =>
                {
                    var s = 1f + 0.22f * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.4f);
                    scoreRect.localScale = new Vector3(s, s, 1f);
                }, () => scoreRect.localScale = Vector3.one, true);
            }
        }

        public void SetCombo(int combo, bool animate = true)
        {
            var previous = comboValue;
            comboValue = combo;
            Tween.Stop(this, ref comboFade);
            if (combo <= 0)
            {
                if (!comboRoot.gameObject.activeSelf)
                {
                    return;
                }

                if (!animate)
                {
                    comboGroup.alpha = 0f;
                    comboRoot.gameObject.SetActive(false);
                    return;
                }

                var startAlpha = comboGroup.alpha;
                var startScale = comboRoot.localScale.x;
                comboFade = Tween.Run(this, 0.45f, EaseType.InQuad, k =>
                {
                    comboGroup.alpha = startAlpha * (1f - k);
                    var s = Mathf.Lerp(startScale, 0.8f, k);
                    comboRoot.localScale = new Vector3(s, s, 1f);
                }, () => comboRoot.gameObject.SetActive(false), true);
                return;
            }

            comboRoot.gameObject.SetActive(true);
            comboGroup.alpha = 1f;
            comboLabel.SetText("Combo x{0}", combo);
            var heat = Mathf.Clamp01((combo - 2) / 8f);
            var color = Color.Lerp(Palette.Orange, Palette.Red, heat);
            if (comboBody != null)
            {
                comboBody.color = color;
                comboEdge.color = Palette.Darken(color, 0.3f);
            }
            Tween.Stop(this, ref comboPunch);
            var from = previous <= 0 ? 0.3f : 1.0f;
            var peak = Mathf.Min(1.5f, 1.22f + combo * 0.02f);
            comboPunch = Tween.Run(this, previous <= 0 ? 0.42f : 0.34f, EaseType.OutBack, k =>
            {
                var s = Mathf.LerpUnclamped(from, 1f, k);
                if (previous > 0)
                {
                    s = Mathf.LerpUnclamped(peak, 1f, k);
                }

                comboRoot.localScale = new Vector3(s, s, 1f);
            }, null, true);
        }

        public void SetComboTimer(float normalized)
        {
            if (comboRoot == null || !comboRoot.gameObject.activeSelf || comboValue <= 0)
            {
                return;
            }

            comboTimerFill.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
        }

        private void ApplyScoreText()
        {
            var value = Mathf.RoundToInt(scoreShown);
            if (value == shownInt)
            {
                return;
            }

            shownInt = value;
            scoreLabel.SetText("{0}", value);
        }

        private void ApplyProgress()
        {
            fillMask.anchorMax = new Vector2(Mathf.Clamp01(progressShown), 1f);
            var v = Mathf.Clamp01(progressShown);
            for (var i = 0; i < 3; i++)
            {
                if (!starEarned[i] && v >= StarThresholds[i] - 0.001f && progressShown > 0f)
                {
                    EarnStar(i);
                }
            }
        }

        private void EarnStar(int index)
        {
            starEarned[index] = true;
            starFills[index].enabled = true;
            starShines[index].enabled = true;
            AudioManager.Play(SoundId.Star, 0.9f, 1f + index * 0.12f, false);
            var rect = starRects[index];
            Tween.Run(this, 0.55f, EaseType.OutElastic, k =>
            {
                var s = Mathf.LerpUnclamped(1.9f, 1f, k);
                rect.localScale = new Vector3(s, s, 1f);
            }, null, true);
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            if (scoreShown < scoreTarget)
            {
                scoreShown = Mathf.MoveTowards(scoreShown, scoreTarget, scoreSpeed * dt);
            }
            else if (scoreShown > scoreTarget)
            {
                scoreShown = scoreTarget;
            }

            ApplyScoreText();

            var target = Mathf.Clamp01(scoreTarget / maxScore);
            var next = Mathf.Lerp(progressShown, target, 1f - Mathf.Exp(-9f * dt));
            if (Mathf.Abs(target - next) < 0.002f)
            {
                next = target;
            }

            if (Mathf.Abs(next - progressShown) > 0.00005f)
            {
                progressShown = next;
                ApplyProgress();
            }
        }
    }
}
