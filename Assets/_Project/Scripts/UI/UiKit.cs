using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public static class Palette
    {
        public static readonly Color Cream = Hex("FFF8E7");
        public static readonly Color CreamDark = Hex("F0E2BE");
        public static readonly Color Forest = Hex("1F6B3A");
        public static readonly Color ForestDark = Hex("123D22");
        public static readonly Color Mint = Hex("7DE8A6");
        public static readonly Color MintDark = Hex("24C768");
        public static readonly Color Orange = Hex("FF8A1F");
        public static readonly Color Yellow = Hex("FFCE2B");
        public static readonly Color Red = Hex("FF4B3E");
        public static readonly Color Blue = Hex("2FA8FF");
        public static readonly Color Purple = Hex("9B63FF");
        public static readonly Color Gray = Hex("A9B3A5");
        public static readonly Color HardRed = Hex("E02B1F");
        public static readonly Color HardDark = Hex("6B1D18");
        public static readonly Color Bone = Hex("FFF3DC");
        public static readonly Color Deep = Hex("0F6B86");

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        public static Color Darken(Color c, float amount)
        {
            Color.RGBToHSV(c, out var h, out var s, out var v);
            return Color.HSVToRGB(h, Mathf.Clamp01(s + amount * 0.25f), Mathf.Clamp01(v * (1f - amount)));
        }

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        public static Color Lighten(Color c, float amount)
        {
            Color.RGBToHSV(c, out var h, out var s, out var v);
            return Color.HSVToRGB(h, Mathf.Clamp01(s * (1f - amount * 0.55f)), Mathf.Clamp01(v + (1f - v) * amount));
        }
    }

    public static class UiKit
    {
        private static TMP_FontAsset font;
        private static Material baseMaterial;
        private static TMP_FontAsset titleFont;
        private static Material titleBaseMaterial;
        private static readonly Dictionary<int, Material> Materials = new Dictionary<int, Material>();
        private static readonly Dictionary<int, Material> TitleMaterials = new Dictionary<int, Material>();

        private static Color backgroundTop = Palette.Mint;
        private static Color backgroundMiddle = Palette.Mint;
        private static Color backgroundBottom = Palette.Mint;

        public static void Init(GameConfig config)
        {
            font = config != null ? config.UiFont : null;
            baseMaterial = config != null ? config.UiTextMaterial : null;
            // Titles use their own bolder font; without one they fall back to the normal font.
            titleFont = config != null && config.TitleFont != null ? config.TitleFont : font;
            titleBaseMaterial = config != null && config.TitleMaterial != null ? config.TitleMaterial : baseMaterial;
            if (config != null)
            {
                backgroundTop = config.BackgroundTop;
                backgroundMiddle = config.BackgroundMiddle;
                backgroundBottom = config.BackgroundBottom;
            }

            Materials.Clear();
            TitleMaterials.Clear();
        }

        /// <summary>A vertical gradient in the same colours as the in-game background, for full-screen menus.</summary>
        public static Sprite CreateBackgroundSprite()
        {
            const int height = 128;
            var pixels = new Color32[2 * height];
            for (var y = 0; y < height; y++)
            {
                var v = (y + 0.5f) / height;
                var color = v > 0.5f
                    ? Color.Lerp(backgroundMiddle, backgroundTop, Mathf.SmoothStep(0f, 1f, (v - 0.5f) * 2f))
                    : Color.Lerp(backgroundBottom, backgroundMiddle, Mathf.SmoothStep(0f, 1f, v * 2f));
                pixels[y * 2] = color;
                pixels[y * 2 + 1] = color;
            }

            var texture = SpriteFactory.MakeTexture(2, height, pixels);
            return Sprite.Create(texture, new Rect(0f, 0f, 2f, height), new Vector2(0.5f, 0.5f), 100f);
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static void Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 position)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        public static Image Img(Transform parent, string name, Sprite sprite, Color color, float cornerScale = 1f, bool sliced = true)
        {
            var rt = Rect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sliced)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = cornerScale;
            }

            return image;
        }

        private static Material GetMaterial(Color outline, float width, bool shadow, bool title = false)
        {
            var source = title ? titleBaseMaterial : baseMaterial;
            var cache = title ? TitleMaterials : Materials;
            if (source == null)
            {
                return null;
            }

            var key = ((int)(outline.r * 255f) << 24) ^ ((int)(outline.g * 255f) << 16) ^ ((int)(outline.b * 255f) << 8) ^ (int)(width * 1000f) ^ (shadow ? 0x5A5A : 0);
            if (cache.TryGetValue(key, out var existing) && existing != null)
            {
                return existing;
            }

            var material = new Material(source);
            material.SetColor(ShaderUtilities.ID_OutlineColor, outline);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
            if (shadow)
            {
                material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.05f, 0.14f, 0.04f, 0.45f));
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.55f);
                material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.3f);
                material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
            }
            else
            {
                material.DisableKeyword(ShaderUtilities.Keyword_Underlay);
            }

            cache[key] = material;
            return material;
        }

        public static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color fill, Color? outline = null, float outlineWidth = 0.22f, bool shadow = true, bool title = false)
        {
            var rt = Rect(name, parent);
            var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
            var chosenFont = title ? titleFont : font;
            if (chosenFont != null)
            {
                label.font = chosenFont;
            }

            var outlineColor = outline ?? Palette.ForestDark;
            var material = GetMaterial(outlineColor, outlineWidth, shadow, title);
            if (material != null)
            {
                label.fontSharedMaterial = material;
            }

            label.text = text;
            label.fontSize = size;
            label.color = fill;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            label.richText = false;
            return label;
        }

        // The text stays exactly in the middle of the button; the icon sits right beside it (on its left) instead of far out at the button's edge.
        private static void NestleIcon(Image iconImage, TextMeshProUGUI label, Vector2 buttonSize, float iconShare)
        {
            if (iconImage == null)
            {
                return;
            }

            // Measured when the button is on screen (see IconBesideText), not now: a hidden screen measures zero.
            var nestle = label.gameObject.AddComponent<IconBesideText>();
            nestle.Icon = iconImage.rectTransform;
            nestle.Label = label;
            nestle.IconSize = Mathf.Min(buttonSize.x, buttonSize.y) * iconShare;
            nestle.Gap = IconGap;
            nestle.IconLift = 4f - label.rectTransform.anchoredPosition.y;
            nestle.CentreGroup = false;
        }

        // Space between a button's icon and its text.
        private const float IconGap = 22f;

        // Where the middle of a title-font button label sits above the button's centre: the buttons have a lip along the
        // bottom, so the face the text sits on is a little above the middle of the whole picture.
        private const float TitleLabelRise = 6f;

        public static PressButton Button(Transform parent, string name, Vector2 size, Color body, string text, float fontSize, Sprite icon = null, bool squircle = false, bool title = false, bool centreText = false)
        {
            var art = UiArt.Get((squircle ? "round_" : "button_") + UiArt.ColorName(body));
            if (art != null)
            {
                return ArtButton(parent, name, size, art, squircle, text, fontSize, icon, title, body, centreText);
            }

            var root = Rect(name, parent);
            root.sizeDelta = size;
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            var button = root.gameObject.AddComponent<PressButton>();

            var visual = Rect("Visual", root);
            Stretch(visual);
            var group = visual.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            var scale = squircle ? 0.32f : 0.4f;
            var shadow = Img(visual, "Shadow", UiSprites.SoftShadow, new Color(0.02f, 0.12f, 0.1f, 0.38f));
            Stretch(shadow.rectTransform, -16, -40, -16, 4);
            // Coloured rim and a deeper lip below make the button look chunky and solid.
            var outline = Img(visual, "Outline", UiSprites.Round, Palette.Darken(body, 0.66f), scale);
            Stretch(outline.rectTransform, -8, -24, -8, -8);
            var edge = Img(visual, "Edge", UiSprites.Round, Palette.Darken(body, 0.4f), scale);
            Stretch(edge.rectTransform, 0, -15, 0, 15);
            var rim = Img(visual, "Rim", UiSprites.Round, Palette.Lighten(body, 0.5f), scale);
            Stretch(rim.rectTransform, 0, 0, 0, -3);
            var face = Img(visual, "Body", UiSprites.RoundGradient, body, scale);
            Stretch(face.rectTransform, 0, 2, 0, 2);
            var gloss = Img(visual, "Gloss", UiSprites.Gloss, Color.white, scale);
            Stretch(gloss.rectTransform, 5, 5, 5, 5);

            // Candy highlight in the top-left corner and a small glint in the opposite one.
            var spot = Img(visual, "Spot", UiSprites.SoftCircle, new Color(1f, 1f, 1f, 0.5f), 1f, false);
            var spotSize = new Vector2(Mathf.Min(size.x * 0.34f, size.y * 0.7f), size.y * 0.2f);
            Place(spot.rectTransform, new Vector2(0.5f, 0.5f), spotSize, new Vector2(-size.x * 0.5f + spotSize.x * 0.75f + 10f, size.y * 0.5f - spotSize.y * 0.8f));
            spot.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 4f);

            Image iconImage = null;
            TextMeshProUGUI label = null;
            if (icon != null)
            {
                var iconSize = Mathf.Min(size.x, size.y) * (string.IsNullOrEmpty(text) ? 0.62f : 0.5f);
                var offset = (string.IsNullOrEmpty(text) ? Vector2.zero : new Vector2(-size.x * 0.5f + iconSize * 0.5f + size.y * 0.28f, 0f)) + new Vector2(0f, 3f);
                iconImage = Img(visual, "Icon", icon, Palette.Cream, 1f, false);
                iconImage.preserveAspect = true;
                Place(iconImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(iconSize, iconSize), offset);
                var iconShadow = iconImage.gameObject.AddComponent<Shadow>();
                iconShadow.effectColor = new Color(0f, 0f, 0f, 0.3f);
                iconShadow.effectDistance = new Vector2(0f, -6f);
            }

            if (size.x >= 300f)
            {
                var glint = Img(visual, "Glint", UiSprites.Sparkle4, new Color(1f, 1f, 1f, 0.95f), 1f, false);
                Place(glint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(40f, 40f), new Vector2(size.x * 0.5f - 46f, size.y * 0.5f - 30f));
            }

            if (!string.IsNullOrEmpty(text))
            {
                label = title
                    ? Label(visual, "Label", text, fontSize, Palette.Cream, Palette.Darken(body, 0.7f), 0.24f, true, true)
                    : Label(visual, "Label", text, fontSize, Palette.Cream);
                Place(label.rectTransform, new Vector2(0.5f, 0.5f), size, new Vector2(title || centreText ? 0f : (icon != null ? size.y * 0.22f : 0f), title ? TitleLabelRise : 5f));
                if (title)
                {
                    label.gameObject.AddComponent<CurvedText>();
                }

                if (title || centreText)
                {
                    NestleIcon(iconImage, label, size, 0.5f);
                }
            }

            var disabled = Img(visual, "Disabled", UiSprites.Round, new Color(0.45f, 0.5f, 0.45f, 0.62f), scale);
            Stretch(disabled.rectTransform);
            disabled.gameObject.SetActive(false);

            button.Setup(root, visual, group, disabled.gameObject, label, iconImage);
            return button;
        }

        // A button made from the artist's sprites: one 9-sliced (or round) body image, the icon and the label.
        private static PressButton ArtButton(Transform parent, string name, Vector2 size, Sprite art, bool round, string text, float fontSize, Sprite icon, bool title, Color body, bool centreText)
        {
            var root = Rect(name, parent);
            root.sizeDelta = size;
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            var button = root.gameObject.AddComponent<PressButton>();

            var visual = Rect("Visual", root);
            Stretch(visual);
            var group = visual.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            // Two copies of the button's own shape, one wide and faint, one tight, make a soft pill-shaped shadow.
            var farShadow = ArtBody(visual, "ShadowFar", art, round, size.y, new Color(0.02f, 0.14f, 0.12f, 0.12f));
            Stretch(farShadow.rectTransform, -12, -36, -12, 26);
            var nearShadow = ArtBody(visual, "Shadow", art, round, size.y, new Color(0.02f, 0.12f, 0.1f, 0.22f));
            Stretch(nearShadow.rectTransform, -3, -20, -3, 12);
            var face = ArtBody(visual, "Body", art, round, size.y, Color.white);

            Image iconImage = null;
            TextMeshProUGUI label = null;
            if (icon != null)
            {
                var iconSize = Mathf.Min(size.x, size.y) * (string.IsNullOrEmpty(text) ? 0.6f : 0.52f);
                var offset = (string.IsNullOrEmpty(text) ? Vector2.zero : new Vector2(-size.x * 0.5f + iconSize * 0.5f + size.y * 0.3f, 0f)) + new Vector2(0f, 4f);
                iconImage = Img(visual, "Icon", icon, UiArt.IsArt(icon) ? Color.white : Palette.Cream, 1f, false);
                iconImage.preserveAspect = true;
                Place(iconImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(iconSize, iconSize), offset);
                var iconShadow = iconImage.gameObject.AddComponent<Shadow>();
                iconShadow.effectColor = new Color(0f, 0f, 0f, 0.25f);
                iconShadow.effectDistance = new Vector2(0f, -5f);
            }

            if (!string.IsNullOrEmpty(text))
            {
                // Title buttons get the bolder font and an outline in a dark shade of the button's own colour.
                label = title
                    ? Label(visual, "Label", text, fontSize, Palette.Cream, Palette.Darken(body, 0.7f), 0.24f, true, true)
                    : Label(visual, "Label", text, fontSize, Palette.Cream);
                Place(label.rectTransform, new Vector2(0.5f, 0.5f), size, new Vector2(title || centreText ? 0f : (icon != null ? size.y * 0.22f : 0f), title ? TitleLabelRise : 8f));
                if (title)
                {
                    // Centred on the letters themselves, exactly in the middle of the button.
                    label.gameObject.AddComponent<CurvedText>();
                }

                if (title || centreText)
                {
                    NestleIcon(iconImage, label, size, 0.52f);
                }
            }

            var disabled = ArtBody(visual, "Disabled", art, round, size.y, new Color(0.3f, 0.36f, 0.42f, 0.55f));
            disabled.gameObject.SetActive(false);

            button.Setup(root, visual, group, disabled.gameObject, label, iconImage);
            return button;
        }

        /// <summary>
        /// A thin gold line around a button made from the artist's sprites: the same gold as the frames of the profile and
        /// settings pages. It is drawn behind the body, so it only shows as a border.
        /// </summary>
        public static void GoldOutline(PressButton button, float width = 7f)
        {
            var visual = button.Root.Find("Visual");
            var body = visual != null ? visual.Find("Body") : null;
            var bodyImage = body != null ? body.GetComponent<Image>() : null;
            if (bodyImage == null || bodyImage.sprite == null)
            {
                return;
            }

            var index = body.GetSiblingIndex();
            var layers = new[]
            {
                (PageKit.GoldDark, width + 2.5f, "GoldRim"),
                (PageKit.Gold, width, "GoldLine")
            };
            for (var i = 0; i < layers.Length; i++)
            {
                // A plain white capsule, tinted: the button's own picture would mix its green or blue into the gold.
                var image = SlicedArt(visual, layers[i].Item3, UiSprites.Capsule, button.Root.rect.height + layers[i].Item2 * 2f, layers[i].Item1);
                var grow = -layers[i].Item2;
                Stretch(image.rectTransform, grow, grow - 1.5f, grow, grow);
                image.transform.SetSiblingIndex(index + i);
            }
        }

        private static Image ArtBody(Transform parent, string name, Sprite art, bool round, float height, Color color)
        {
            var image = Img(parent, name, art, color, 1f, !round);
            image.raycastTarget = false;
            Stretch(image.rectTransform);
            if (!round)
            {
                ScaleSlicedHeight(image, art, height);
            }

            return image;
        }

        // The sliced top and bottom borders together take up most of the button's height; the middle strip stays small.
        /// <summary>A piece cut from the middle of a picture (between two shares of its width), so a bar fill with round ends can become a plain strip.</summary>
        public static Sprite CentreStrip(Sprite art, float from, float to)
        {
            var r = art.rect;
            var strip = new Rect(r.x + r.width * from, r.y, r.width * (to - from), r.height);
            return Sprite.Create(art.texture, strip, new Vector2(0.5f, 0.5f), art.pixelsPerUnit, 0u, SpriteMeshType.FullRect);
        }

        /// <summary>
        /// A 9-sliced picture that fills its parent: the corners and round ends keep the art's own proportions at the given
        /// displayed height, and only the middle stretches (used for the bars and the combo badge).
        /// </summary>
        public static Image SlicedArt(Transform parent, string name, Sprite art, float height, Color color)
        {
            var image = Img(parent, name, art, color, 1f, true);
            image.raycastTarget = false;
            Stretch(image.rectTransform);
            image.pixelsPerUnitMultiplier = Mathf.Max(0.05f, art.rect.height / Mathf.Max(1f, height));
            return image;
        }

        private static void ScaleSlicedHeight(Image image, Sprite art, float height)
        {
            var vertical = art.border.y + art.border.w;
            image.pixelsPerUnitMultiplier = Mathf.Max(0.3f, vertical / Mathf.Max(1f, height * 0.84f));
        }

        // Makes the sliced border show up as roughly `displayedBorder` canvas units, whatever size the art has.
        private static void ScaleSlicedBorder(Image image, Sprite art, float displayedBorder)
        {
            image.pixelsPerUnitMultiplier = Mathf.Max(0.3f, art.border.x / Mathf.Max(1f, displayedBorder));
        }

        /// <summary>Re-colours every layer of a button made by <see cref="Button"/> so rim, lip and body stay in tune.</summary>
        public static void Recolor(PressButton button, Color body)
        {
            var visual = button.Root.Find("Visual");
            if (visual.Find("Rim") == null)
            {
                // Artist's sprites: swap the picture for the one in the nearest colour.
                var image = visual.Find("Body").GetComponent<Image>();
                var round = image.type != Image.Type.Sliced;
                var art = UiArt.Get((round ? "round_" : "button_") + UiArt.ColorName(body));
                if (art != null)
                {
                    foreach (var layer in new[] { "Body", "Disabled", "Shadow", "ShadowFar" })
                    {
                        var layerImage = visual.Find(layer).GetComponent<Image>();
                        layerImage.sprite = art;
                        if (!round)
                        {
                            ScaleSlicedHeight(layerImage, art, button.Root.rect.height);
                        }
                    }
                }

                return;
            }

            visual.Find("Body").GetComponent<Image>().color = body;
            visual.Find("Edge").GetComponent<Image>().color = Palette.Darken(body, 0.4f);
            visual.Find("Rim").GetComponent<Image>().color = Palette.Lighten(body, 0.5f);
            visual.Find("Outline").GetComponent<Image>().color = Palette.Darken(body, 0.66f);
        }

        /// <summary>Builds the empty and the golden star on top of each other. Without art it draws a plain star.</summary>
        public static void BuildStar(RectTransform star, float size, out Image back, out Image gold)
        {
            var goldArt = UiArt.Get("star");
            var emptyArt = UiArt.Get("star_empty");
            if (goldArt != null && emptyArt != null)
            {
                back = Img(star, "Back", emptyArt, Color.white, 1f, false);
                back.preserveAspect = true;
                Stretch(back.rectTransform);
                gold = Img(star, "Gold", goldArt, Color.white, 1f, false);
                gold.preserveAspect = true;
                Stretch(gold.rectTransform);
                return;
            }

            var starShadow = Img(star, "Shadow", UiSprites.Star, new Color(0f, 0.1f, 0.15f, 0.35f), 1f, false);
            Place(starShadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(size, size), new Vector2(0f, -7f));
            var outline = Img(star, "Outline", UiSprites.Star, new Color(0.9f, 1f, 1f, 0.95f), 1f, false);
            Stretch(outline.rectTransform, -9, -9, -9, -9);
            back = Img(star, "Back", UiSprites.Star, new Color(0.08f, 0.28f, 0.36f, 1f), 1f, false);
            Stretch(back.rectTransform);
            gold = Img(star, "Gold", UiSprites.Star, Palette.Yellow, 1f, false);
            Stretch(gold.rectTransform);
        }

        /// <summary>Shows a single star image as earned (gold) or not earned.</summary>
        public static void SetStar(Image image, bool earned, Color off)
        {
            var goldArt = UiArt.Get("star");
            var emptyArt = UiArt.Get("star_empty");
            if (goldArt != null && emptyArt != null)
            {
                image.sprite = earned ? goldArt : emptyArt;
                image.color = Color.white;
                image.preserveAspect = true;
                return;
            }

            image.color = earned ? Palette.Yellow : off;
        }

        /// <summary>A small skull: bone-coloured head with dark outline, eye sockets, nose and teeth.</summary>
        public static RectTransform SkullIcon(Transform parent, string name, float size, Color bone, Color detail)
        {
            var root = Rect(name, parent);
            root.sizeDelta = new Vector2(size, size);
            var skullArt = UiArt.Get("skull");
            if (skullArt != null)
            {
                var picture = Img(root, "Skull", skullArt, Color.white, 1f, false);
                picture.preserveAspect = true;
                Stretch(picture.rectTransform);
                return root;
            }

            var dropShadow = Img(root, "Shadow", UiSprites.Skull, new Color(0f, 0f, 0f, 0.3f), 1f, false);
            Place(dropShadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(size, size), new Vector2(0f, -size * 0.05f));
            var outline = Img(root, "Outline", UiSprites.Skull, Palette.Darken(detail, 0.5f), 1f, false);
            var pad = -size * 0.07f;
            Stretch(outline.rectTransform, pad, pad, pad, pad);
            var head = Img(root, "Bone", UiSprites.Skull, bone, 1f, false);
            Stretch(head.rectTransform);
            var shade = Img(root, "Shade", UiSprites.SkullShade, new Color(0.5f, 0.32f, 0.22f, 0.16f), 1f, false);
            Stretch(shade.rectTransform);
            var shine = Img(root, "Shine", UiSprites.SkullShine, new Color(1f, 1f, 1f, 0.85f), 1f, false);
            Stretch(shine.rectTransform);
            var face = Img(root, "Details", UiSprites.SkullDetails, detail, 1f, false);
            Stretch(face.rectTransform);
            return root;
        }

        /// <summary>A padlock: coloured body with a keyhole, steel shackle and a highlight, on a dark outline.</summary>
        public static RectTransform LockIcon(Transform parent, string name, float size, Color body, Color shackle, Color outlineColor)
        {
            var root = Rect(name, parent);
            root.sizeDelta = new Vector2(size, size);
            var lockArt = UiArt.Get("lock");
            if (lockArt != null)
            {
                var picture = Img(root, "Lock", lockArt, Color.white, 1f, false);
                picture.preserveAspect = true;
                Stretch(picture.rectTransform);
                return root;
            }

            var dropShadow = Img(root, "Shadow", UiSprites.Lock, new Color(0f, 0f, 0f, 0.3f), 1f, false);
            Place(dropShadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(size, size), new Vector2(0f, -size * 0.05f));
            var outline = Img(root, "Outline", UiSprites.Lock, outlineColor, 1f, false);
            var pad = -size * 0.07f;
            Stretch(outline.rectTransform, pad, pad, pad, pad);
            var arc = Img(root, "Shackle", UiSprites.LockShackle, shackle, 1f, false);
            Stretch(arc.rectTransform);
            var plate = Img(root, "Body", UiSprites.LockBody, body, 1f, false);
            Stretch(plate.rectTransform);
            var hole = Img(root, "Keyhole", UiSprites.LockKeyhole, Palette.Darken(body, 0.7f), 1f, false);
            Stretch(hole.rectTransform);
            var shine = Img(root, "Shine", UiSprites.LockShine, new Color(1f, 1f, 1f, 0.7f), 1f, false);
            Stretch(shine.rectTransform);
            return root;
        }

        public static RectTransform Panel(Transform parent, string name, Vector2 size, Color body)
        {
            var root = Rect(name, parent);
            root.sizeDelta = size;
            var shadow = Img(root, "Shadow", UiSprites.SoftShadow, new Color(0.03f, 0.1f, 0.02f, 0.38f));
            Stretch(shadow.rectTransform, -26, -54, -26, 14);
            var panelArt = UiArt.Get("panel");
            if (panelArt != null)
            {
                var frame = Img(root, "Body", panelArt, Color.white, 1f, true);
                Stretch(frame.rectTransform, -10, -10, -10, -10);
                ScaleSlicedBorder(frame, panelArt, 70f);
                return root;
            }

            var outline = Img(root, "Outline", UiSprites.Round, Palette.ForestDark, 0.4f);
            Stretch(outline.rectTransform, -10, -10, -10, -10);
            var face = Img(root, "Body", UiSprites.RoundGradient, body, 0.4f);
            Stretch(face.rectTransform);
            var inner = Img(root, "Inner", UiSprites.Round, Palette.WithAlpha(Palette.CreamDark, 0.55f), 0.4f);
            Stretch(inner.rectTransform, 26, 26, 26, 26);
            return root;
        }

        public static RectTransform Ribbon(Transform parent, string name, Vector2 size, Color color, string text, float fontSize)
        {
            var root = Rect(name, parent);
            root.sizeDelta = size;
            var ribbonColor = UiArt.ColorName(color);
            var ribbonArt = UiArt.Get("ribbon_" + (ribbonColor == "red" || ribbonColor == "blue" ? ribbonColor : "orange"));
            if (ribbonArt != null)
            {
                // The sprite is sized so its band is as tall as requested; the band's centre sits on the ribbon's centre.
                const float bandFraction = 0.45f;
                const float bandCentreFromTop = 0.22f;
                var aspect = ribbonArt.rect.width / ribbonArt.rect.height;
                var width = Mathf.Max(size.x * 1.04f, size.y / bandFraction * aspect);
                var picture = Img(root, "Art", ribbonArt, Color.white, 1f, false);
                Place(picture.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(width, width / aspect), Vector2.zero);
                picture.rectTransform.pivot = new Vector2(0.5f, 1f - bandCentreFromTop);
                picture.rectTransform.anchoredPosition = Vector2.zero;
                var ribbonLabel = Label(root, "Label", text, fontSize, Palette.Cream, Palette.Darken(color, 0.72f), 0.24f, true, true);
                // The text stays on the front band (about 60% of the picture's width, which is where the band is flat
                // enough), shrinks to fit it, and follows the band's own arch: the band drops by about 0.59 x d x d / width.
                Place(ribbonLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(width * 0.6f, size.y), Vector2.zero);
                ribbonLabel.enableAutoSizing = true;
                ribbonLabel.fontSizeMax = fontSize;
                ribbonLabel.fontSizeMin = fontSize * 0.4f;
                var arch = ribbonLabel.gameObject.AddComponent<CurvedText>();
                arch.Curvature = 0.59f / width;
                root.gameObject.AddComponent<RibbonArch>().Curvature = arch.Curvature;
                return root;
            }

            var tailColor = Palette.Darken(color, 0.32f);
            var tailSize = new Vector2(size.y * 0.9f, size.y * 0.8f);
            for (var i = 0; i < 2; i++)
            {
                var sign = i == 0 ? -1f : 1f;
                var tailOutline = Img(root, "TailOutline", UiSprites.Round, Palette.Darken(color, 0.66f), 0.4f);
                Place(tailOutline.rectTransform, new Vector2(0.5f, 0.5f), tailSize + new Vector2(14f, 14f), new Vector2(sign * (size.x * 0.5f - 8f), -size.y * 0.2f));
                tailOutline.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -sign * 6f);
                var tail = Img(root, "Tail", UiSprites.RoundGradient, tailColor, 0.4f);
                Place(tail.rectTransform, new Vector2(0.5f, 0.5f), tailSize, new Vector2(sign * (size.x * 0.5f - 8f), -size.y * 0.2f));
                tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -sign * 6f);
            }

            var shadow = Img(root, "Shadow", UiSprites.SoftShadow, new Color(0.03f, 0.1f, 0.02f, 0.3f));
            Stretch(shadow.rectTransform, -14, -30, -14, 4);
            var outline = Img(root, "Outline", UiSprites.Round, Palette.Darken(color, 0.66f), 0.45f);
            Stretch(outline.rectTransform, -8, -8, -8, -8);
            var edge = Img(root, "Edge", UiSprites.Round, tailColor, 0.45f);
            Stretch(edge.rectTransform, 0, -10, 0, 10);
            var face = Img(root, "Body", UiSprites.RoundGradient, color, 0.45f);
            Stretch(face.rectTransform);
            var gloss = Img(root, "Gloss", UiSprites.Gloss, Color.white, 0.45f);
            Stretch(gloss.rectTransform, 4, 4, 4, 4);
            var label = Label(root, "Label", text, fontSize, Palette.Cream, Palette.Darken(color, 0.72f), 0.24f, true, true);
            Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(size.x * 0.8f, size.y), new Vector2(0f, 4f));
            label.enableAutoSizing = true;
            label.fontSizeMax = fontSize;
            label.fontSizeMin = fontSize * 0.4f;
            label.gameObject.AddComponent<CurvedText>();
            return root;
        }
    }
}
