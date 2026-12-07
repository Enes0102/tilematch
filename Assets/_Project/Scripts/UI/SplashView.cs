using System;
using System.Collections;
using Game.Fx;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The first thing the player sees: the app icon, the game's name and a quiet "Loading..." line on the menu background, for a
    /// moment before the main menu opens.
    /// </summary>
    public sealed class SplashView : FullScreenView
    {
        private const float Duration = 1.6f;
        private const float FadeOut = 0.3f;
        private const float MenuSettle = 0.3f;

        private RectTransform icon;
        private CanvasGroup fade;

        public static SplashView Create(RectTransform parent)
        {
            var view = CreateRoot<SplashView>(parent, "Splash", "bg_splash");
            var root = (RectTransform)view.transform;
            view.fade = root.GetComponent<CanvasGroup>();

            // With the full-screen scene the game's name is a big logo at the top and a small "Loading..." line sits near the bottom;
            // without it, the old icon and ribbon in the middle are used.
            var scene = UiArt.Get("bg_splash") != null;
            if (scene)
            {
                var titleArt = UiArt.Get("logo_title");
                var logo = UiKit.Rect("Logo", root);
                if (titleArt != null)
                {
                    // The picture of the game's name (letters, leaves and stars in one piece).
                    UiKit.Place(logo, new Vector2(0.5f, 1f), new Vector2(1040f, 1040f), new Vector2(0f, -470f));
                    var picture = UiKit.Img(logo, "Title", titleArt, Color.white, 1f, false);
                    picture.preserveAspect = true;
                    UiKit.Stretch(picture.rectTransform);
                }
                else
                {
                    UiKit.Place(logo, new Vector2(0.5f, 1f), new Vector2(980f, 520f), new Vector2(0f, -400f));

                    // Plain white letters with a gold border and a thin dark edge outside it, no plate behind them.
                    GoldLetters(logo, "Tile", "Tile", 230f, new Vector2(0f, 130f));
                    GoldLetters(logo, "Match", "Match", 230f, new Vector2(0f, -130f));
                }

                view.icon = logo;

                var loading = UiKit.Label(root, "Loading", "Loading...", 46f, new Color(1f, 1f, 1f, 0.92f), new Color(PageKit.Maroon.r, PageKit.Maroon.g, PageKit.Maroon.b, 0.7f), 0.35f, true, true);
                loading.characterSpacing = 6f;
                UiKit.Place(loading.rectTransform, new Vector2(0.5f, 0f), new Vector2(700f, 80f), new Vector2(0f, 200f));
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
            // Fully opaque from the first frame, so nothing of the game shows behind it.
            StopAllCoroutines();
            fade.alpha = 1f;
            StartCoroutine(Run(done));
        }

        private IEnumerator Run(Action done)
        {
            var t = 0f;
            while (t < Duration)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            // The menu opens underneath while the splash is still solid, then the splash fades away over the finished menu.
            done?.Invoke();
            t = 0f;
            while (done != null && t < MenuSettle)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            t = 0f;
            while (t < FadeOut)
            {
                t += Time.unscaledDeltaTime;
                fade.alpha = Mathf.Clamp01(1f - t / FadeOut);
                yield return null;
            }

            CloseImmediate();
            fade.alpha = 1f;
        }
    }
}
