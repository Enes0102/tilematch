using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The icons of the coin, the streak flame and the daily level. Each one uses the artist's picture when it is in
    /// Resources/UiArt (icon_coin, icon_flame, icon_daily) and a simple shape drawn in code until then.
    /// </summary>
    public static class GameIcons
    {
        private static Sprite flame;
        private static Sprite calendar;

        /// <summary>A white flame shape (tint it), or the artist's picture.</summary>
        public static Sprite Flame => flame != null ? flame : flame = UiArt.Get("icon_flame") ?? BuildFlame();

        /// <summary>A white calendar shape (tint it), or the artist's picture.</summary>
        public static Sprite Calendar => calendar != null ? calendar : calendar = UiArt.Get("icon_daily") ?? BuildCalendar();

        /// <summary>A gold coin: the artist's picture, or a disc with a darker rim and a shine.</summary>
        public static RectTransform Coin(Transform parent, string name, float size)
        {
            var root = UiKit.Rect(name, parent);
            root.sizeDelta = new Vector2(size, size);
            var art = UiArt.Get("icon_coin");
            if (art != null)
            {
                var picture = UiKit.Img(root, "Art", art, Color.white, 1f, false);
                picture.preserveAspect = true;
                UiKit.Stretch(picture.rectTransform);
                return root;
            }

            var rim = UiKit.Img(root, "Rim", UiSprites.Circle, new Color(0.78f, 0.45f, 0.05f, 1f), 1f, false);
            UiKit.Stretch(rim.rectTransform);
            var face = UiKit.Img(root, "Face", UiSprites.Circle, new Color(1f, 0.82f, 0.2f, 1f), 1f, false);
            UiKit.Stretch(face.rectTransform, size * 0.07f, size * 0.07f, size * 0.07f, size * 0.07f);
            var inner = UiKit.Img(root, "Inner", UiSprites.Circle, new Color(1f, 0.93f, 0.5f, 1f), 1f, false);
            UiKit.Stretch(inner.rectTransform, size * 0.22f, size * 0.22f, size * 0.22f, size * 0.22f);
            var shine = UiKit.Img(root, "Shine", UiSprites.Sparkle4, new Color(1f, 1f, 1f, 0.95f), 1f, false);
            UiKit.Place(shine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(size * 0.3f, size * 0.3f), new Vector2(-size * 0.14f, size * 0.14f));
            return root;
        }

        /// <summary>A flame: the artist's picture, or an orange flame with a yellow heart. <paramref name="lit"/> false greys it out.</summary>
        public static RectTransform FlameIcon(Transform parent, string name, float size, bool lit = true)
        {
            var root = UiKit.Rect(name, parent);
            root.sizeDelta = new Vector2(size, size);
            var art = lit ? UiArt.Get("icon_flame") : UiArt.Get("icon_flame_off") ?? UiArt.Get("icon_flame");
            if (art != null)
            {
                // The unlit flame is a see-through grey, so it reads as "not lit yet" without weighing on the capsule.
                var hasOff = UiArt.Get("icon_flame_off") != null;
                var picture = UiKit.Img(root, "Art", art, lit ? Color.white : hasOff ? new Color(1f, 1f, 1f, 0.85f) : new Color(0.5f, 0.55f, 0.55f, 0.6f), 1f, false);
                picture.preserveAspect = true;
                UiKit.Stretch(picture.rectTransform);
                return root;
            }

            var outer = UiKit.Img(root, "Outer", Flame, lit ? new Color(1f, 0.45f, 0.08f, 1f) : new Color(0.55f, 0.6f, 0.6f, 1f), 1f, false);
            UiKit.Stretch(outer.rectTransform);
            var heart = UiKit.Img(root, "Heart", Flame, lit ? new Color(1f, 0.88f, 0.3f, 1f) : new Color(0.7f, 0.74f, 0.74f, 1f), 1f, false);
            UiKit.Place(heart.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(size * 0.55f, size * 0.55f), new Vector2(0f, -size * 0.14f));
            return root;
        }

        /// <summary>A bullseye (first-try wins): the artist's picture (icon_target), or rings with a red centre.</summary>
        public static RectTransform Target(Transform parent, string name, float size)
        {
            var root = UiKit.Rect(name, parent);
            root.sizeDelta = new Vector2(size, size);
            var art = UiArt.Get("icon_target");
            if (art != null)
            {
                var picture = UiKit.Img(root, "Art", art, Color.white, 1f, false);
                picture.preserveAspect = true;
                UiKit.Stretch(picture.rectTransform);
                return root;
            }

            var colours = new[] { new Color(0.12f, 0.4f, 0.85f, 1f), Color.white, new Color(0.2f, 0.55f, 1f, 1f), Color.white, new Color(0.9f, 0.15f, 0.2f, 1f) };
            var insets = new[] { 0f, 0.1f, 0.2f, 0.32f, 0.42f };
            for (var i = 0; i < colours.Length; i++)
            {
                var ring = UiKit.Img(root, "Ring" + i, UiSprites.Circle, colours[i], 1f, false);
                var inset = size * insets[i];
                UiKit.Stretch(ring.rectTransform, inset, inset, inset, inset);
            }

            return root;
        }

        private static Sprite BuildFlame()
        {
            var shape = new ShapeCanvas(128);
            shape.Polygon(new[]
            {
                new Vector2(0.50f, 0.97f), new Vector2(0.60f, 0.82f), new Vector2(0.72f, 0.64f), new Vector2(0.82f, 0.44f),
                new Vector2(0.80f, 0.26f), new Vector2(0.68f, 0.11f), new Vector2(0.50f, 0.05f), new Vector2(0.32f, 0.11f),
                new Vector2(0.20f, 0.26f), new Vector2(0.18f, 0.44f), new Vector2(0.26f, 0.58f), new Vector2(0.35f, 0.50f),
                new Vector2(0.39f, 0.68f), new Vector2(0.45f, 0.82f)
            }, 0.03f);
            return shape.Bake();
        }

        private static Sprite BuildCalendar()
        {
            var shape = new ShapeCanvas(128);
            // The page, with two rings on top and a row of dots.
            shape.Polygon(new[] { new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.12f), new Vector2(0.84f, 0.76f), new Vector2(0.16f, 0.76f) }, 0.07f);
            shape.Segment(new Vector2(0.34f, 0.74f), new Vector2(0.34f, 0.92f), 0.1f);
            shape.Segment(new Vector2(0.66f, 0.74f), new Vector2(0.66f, 0.92f), 0.1f);
            return shape.Bake();
        }
    }
}
