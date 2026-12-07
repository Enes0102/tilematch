using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Turns the artist's JPG files in Art/UI (white or green backgrounds) into transparent PNG sprites under
    /// Resources/UiArt, trimmed and sized for the game. Nothing is drawn here: pixels only come from the source files.
    /// </summary>
    public static class UiArtProcessor
    {
        public const string SourceFolder = "Assets/_Project/Art/UI";
        public const string OutputFolder = "Assets/_Project/Resources/UiArt";

        private enum Background
        {
            None,
            White,
            WhiteStrict,
            Green,
            Black,
            Light
        }

        private struct Spec
        {
            public Background Bg;
            public int MaxSize;
            public float SliceFraction;
            public bool FillHoles;
            public float TopFraction;
            public float BottomFraction;
            public float BadgeMask;
            // Colour boost applied while importing (1 = none): more saturated and a little brighter.
            public float Saturation;
            public float Brightness;

            /// <summary>Above 0: turns the picture into a black-and-white version (by the brightness of each colour) with this much contrast.</summary>
            public float Grey;

            /// <summary>Above 0: small bites the clean-up took out of the edge (bright highlights that look like the background) are filled back, up to this many source pixels deep.</summary>
            public int FillBites;
        }

        private static Spec SpecFor(string name)
        {
            if (name == "button_green")
            {
                // The green is a deep forest shade next to the others; made fresher and brighter so Play stands out.
                return new Spec { Bg = Background.White, MaxSize = 512, SliceFraction = 0.33f, TopFraction = 0.30f, BottomFraction = 0.44f, Saturation = 1.15f, Brightness = 1.3f };
            }

            if (name.StartsWith("button_"))
            {
                // The darker lip along the bottom starts about two thirds down, so the bottom border has to include it;
                // otherwise stretching the button vertically pulls the lip's edge out into a point at each end.
                return new Spec { Bg = Background.White, MaxSize = 512, SliceFraction = 0.33f, TopFraction = 0.30f, BottomFraction = 0.44f };
            }

            if (name == "panel")
            {
                return new Spec { Bg = Background.White, MaxSize = 768, SliceFraction = 0.24f };
            }

            if (name.StartsWith("round_") || name.StartsWith("ribbon_") || name == "star" || name == "skull")
            {
                return new Spec { Bg = Background.White, MaxSize = 512 };
            }

            // The coin, the flame and the daily calendar are pictures on a plain white background (the older icons are on green).
            // The calendar's cream page is nearly white, so it keeps its light edges.
            if (name == "icon_coin" || name == "icon_flame")
            {
                return new Spec { Bg = Background.White, MaxSize = 256 };
            }

            // The page icons (close, settings, pen, bullseye, music) are drawn on a plain white background.
            // They are cream-white themselves, so the strict clean-up keeps their pale edges, and the white inside the gear
            // and inside the note is cleared (FillHoles).
            if (name == "icon_music_off")
            {
                // This picture's background is a slightly grey off-white, which the strict clean-up leaves behind as specks.
                return new Spec { Bg = Background.Light, MaxSize = 256, FillHoles = true };
            }

            if (name == "icon_close")
            {
                // Its bright top highlights look like the white background, so the edge got ragged bites: fill them back.
                return new Spec { Bg = Background.WhiteStrict, MaxSize = 256, FillHoles = true, FillBites = 9 };
            }

            if (name == "icon_settings" || name == "icon_pen" || name == "icon_music_on")
            {
                return new Spec { Bg = Background.WhiteStrict, MaxSize = 256, FillHoles = true };
            }

            if (name == "icon_target")
            {
                return new Spec { Bg = Background.White, MaxSize = 256 };
            }

            if (name == "icon_daily")
            {
                return new Spec { Bg = Background.WhiteStrict, MaxSize = 256 };
            }

            if (name.StartsWith("icon_"))
            {
                return new Spec { Bg = Background.Green, MaxSize = 256 };
            }

            if (name == "logo_title")
            {
                // The game's name as a picture on plain white (with a faint shadow): the strict clean-up keeps its cream letters.
                return new Spec { Bg = Background.Light, MaxSize = 1024 };
            }

            if (name.StartsWith("bg_"))
            {
                return new Spec { Bg = Background.None, MaxSize = 1024 };
            }

            if (name == "sparkle")
            {
                return new Spec { Bg = Background.Black, MaxSize = 256 };
            }

            if (name == "app_icon")
            {
                return new Spec { Bg = Background.None, MaxSize = 512 };
            }

            // Frames and plates have coloured rims, so the full clean-up (JPEG speckles, soft shadow) is safe.
            if (name == "tray_frame")
            {
                return new Spec { Bg = Background.White, MaxSize = 1024 };
            }

            if (name == "dock")
            {
                return new Spec { Bg = Background.White, MaxSize = 768, SliceFraction = 0.3f };
            }

            if (name == "star_plate")
            {
                return new Spec { Bg = Background.White, MaxSize = 512 };
            }

            // Pill-shaped bars: stretched sideways, so the round ends (half the height each) stay as they are.
            // The empty track pictures are frames with a plain white inside that has to be cleared.
            if (name == "combo_badge")
            {
                return new Spec { Bg = Background.White, MaxSize = 1024, SliceFraction = 0.48f };
            }

            // The score bar: a thick cream frame and an orange fill, both capsules with fully round ends (so the slice is
            // half the height on every side). The frame's inside is plain white and has to be cleared.
            if (name == "progress_fill")
            {
                return new Spec { Bg = Background.White, MaxSize = 1024, SliceFraction = 0.49f };
            }

            if (name == "progress_track")
            {
                return new Spec { Bg = Background.White, MaxSize = 1024, SliceFraction = 0.49f, FillHoles = true };
            }

            // The yellow combo timer fill is made more vivid when it is imported.
            if (name == "combo_timer_fill")
            {
                return new Spec { Bg = Background.White, MaxSize = 1024, SliceFraction = 0.48f, Saturation = 1.35f, Brightness = 1.08f };
            }

            if (name == "combo_timer_track")
            {
                return new Spec { Bg = Background.White, MaxSize = 1024, SliceFraction = 0.48f, FillHoles = true };
            }

            // Pale rims (white or silver ring, glass): clean the light shadow but stop at the darker rim line.
            if (name == "badge_dark")
            {
                return new Spec { Bg = Background.Light, MaxSize = 512, BadgeMask = 1.0f };
            }

            if (name == "badge_red")
            {
                return new Spec { Bg = Background.WhiteStrict, MaxSize = 512, BadgeMask = 1.08f };
            }

            if (name == "star_empty")
            {
                return new Spec { Bg = Background.Light, MaxSize = 512 };
            }

            if (name == "lock")
            {
                // The gap inside the shackle is plain white and fully enclosed, so it has to be removed explicitly.
                return new Spec { Bg = Background.White, MaxSize = 512, FillHoles = true };
            }

            // Everything with a pale rim or glass look (badges, lock, empty star, trays) keeps its light edges.
            return new Spec { Bg = Background.WhiteStrict, MaxSize = 512 };
        }

        [MenuItem("Tools/TileMatch/Process UI Art")]
        public static void ProcessAll()
        {
            var root = Directory.GetParent(Application.dataPath).FullName;
            var sourceDir = Path.Combine(root, SourceFolder);
            var outputDir = Path.Combine(root, OutputFolder);
            if (!Directory.Exists(sourceDir))
            {
                Debug.LogWarning("UiArt: kaynak klasor yok: " + SourceFolder);
                return;
            }

            Directory.CreateDirectory(outputDir);
            var written = new List<(string path, Spec spec)>();
            var files = Directory.GetFiles(sourceDir).Where(IsImage).OrderBy(f => f, StringComparer.Ordinal);
            foreach (var file in files)
            {
                var name = Path.GetFileNameWithoutExtension(file);
                if (name.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                {
                    name = name.Substring(0, name.Length - 4);
                }

                var spec = SpecFor(name);
                var target = Path.Combine(outputDir, name + ".png");
                if (ProcessFile(file, target, spec))
                {
                    written.Add((OutputFolder + "/" + name + ".png", spec));
                }

                // A greyed copy of the flame, shown while the day's streak is not safe yet.
                if (name == "icon_flame")
                {
                    var off = spec;
                    off.Grey = 1.5f;
                    off.Brightness = 0.9f;
                    if (ProcessFile(file, Path.Combine(outputDir, "icon_flame_off.png"), off))
                    {
                        written.Add((OutputFolder + "/icon_flame_off.png", off));
                    }
                }
            }

            AssetDatabase.Refresh();
            foreach (var (path, spec) in written)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                ApplyImportSettings(path, spec);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("UiArt: " + written.Count + " gorsel islendi.");
        }

        private static bool IsImage(string file)
        {
            return file.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                || file.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                || file.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
        }

        private static bool ProcessFile(string source, string target, Spec spec)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(File.ReadAllBytes(source)))
            {
                Debug.LogError("UiArt: gorsel okunamadi: " + source);
                UnityEngine.Object.DestroyImmediate(tex);
                return false;
            }

            var w = tex.width;
            var h = tex.height;
            var pixels = tex.GetPixels32();
            UnityEngine.Object.DestroyImmediate(tex);

            if (spec.Bg == Background.Black)
            {
                pixels = BlackToAlpha(pixels);
            }
            else if (spec.Bg != Background.None)
            {
                pixels = RemoveBackground(pixels, w, h, spec.Bg, spec.FillHoles, spec.FillBites);
            }

            if (spec.BadgeMask > 0f)
            {
                ApplyBadgeMask(pixels, w, h, spec.BadgeMask);
            }

            if (spec.Saturation > 0f && (Math.Abs(spec.Saturation - 1f) > 0.001f || Math.Abs(spec.Brightness - 1f) > 0.001f))
            {
                BoostColour(pixels, spec.Saturation, spec.Brightness <= 0f ? 1f : spec.Brightness);
            }

            if (spec.Grey > 0f)
            {
                Greyscale(pixels, spec.Grey, spec.Brightness <= 0f ? 1f : spec.Brightness);
            }

            pixels = Crop(pixels, ref w, ref h, spec.Bg == Background.None ? 0 : 3);
            pixels = Downscale(pixels, ref w, ref h, spec.MaxSize);

            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            outTex.SetPixels32(pixels);
            File.WriteAllBytes(target, outTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(outTex);
            return true;
        }

        // A black-and-white copy: each colour becomes the grey of its own brightness (so the dark outline stays darker than
        // the bright heart), stretched around the middle by `contrast` and scaled by `brightness`.
        private static void Greyscale(Color32[] px, float contrast, float brightness)
        {
            for (var i = 0; i < px.Length; i++)
            {
                if (px[i].a == 0)
                {
                    continue;
                }

                var luminance = (0.299f * px[i].r + 0.587f * px[i].g + 0.114f * px[i].b) / 255f;
                var g = Mathf.Clamp01((luminance - 0.5f) * contrast + 0.5f) * brightness;
                var b = (byte)Mathf.RoundToInt(g * 255f);
                px[i] = new Color32(b, b, b, px[i].a);
            }
        }

        private static void BoostColour(Color32[] px, float saturation, float brightness)
        {
            for (var i = 0; i < px.Length; i++)
            {
                if (px[i].a == 0)
                {
                    continue;
                }

                Color.RGBToHSV(new Color32(px[i].r, px[i].g, px[i].b, 255), out var h, out var s, out var v);
                var c = Color.HSVToRGB(h, Mathf.Clamp01(s * saturation), Mathf.Clamp01(v * brightness));
                px[i] = new Color32((byte)Mathf.RoundToInt(c.r * 255f), (byte)Mathf.RoundToInt(c.g * 255f), (byte)Mathf.RoundToInt(c.b * 255f), px[i].a);
            }
        }

        // A round badge: everything outside the ring (the soft shadow under it) is cut away with an ellipse around the ring.
        private static void ApplyBadgeMask(Color32[] px, int w, int h, float lowerStretch)
        {
            int minX = w, maxX = -1, minY = h, maxY = -1;
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var c = px[y * w + x];
                    if (c.a < 200)
                    {
                        continue;
                    }

                    var mx = Math.Max(c.r, Math.Max(c.g, c.b));
                    var mn = Math.Min(c.r, Math.Min(c.g, c.b));
                    if (mx - mn > 70 || mx < 110)
                    {
                        minX = Math.Min(minX, x);
                        maxX = Math.Max(maxX, x);
                        minY = Math.Min(minY, y);
                        maxY = Math.Max(maxY, y);
                    }
                }
            }

            if (maxX < 0)
            {
                return;
            }

            var cxi = (minX + maxX) / 2;
            var cyi = (minY + maxY) / 2;
            var top = cyi;
            while (top > 0 && px[(top - 1) * w + cxi].a > 40)
            {
                top--;
            }

            var left = cxi;
            while (left > 0 && px[cyi * w + left - 1].a > 40)
            {
                left--;
            }

            var right = cxi;
            while (right < w - 1 && px[cyi * w + right + 1].a > 40)
            {
                right++;
            }

            var rx = (right - left) / 2f + 1f;
            var cx = (left + right) / 2f;
            var cy = (float)cyi;
            var ryUp = cy - top + 1f;
            var ryDown = Math.Min(ryUp, rx) * lowerStretch;
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var dx = (x - cx) / rx;
                    var dy = y < cy ? (y - cy) / ryUp : (y - cy) / ryDown;
                    if (dx * dx + dy * dy > 1.02f)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }
        }

        // Light on black (glows, sparkles): the brightness of a pixel becomes its opacity.
        private static Color32[] BlackToAlpha(Color32[] src)
        {
            var result = new Color32[src.Length];
            for (var i = 0; i < src.Length; i++)
            {
                var c = src[i];
                var peak = Math.Max(c.r, Math.Max(c.g, c.b));
                if (peak < 6)
                {
                    result[i] = new Color32(0, 0, 0, 0);
                    continue;
                }

                var scale = 255f / peak;
                result[i] = new Color32((byte)Math.Min(255f, c.r * scale), (byte)Math.Min(255f, c.g * scale), (byte)Math.Min(255f, c.b * scale), (byte)peak);
            }

            return result;
        }

        private static bool IsBackground(Color32 c, Background mode, bool expanding)
        {
            var mn = Math.Min(c.r, Math.Min(c.g, c.b));
            var mx = Math.Max(c.r, Math.Max(c.g, c.b));
            switch (mode)
            {
                case Background.White:
                    // Seeds are pure white; the flood then also swallows the pale grey drop shadow around the art.
                    return expanding ? mn >= 150 && mx - mn <= 14 : mn >= 240 && mx - mn <= 12;
                case Background.Light:
                    return expanding ? mn >= 224 && mx - mn <= 10 : mn >= 240 && mx - mn <= 12;
                case Background.WhiteStrict:
                    return mn >= 249 && mx - mn <= 6;
                case Background.Green:
                    // Also catches the dark green shadow under an icon; cream icons never look this green.
                    return c.g > 35 && c.g > c.r + 12 && c.g > c.b + 12;
                default:
                    return false;
            }
        }

        // Opening of the background mask: pieces of background narrower than the radius (the bites) disappear, wide areas stay.
        private static void FillBitesInMask(bool[] mask, int w, int h, int radius)
        {
            var eroded = Morph(mask, w, h, radius, true);
            var opened = Morph(eroded, w, h, radius, false);
            Array.Copy(opened, mask, mask.Length);
        }

        // A square erosion (every pixel in the window must be set) or dilation (any pixel in the window is set), in two passes.
        private static bool[] Morph(bool[] source, int w, int h, int radius, bool erode)
        {
            var horizontal = new bool[source.Length];
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var keep = erode;
                    for (var k = -radius; k <= radius; k++)
                    {
                        var nx = x + k;
                        // Outside the picture counts as background, so the outer edge is left alone.
                        var value = nx < 0 || nx >= w || source[y * w + nx];
                        if (erode ? !value : value)
                        {
                            keep = !erode;
                            break;
                        }
                    }

                    horizontal[y * w + x] = keep;
                }
            }

            var result = new bool[source.Length];
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var keep = erode;
                    for (var k = -radius; k <= radius; k++)
                    {
                        var ny = y + k;
                        var value = ny < 0 || ny >= h || horizontal[ny * w + x];
                        if (erode ? !value : value)
                        {
                            keep = !erode;
                            break;
                        }
                    }

                    result[y * w + x] = keep;
                }
            }

            return result;
        }

        private static Color32[] RemoveBackground(Color32[] src, int w, int h, Background mode, bool fillHoles, int fillBites = 0)
        {
            var bg = new bool[w * h];
            var stack = new Stack<int>();
            for (var x = 0; x < w; x++)
            {
                Seed(src, bg, stack, x, 0, w, mode, false);
                Seed(src, bg, stack, x, h - 1, w, mode, false);
            }

            for (var y = 0; y < h; y++)
            {
                Seed(src, bg, stack, 0, y, w, mode, false);
                Seed(src, bg, stack, w - 1, y, w, mode, false);
            }

            while (stack.Count > 0)
            {
                var i = stack.Pop();
                var x = i % w;
                var y = i / w;
                if (x > 0) Seed(src, bg, stack, x - 1, y, w, mode, true);
                if (x < w - 1) Seed(src, bg, stack, x + 1, y, w, mode, true);
                if (y > 0) Seed(src, bg, stack, x, y - 1, w, mode, true);
                if (y < h - 1) Seed(src, bg, stack, x, y + 1, w, mode, true);
            }

            // Distance of every kept pixel to the removed area, used to soften and clean the edge.
            if (fillHoles)
            {
                RemoveEnclosedWhite(src, bg, w, h);
            }

            if (fillBites > 0)
            {
                FillBitesInMask(bg, w, h, fillBites);
            }

            // The pale blended pixels around the art are wider in bigger pictures, so the cleaned band scales with size.
            var band = Math.Max(3, (int)Math.Round(Math.Max(w, h) / 340.0));
            var dist = new int[w * h];
            var queue = new Queue<int>();
            for (var i = 0; i < dist.Length; i++)
            {
                if (bg[i])
                {
                    queue.Enqueue(i);
                }
                else
                {
                    dist[i] = int.MaxValue;
                }
            }

            while (queue.Count > 0)
            {
                var i = queue.Dequeue();
                if (dist[i] >= band)
                {
                    continue;
                }

                var x = i % w;
                var y = i / w;
                for (var k = 0; k < 4; k++)
                {
                    var nx = x + (k == 0 ? -1 : k == 1 ? 1 : 0);
                    var ny = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                    {
                        continue;
                    }

                    var ni = ny * w + nx;
                    if (dist[ni] == int.MaxValue)
                    {
                        dist[ni] = dist[i] + 1;
                        queue.Enqueue(ni);
                    }
                }
            }

            var result = new Color32[w * h];
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var i = y * w + x;
                    var d = dist[i];
                    if (d == 0)
                    {
                        result[i] = new Color32(0, 0, 0, 0);
                    }
                    else if (d >= band)
                    {
                        result[i] = src[i];
                    }
                    else
                    {
                        // Edge pixels take the colour of the art next to them and fade out smoothly, so no white or green fringe is left.
                        var inner = InnerColor(src, dist, w, h, x, y, band);
                        var fade = Mathf.SmoothStep(0f, 1f, (d - 1) / (float)(band - 1));
                        result[i] = new Color32(inner.r, inner.g, inner.b, (byte)Math.Round(fade * 255f));
                    }
                }
            }

            return result;
        }

        // Large areas of pure white that the outside flood could not reach (the gap in a padlock shackle).
        private static void RemoveEnclosedWhite(Color32[] src, bool[] bg, int w, int h)
        {
            var minArea = Math.Max(3000, w * h / 150);
            var seen = new bool[w * h];
            var stack = new Stack<int>();
            var component = new List<int>();
            for (var start = 0; start < src.Length; start++)
            {
                if (bg[start] || seen[start] || !IsPureWhite(src[start]))
                {
                    continue;
                }

                component.Clear();
                stack.Push(start);
                seen[start] = true;
                while (stack.Count > 0)
                {
                    var i = stack.Pop();
                    component.Add(i);
                    var x = i % w;
                    var y = i / w;
                    for (var k = 0; k < 4; k++)
                    {
                        var nx = x + (k == 0 ? -1 : k == 1 ? 1 : 0);
                        var ny = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                        {
                            continue;
                        }

                        var ni = ny * w + nx;
                        if (!bg[ni] && !seen[ni] && IsPureWhite(src[ni]))
                        {
                            seen[ni] = true;
                            stack.Push(ni);
                        }
                    }
                }

                if (component.Count >= minArea)
                {
                    foreach (var i in component)
                    {
                        bg[i] = true;
                    }
                }
            }
        }

        private static bool IsPureWhite(Color32 c)
        {
            return Math.Min(c.r, Math.Min(c.g, c.b)) >= 250 && Math.Max(c.r, Math.Max(c.g, c.b)) - Math.Min(c.r, Math.Min(c.g, c.b)) <= 5;
        }

        private static void Seed(Color32[] src, bool[] bg, Stack<int> stack, int x, int y, int w, Background mode, bool expanding)
        {
            var i = y * w + x;
            if (!bg[i] && IsBackground(src[i], mode, expanding))
            {
                bg[i] = true;
                stack.Push(i);
            }
        }

        private static Color32 InnerColor(Color32[] src, int[] dist, int w, int h, int x, int y, int band)
        {
            for (var r = 1; r <= band * 2 + 2; r++)
            {
                var sr = 0;
                var sg = 0;
                var sb = 0;
                var n = 0;
                for (var dy = -r; dy <= r; dy++)
                {
                    for (var dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r)
                        {
                            continue;
                        }

                        var nx = x + dx;
                        var ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                        {
                            continue;
                        }

                        var ni = ny * w + nx;
                        if (dist[ni] >= band)
                        {
                            sr += src[ni].r;
                            sg += src[ni].g;
                            sb += src[ni].b;
                            n++;
                        }
                    }
                }

                if (n > 0)
                {
                    return new Color32((byte)(sr / n), (byte)(sg / n), (byte)(sb / n), 255);
                }
            }

            return src[y * w + x];
        }

        private static Color32[] Crop(Color32[] src, ref int w, ref int h, int pad)
        {
            var minX = w;
            var minY = h;
            var maxX = -1;
            var maxY = -1;
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    if (src[y * w + x].a > 16)
                    {
                        minX = Math.Min(minX, x);
                        maxX = Math.Max(maxX, x);
                        minY = Math.Min(minY, y);
                        maxY = Math.Max(maxY, y);
                    }
                }
            }

            if (maxX < 0)
            {
                return src;
            }

            minX = Math.Max(0, minX - pad);
            minY = Math.Max(0, minY - pad);
            maxX = Math.Min(w - 1, maxX + pad);
            maxY = Math.Min(h - 1, maxY + pad);
            var nw = maxX - minX + 1;
            var nh = maxY - minY + 1;
            var result = new Color32[nw * nh];
            for (var y = 0; y < nh; y++)
            {
                Array.Copy(src, (minY + y) * w + minX, result, y * nw, nw);
            }

            w = nw;
            h = nh;
            return result;
        }

        private static Color32[] Downscale(Color32[] src, ref int w, ref int h, int maxSize)
        {
            var largest = Math.Max(w, h);
            if (largest <= maxSize)
            {
                return src;
            }

            var scale = maxSize / (double)largest;
            var nw = Math.Max(1, (int)Math.Round(w * scale));
            var nh = Math.Max(1, (int)Math.Round(h * scale));
            var result = new Color32[nw * nh];
            var step = 1.0 / scale;
            for (var dy = 0; dy < nh; dy++)
            {
                var y0 = dy * step;
                var y1 = y0 + step;
                for (var dx = 0; dx < nw; dx++)
                {
                    var x0 = dx * step;
                    var x1 = x0 + step;
                    double r = 0, g = 0, b = 0, a = 0, total = 0;
                    for (var sy = (int)Math.Floor(y0); sy < Math.Ceiling(y1) && sy < h; sy++)
                    {
                        var wy = Math.Min(sy + 1, y1) - Math.Max(sy, y0);
                        if (wy <= 0) continue;
                        for (var sx = (int)Math.Floor(x0); sx < Math.Ceiling(x1) && sx < w; sx++)
                        {
                            var wx = Math.Min(sx + 1, x1) - Math.Max(sx, x0);
                            if (wx <= 0) continue;
                            var weight = wx * wy;
                            var c = src[sy * w + sx];
                            var ca = c.a / 255.0;
                            r += c.r * ca * weight;
                            g += c.g * ca * weight;
                            b += c.b * ca * weight;
                            a += ca * weight;
                            total += weight;
                        }
                    }

                    if (total <= 0 || a <= 0)
                    {
                        continue;
                    }

                    result[dy * nw + dx] = new Color32((byte)Math.Round(r / a), (byte)Math.Round(g / a), (byte)Math.Round(b / a), (byte)Math.Round(a / total * 255.0));
                }
            }

            w = nw;
            h = nh;
            return result;
        }

        private static void ApplyImportSettings(string assetPath, Spec spec)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            // Mip maps keep the edges smooth when a picture is shown much smaller than its size.
            importer.mipmapEnabled = true;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.isReadable = false;
            importer.maxTextureSize = 2048;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
            if (spec.SliceFraction > 0f)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                var border = texture != null ? Mathf.Round(Mathf.Min(texture.width, texture.height) * spec.SliceFraction) : 0f;
                var bottom = spec.BottomFraction > 0f && texture != null ? Mathf.Round(texture.height * spec.BottomFraction) : border;
                var top = spec.TopFraction > 0f && texture != null ? Mathf.Round(texture.height * spec.TopFraction) : border;
                importer.spriteBorder = new Vector4(border, bottom, border, top);
            }
            else
            {
                importer.spriteBorder = Vector4.zero;
            }

            importer.SaveAndReimport();
        }
    }
}
