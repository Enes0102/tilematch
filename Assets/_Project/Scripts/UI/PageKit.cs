using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The look of the full-screen pages (profile, settings): a crimson page, a header with a gold line and a round close
    /// button, gold-framed cream cards, a pink plate and round gold-ringed buttons. Everything is drawn in code; the icons
    /// use the artist's picture when one with the same name is in Resources/UiArt.
    /// </summary>
    public static class PageKit
    {
        public static readonly Color Gold = Palette.Hex("FFB92E");
        public static readonly Color GoldDark = Palette.Hex("C96B0B");
        public static readonly Color CardCream = Palette.Hex("FFF2D8");
        public static readonly Color Brown = Palette.Hex("7B3A12");
        public static readonly Color Pink = Palette.Hex("F2185F");
        public static readonly Color PinkDark = Palette.Hex("A80A3D");
        public static readonly Color Maroon = Palette.Hex("5E0720");

        private static Sprite background;
        private static Sprite closeIcon;
        private static Sprite gearIcon;
        private static Sprite penIcon;
        private static Sprite musicOn;
        private static Sprite musicOff;
        private static Sprite shield;
        private static Sprite slashOutline;
        private static Sprite slashBar;

        public static Sprite Background => background != null ? background : background = BuildBackground();

        public static Sprite CloseIcon => closeIcon != null ? closeIcon : closeIcon = UiArt.Get("icon_close") ?? BuildClose();

        public static Sprite GearIcon => gearIcon != null ? gearIcon : gearIcon = UiArt.Get("icon_settings") ?? BuildGear();

        public static Sprite PenIcon => penIcon != null ? penIcon : penIcon = UiArt.Get("icon_pen") ?? BuildPen();

        public static Sprite MusicOn => musicOn != null ? musicOn : musicOn = UiArt.Get("icon_music_on") ?? BuildMusic(false);

        public static Sprite MusicOff => musicOff != null ? musicOff : musicOff = UiArt.Get("icon_music_off") ?? BuildMusic(true);

        public static Sprite Shield => shield != null ? shield : shield = BuildShield();

        /// <summary>A diagonal bar (top-left to bottom-right) drawn over an icon to say "off": a dark outline and a cream bar, both white shapes to tint.</summary>
        public static Sprite SlashOutline => slashOutline != null ? slashOutline : slashOutline = BuildSlash(0.17f);

        public static Sprite SlashBar => slashBar != null ? slashBar : slashBar = BuildSlash(0.1f);

        /// <summary>Lays the "off" bar (dark outline, cream bar) over an icon. Returns the holder, to switch on and off.</summary>
        public static GameObject AddOffMark(Image icon)
        {
            var holder = UiKit.Rect("OffMark", icon.rectTransform);
            UiKit.Stretch(holder);
            var outline = UiKit.Img(holder, "Outline", SlashOutline, new Color(0.25f, 0.08f, 0.1f, 1f), 1f, false);
            UiKit.Stretch(outline.rectTransform);
            var bar = UiKit.Img(holder, "Bar", SlashBar, Palette.Cream, 1f, false);
            UiKit.Stretch(bar.rectTransform);
            return holder.gameObject;
        }

        // ---- Building blocks ----

        /// <summary>The page's title with a gold line under it and a round close button in the corner. Returns the close button.</summary>
        public static PressButton Header(RectTransform page, string title)
        {
            var text = UiKit.Label(page, "Title", title, 124f, Color.white, Maroon, 0.3f, true, true);
            UiKit.Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(860f, 170f), new Vector2(0f, -168f));

            var line = UiKit.Img(page, "GoldLine", UiSprites.Round, Gold, 4f);
            UiKit.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(1400f, 12f), new Vector2(0f, -268f));
            var shade = UiKit.Img(page, "GoldLineShade", UiSprites.Round, GoldDark, 4f);
            UiKit.Place(shade.rectTransform, new Vector2(0.5f, 1f), new Vector2(1400f, 8f), new Vector2(0f, -282f));

            return RoundIconButton(page, "Close", new Vector2(1f, 1f), new Vector2(-92f, -150f), 118f, CloseIcon);
        }

        /// <summary>A round red button with a gold ring and a white icon (close, settings).</summary>
        public static PressButton RoundIconButton(Transform parent, string name, Vector2 anchor, Vector2 position, float size, Sprite icon)
        {
            var holder = UiKit.Rect(name + "Holder", parent);
            UiKit.Place(holder, anchor, new Vector2(size * 1.22f, size * 1.22f), position);
            var shadow = UiKit.Img(holder, "Shadow", UiSprites.SoftCircle, new Color(0.1f, 0f, 0.04f, 0.45f), 1f, false);
            UiKit.Stretch(shadow.rectTransform, -10, -22, -10, 2);
            var dark = UiKit.Img(holder, "RingDark", UiSprites.Circle, GoldDark, 1f, false);
            UiKit.Stretch(dark.rectTransform);
            var ring = UiKit.Img(holder, "Ring", UiSprites.Circle, Gold, 1f, false);
            UiKit.Stretch(ring.rectTransform, 4, 4, 4, 6);

            var button = UiKit.Button(holder, name, new Vector2(size, size), Palette.Red, null, 0f, icon, true);
            UiKit.Place(button.Root, new Vector2(0.5f, 0.5f), new Vector2(size, size), Vector2.zero);
            return button;
        }

        /// <summary>A cream card with a gold frame.</summary>
        public static RectTransform Card(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 position)
        {
            var root = UiKit.Rect(name, parent);
            UiKit.Place(root, anchor, size, position);
            var shadow = UiKit.Img(root, "Shadow", UiSprites.SoftShadow, new Color(0.15f, 0f, 0.05f, 0.42f));
            UiKit.Stretch(shadow.rectTransform, -18, -40, -18, 6);
            var rim = UiKit.Img(root, "Rim", UiSprites.Round, GoldDark, 0.45f);
            UiKit.Stretch(rim.rectTransform);
            var gold = UiKit.Img(root, "Gold", UiSprites.RoundGradient, Gold, 0.45f);
            UiKit.Stretch(gold.rectTransform, 4, 4, 4, 6);
            var line = UiKit.Img(root, "Line", UiSprites.Round, GoldDark, 0.5f);
            UiKit.Stretch(line.rectTransform, 15, 15, 15, 15);
            var face = UiKit.Img(root, "Face", UiSprites.RoundGradient, CardCream, 0.5f);
            UiKit.Stretch(face.rectTransform, 18, 18, 18, 18);
            return root;
        }

        /// <summary>A dark crimson frame with a violet edge (holds the switches of the settings page).</summary>
        public static RectTransform DarkFrame(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 position)
        {
            var root = UiKit.Rect(name, parent);
            UiKit.Place(root, anchor, size, position);
            var shadow = UiKit.Img(root, "Shadow", UiSprites.SoftShadow, new Color(0.1f, 0f, 0.04f, 0.45f));
            UiKit.Stretch(shadow.rectTransform, -16, -36, -16, 6);
            var rim = UiKit.Img(root, "Rim", UiSprites.Round, Palette.Hex("5B3FB8"), 0.45f);
            UiKit.Stretch(rim.rectTransform);
            var edge = UiKit.Img(root, "Edge", UiSprites.Round, Palette.Hex("A99BFF"), 0.45f);
            UiKit.Stretch(edge.rectTransform, 5, 5, 5, 7);
            var face = UiKit.Img(root, "Face", UiSprites.RoundGradient, Palette.Hex("A00C3F"), 0.5f);
            UiKit.Stretch(face.rectTransform, 12, 12, 12, 12);
            return root;
        }

        /// <summary>A pink plate with a gold edge and a white title (the "General Stats" heading).</summary>
        public static RectTransform PinkPlate(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 position, string text, float fontSize)
        {
            var root = UiKit.Rect(name, parent);
            UiKit.Place(root, anchor, size, position);
            var shadow = UiKit.Img(root, "Shadow", UiSprites.SoftShadow, new Color(0.2f, 0f, 0.06f, 0.4f));
            UiKit.Stretch(shadow.rectTransform, -10, -26, -10, 4);
            var rim = UiKit.Img(root, "Rim", UiSprites.Round, Gold, 0.5f);
            UiKit.Stretch(rim.rectTransform);
            var outline = UiKit.Img(root, "Outline", UiSprites.Round, PinkDark, 0.5f);
            UiKit.Stretch(outline.rectTransform, 6, 6, 6, 8);
            var face = UiKit.Img(root, "Face", UiSprites.RoundGradient, Pink, 0.5f);
            UiKit.Stretch(face.rectTransform, 11, 11, 11, 11);
            var label = UiKit.Label(root, "Text", text, fontSize, Color.white, PinkDark, 0.22f, true);
            UiKit.Stretch(label.rectTransform);
            return root;
        }

        /// <summary>A small sunken capsule that holds a number.</summary>
        public static RectTransform ValuePill(Transform parent, string name, Vector2 size, Vector2 position, out TMPro.TextMeshProUGUI value)
        {
            var root = UiKit.Rect(name, parent);
            UiKit.Place(root, new Vector2(0.5f, 0.5f), size, position);
            var rim = UiKit.SlicedArt(root, "Rim", UiSprites.Capsule, size.y, Palette.Hex("D9B27A"));
            var face = UiKit.SlicedArt(root, "Face", UiSprites.Capsule, size.y - 8f, Palette.Hex("F8E4BE"));
            UiKit.Stretch(face.rectTransform, 4, 4, 4, 6);
            value = UiKit.Label(root, "Value", "0", size.y * 0.72f, Brown, Brown, 0f, false, true);
            UiKit.Stretch(value.rectTransform);
            return root;
        }

        // ---- Sprites ----

        private static Sprite BuildBackground()
        {
            const int height = 256;
            var top = Palette.Hex("7E0A2B");
            var middle = Palette.Hex("E81A59");
            var bottom = Palette.Hex("8B0628");
            var pixels = new Color32[2 * height];
            for (var y = 0; y < height; y++)
            {
                var v = (y + 0.5f) / height;
                var color = v > 0.5f
                    ? Color.Lerp(middle, top, Mathf.SmoothStep(0f, 1f, (v - 0.5f) * 2f))
                    : Color.Lerp(bottom, middle, Mathf.SmoothStep(0f, 1f, v * 2f));
                pixels[y * 2] = color;
                pixels[y * 2 + 1] = color;
            }

            var texture = SpriteFactory.MakeTexture(2, height, pixels);
            return Sprite.Create(texture, new Rect(0f, 0f, 2f, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildClose()
        {
            var shape = new ShapeCanvas(128);
            shape.Segment(new Vector2(0.25f, 0.25f), new Vector2(0.75f, 0.75f), 0.18f);
            shape.Segment(new Vector2(0.25f, 0.75f), new Vector2(0.75f, 0.25f), 0.18f);
            return shape.Bake();
        }

        private static Sprite BuildGear()
        {
            var shape = new ShapeCanvas(128);
            var centre = new Vector2(0.5f, 0.5f);
            shape.Arc(centre, 0.26f, 0f, 0f, 0.14f);
            for (var i = 0; i < 8; i++)
            {
                var angle = i * 45f * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                shape.Segment(centre + direction * 0.3f, centre + direction * 0.42f, 0.15f);
            }

            return shape.Bake();
        }

        private static Sprite BuildPen()
        {
            var shape = new ShapeCanvas(128);
            shape.Segment(new Vector2(0.38f, 0.38f), new Vector2(0.76f, 0.76f), 0.2f);
            shape.Polygon(new[] { new Vector2(0.14f, 0.14f), new Vector2(0.24f, 0.4f), new Vector2(0.4f, 0.24f) }, 0.02f);
            return shape.Bake();
        }

        private static Sprite BuildMusic(bool off)
        {
            var shape = new ShapeCanvas(128);
            shape.Circle(new Vector2(0.36f, 0.28f), 0.14f);
            shape.Segment(new Vector2(0.48f, 0.3f), new Vector2(0.48f, 0.8f), 0.07f);
            shape.Segment(new Vector2(0.48f, 0.8f), new Vector2(0.78f, 0.68f), 0.1f);
            if (off)
            {
                shape.Segment(new Vector2(0.14f, 0.9f), new Vector2(0.86f, 0.1f), 0.09f);
            }

            return shape.Bake();
        }

        private static Sprite BuildSlash(float width)
        {
            var shape = new ShapeCanvas(128);
            shape.Segment(new Vector2(0.14f, 0.86f), new Vector2(0.86f, 0.14f), width);
            return shape.Bake();
        }

        private static Sprite BuildShield()
        {
            var shape = new ShapeCanvas(128);
            shape.Polygon(new[]
            {
                new Vector2(0.08f, 0.95f), new Vector2(0.92f, 0.95f), new Vector2(0.92f, 0.42f), new Vector2(0.5f, 0.04f), new Vector2(0.08f, 0.42f)
            }, 0.05f);
            return shape.Bake();
        }
    }
}
