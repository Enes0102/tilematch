using System;
using System.Collections;
using Game.Fx;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The first thing the player sees: the app icon, the game's name and a loading bar on the menu background, for a
    /// moment before the main menu opens.
    /// </summary>
    public sealed class SplashView : FullScreenView
    {
        private const float Duration = 1.6f;
        private const float FadeOut = 0.3f;

        private RectTransform icon;
        private RectTransform barFill;
        private CanvasGroup fade;

        public static SplashView Create(RectTransform parent)
        {
            var view = CreateRoot<SplashView>(parent, "Splash", "bg_splash");
            var root = (RectTransform)view.transform;
            view.fade = root.GetComponent<CanvasGroup>();

            // With the full-screen scene the game's name is a big logo at the top and the bar sits on the floor at the bottom;
            // without it, the old icon and ribbon in the middle are used.
            var scene = UiArt.Get("bg_splash") != null;
            var barAnchor = scene ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
            var barPosition = scene ? new Vector2(0f, 170f) : new Vector2(0f, -420f);
            if (scene)
            {
                var logo = UiKit.Rect("Logo", root);
                UiKit.Place(logo, new Vector2(0.5f, 1f), new Vector2(980f, 520f), new Vector2(0f, -400f));
                view.icon = logo;

                // Plain white letters with a gold border and a thin dark edge outside it, no plate behind them.
                GoldLetters(logo, "Tile", "Tile", 230f, new Vector2(0f, 130f));
                GoldLetters(logo, "Match", "Match", 230f, new Vector2(0f, -130f));

                var loading = UiKit.Label(root, "Loading", "Loading...", 70f, Color.white, PageKit.Maroon, 0.5f, true, true);
                UiKit.Place(loading.rectTransform, new Vector2(0.5f, 0f), new Vector2(700f, 100f), new Vector2(0f, 260f));
            }
            else
            {
                var iconArt = UiArt.Get("app_icon");
                var picture = UiKit.Img(root, "Icon", iconArt != null ? iconArt : UiSprites.Round, Color.white, 1f, false);
                picture.preserveAspect = true;
                view.icon = picture.rectTransform;
                UiKit.Place(view.icon, new Vector2(0.5f, 0.5f), new Vector2(460f, 460f), new Vector2(0f, 250f));

                UiKit.Place(UiKit.Ribbon(root, "Title", new Vector2(860f, 230f), Palette.Orange, "Tile Match", 128f), new Vector2(0.5f, 0.5f), new Vector2(860f, 230f), new Vector2(0f, -120f));
            }

            var track = UiKit.Img(root, "BarTrack", UiSprites.Round, new Color(0.05f, 0.27f, 0.22f, 0.9f), 0.5f);
            UiKit.Place(track.rectTransform, barAnchor, new Vector2(scene ? 700f : 560f, 44f), barPosition);
            var fill = UiKit.Img(track.rectTransform, "BarFill", UiSprites.Round, Palette.Orange, 0.5f);
            view.barFill = fill.rectTransform;
            view.barFill.anchorMin = Vector2.zero;
            view.barFill.anchorMax = new Vector2(0f, 1f);
            view.barFill.offsetMin = new Vector2(6f, 6f);
            view.barFill.offsetMax = new Vector2(-6f, -6f);
            return view;
        }

        // The letters are drawn several times around their place (a ring of copies in the border colour), then once in white
        // on top: the built-in text outline is too thin for a border this size.
        private static void GoldLetters(RectTransform parent, string name, string text, float size, Vector2 position)
        {
            var middle = new Vector2(0.5f, 0.5f);
            var box = new Vector2(980f, 270f);
            var rings = new[] { (PageKit.Maroon, 21f), (PageKit.Gold, 13f) };
            foreach (var ring in rings)
            {
                for (var i = 0; i < 16; i++)
                {
                    var angle = i * Mathf.PI * 2f / 16f;
                    var copy = UiKit.Label(parent, name + "Border", text, size, ring.Item1, ring.Item1, 0f, false, true);
                    UiKit.Place(copy.rectTransform, middle, box, position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ring.Item2);
                }
            }

            var letters = UiKit.Label(parent, name, text, size, Color.white, Color.white, 0f, false, true);
            UiKit.Place(letters.rectTransform, middle, box, position);
        }

        public void Play(Action done)
        {
            Open();
            StartCoroutine(Run(done));
        }

        private IEnumerator Run(Action done)
        {
            var t = 0f;
            while (t < Duration)
            {
                t += Time.unscaledDeltaTime;
                var k = Mathf.Clamp01(t / Duration);
                var pop = k < 0.3f ? Ease.OutBack(k / 0.3f) : 1f + 0.025f * Mathf.Sin((t - 0.3f * Duration) * 5f);
                icon.localScale = new Vector3(pop, pop, 1f);
                barFill.anchorMax = new Vector2(Mathf.Max(0.02f, k), 1f);
                if (t > Duration - FadeOut)
                {
                    fade.alpha = Mathf.Clamp01((Duration - t) / FadeOut);
                }

                yield return null;
            }

            CloseImmediate();
            fade.alpha = 1f;
            done?.Invoke();
        }
    }
}
