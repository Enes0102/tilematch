using Game.Core;
using UnityEngine;

namespace Game.UI
{
    public static class UiSprites
    {
        private const int RectSize = 128;
        private const int RectRadius = 44;
        private const int RectBorder = 48;

        private static Sprite round;
        private static Sprite roundGradient;
        private static Sprite gloss;
        private static Sprite softShadow;
        private static Sprite circle;
        private static Sprite softCircle;
        private static Sprite star;
        private static Sprite vignette;
        private static Sprite capsule;
        private static Sprite confetti;
        private static Sprite pause;
        private static Sprite soundOn;
        private static Sprite soundOff;
        private static Sprite undo;
        private static Sprite shuffle;
        private static Sprite wand;
        private static Sprite retry;
        private static Sprite play;
        private static Sprite skull;
        private static Sprite skullDetails;
        private static Sprite sparkle;
        private static Sprite lockIcon;
        private static Sprite lockShackle;
        private static Sprite lockBody;
        private static Sprite lockKeyhole;
        private static Sprite lockShine;
        private static Sprite skullShade;
        private static Sprite skullShine;
        private static Sprite streak;
        private static Sprite rays;

        public static Sprite Round => round != null ? round : round = BuildRect(0, RectRadius);
        public static Sprite RoundGradient => roundGradient != null ? roundGradient : roundGradient = BuildRect(1, RectRadius);
        public static Sprite Gloss => gloss != null ? gloss : gloss = BuildRect(2, RectRadius);
        public static Sprite SoftShadow => softShadow != null ? softShadow : softShadow = BuildRect(3, 40);
        public static Sprite Circle => circle != null ? circle : circle = BuildCircle(false);
        public static Sprite SoftCircle => softCircle != null ? softCircle : softCircle = BuildCircle(true);
        public static Sprite Star => star != null ? star : star = BuildStar();
        public static Sprite Vignette => vignette != null ? vignette : vignette = BuildVignette();

        /// <summary>
        /// A plain white capsule (round ends of half the height), 9-sliced so that only the middle stretches. Used with
        /// <see cref="UiKit.SlicedArt"/> it gives a bar back that fits a capsule-shaped frame exactly, whatever its height.
        /// </summary>
        public static Sprite Capsule => capsule != null ? capsule : capsule = BuildCapsule();
        public static Sprite Confetti => confetti != null ? confetti : confetti = BuildConfetti();
        public static Sprite Pause => pause != null ? pause : pause = UiArt.Get("icon_pause") ?? BuildPause();
        public static Sprite SoundOn => soundOn != null ? soundOn : soundOn = UiArt.Get("icon_sound_on") ?? BuildSpeaker(true);
        public static Sprite SoundOff => soundOff != null ? soundOff : soundOff = UiArt.Get("icon_sound_off") ?? BuildSpeaker(false);
        public static Sprite Undo => undo != null ? undo : undo = UiArt.Get("icon_undo") ?? BuildCurvedArrow(40f, 300f);
        public static Sprite Retry => retry != null ? retry : retry = UiArt.Get("icon_retry") ?? BuildCurvedArrow(60f, 350f);
        public static Sprite Shuffle => shuffle != null ? shuffle : shuffle = UiArt.Get("icon_shuffle") ?? BuildShuffle();
        public static Sprite Wand => wand != null ? wand : wand = UiArt.Get("icon_wand") ?? BuildWand();
        public static Sprite Play => play != null ? play : play = UiArt.Get("icon_play") ?? BuildPlay();
        public static Sprite Sparkle4 => sparkle != null ? sparkle : sparkle = UiArt.Get("sparkle") ?? BuildSparkle();
        public static Sprite Lock => lockIcon != null ? lockIcon : lockIcon = BuildLock();
        public static Sprite LockShackle => lockShackle != null ? lockShackle : lockShackle = BuildLockShackle();
        public static Sprite LockBody => lockBody != null ? lockBody : lockBody = BuildLockBody();
        public static Sprite LockKeyhole => lockKeyhole != null ? lockKeyhole : lockKeyhole = BuildLockKeyhole();
        public static Sprite LockShine => lockShine != null ? lockShine : lockShine = BuildLockShine();
        public static Sprite SkullShade => skullShade != null ? skullShade : skullShade = BuildSkullShade();
        public static Sprite SkullShine => skullShine != null ? skullShine : skullShine = BuildSkullShine();
        public static Sprite Streak => streak != null ? streak : streak = BuildStreak();
        public static Sprite Rays => rays != null ? rays : rays = BuildRays();
        public static Sprite Skull => skull != null ? skull : skull = BuildSkull();
        public static Sprite SkullDetails => skullDetails != null ? skullDetails : skullDetails = BuildSkullDetails();

        private static Sprite BuildRect(int mode, int radius)
        {
            var size = RectSize;
            var pixels = new Color32[size * size];
            var half = size * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    var qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    var outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                    var d = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    var v = (float)y / (size - 1);
                    var shade = 1f;
                    float alpha;
                    if (mode == 3)
                    {
                        alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-26f, 4f, d));
                        alpha *= alpha;
                    }
                    else
                    {
                        alpha = Mathf.Clamp01(0.5f - d);
                    }

                    if (mode == 1)
                    {
                        shade = Mathf.Lerp(0.8f, 1f, Mathf.SmoothStep(0f, 1f, v));
                    }
                    else if (mode == 2)
                    {
                        alpha *= 0.34f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.97f, v));
                    }

                    var c = (byte)Mathf.RoundToInt(shade * 255f);
                    pixels[y * size + x] = new Color32(c, c, c, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            var texture = SpriteFactory.MakeTexture(size, size, pixels);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(RectBorder, RectBorder, RectBorder, RectBorder));
        }

        private static Sprite BuildCircle(bool soft)
        {
            var size = 128;
            var pixels = new Color32[size * size];
            var half = size * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dist = Mathf.Sqrt((x + 0.5f - half) * (x + 0.5f - half) + (y + 0.5f - half) * (y + 0.5f - half));
                    float a;
                    if (soft)
                    {
                        var k = 1f - Mathf.Clamp01(dist / half);
                        a = k * k * (3f - 2f * k);
                    }
                    else
                    {
                        a = Mathf.Clamp01(half - dist);
                    }

                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            var texture = SpriteFactory.MakeTexture(size, size, pixels);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
        }

        private static Sprite BuildStar()
        {
            var shape = new ShapeCanvas(128);
            var points = new Vector2[10];
            var outer = 0.35f;
            var inner = 0.2f;
            for (var i = 0; i < 10; i++)
            {
                var r = i % 2 == 0 ? outer : inner;
                var a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                points[i] = new Vector2(0.5f + Mathf.Cos(a) * r, 0.48f + Mathf.Sin(a) * r);
            }

            shape.Polygon(points, 0.09f);
            return shape.Bake();
        }

        // How far the combo glow reaches in from the screen edge (0.14 = about 7% of the screen width). Only a thin rim.
        private const float EdgeThickness = 0.14f;

        private static Sprite BuildCapsule()
        {
            const int h = 64;
            const int w = 192;
            const float r = h * 0.5f;
            var pixels = new Color32[w * h];
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var px = x + 0.5f;
                    var nearest = Mathf.Clamp(px, r, w - r);
                    var d = Vector2.Distance(new Vector2(px, y + 0.5f), new Vector2(nearest, r));
                    var a = Mathf.Clamp01(r - d + 0.5f);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            var texture = SpriteFactory.MakeTexture(w, h, pixels);
            var border = new Vector4(r, r - 1f, r, r - 1f);
            return Sprite.Create(texture, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, border);
        }

        private static Sprite BuildVignette()
        {
            var w = 64;
            var h = 128;
            var pixels = new Color32[w * h];
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    // Distance from the nearest screen edge, in units of half the screen width, so the glow is the same
                    // thickness on all four sides (the sprite is stretched over a screen about 2.1 times taller than wide).
                    var dx = 1f - Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                    var dy = 1f - Mathf.Abs((y + 0.5f) / h * 2f - 1f);
                    var m = Mathf.Min(dx, dy * 2.1f);
                    var a = 1f - Mathf.SmoothStep(0f, EdgeThickness, m);
                    a = a * a;
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            var texture = SpriteFactory.MakeTexture(w, h, pixels);
            return Sprite.Create(texture, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
        }

        private static Sprite BuildConfetti()
        {
            var shape = new ShapeCanvas(32);
            shape.Segment(new Vector2(0.2f, 0.5f), new Vector2(0.8f, 0.5f), 0.55f);
            return shape.Bake();
        }

        private static Sprite BuildPause()
        {
            var shape = new ShapeCanvas(128);
            shape.Segment(new Vector2(0.36f, 0.28f), new Vector2(0.36f, 0.72f), 0.17f);
            shape.Segment(new Vector2(0.64f, 0.28f), new Vector2(0.64f, 0.72f), 0.17f);
            return shape.Bake();
        }

        private static Sprite BuildPlay()
        {
            var shape = new ShapeCanvas(128);
            shape.Polygon(new[] { new Vector2(0.34f, 0.26f), new Vector2(0.34f, 0.74f), new Vector2(0.76f, 0.5f) }, 0.05f);
            return shape.Bake();
        }

        private static Sprite BuildSparkle()
        {
            var shape = new ShapeCanvas(64);
            shape.Polygon(new[]
            {
                new Vector2(0.5f, 0.97f), new Vector2(0.58f, 0.58f), new Vector2(0.97f, 0.5f), new Vector2(0.58f, 0.42f),
                new Vector2(0.5f, 0.03f), new Vector2(0.42f, 0.42f), new Vector2(0.03f, 0.5f), new Vector2(0.42f, 0.58f)
            }, 0.01f);
            return shape.Bake();
        }

        private const int IconResolution = 256;

        private static Vector2[] Ellipse(float cx, float cy, float rx, float ry, float rotationDegrees = 0f, int steps = 48)
        {
            var points = new Vector2[steps];
            var rot = rotationDegrees * Mathf.Deg2Rad;
            var cos = Mathf.Cos(rot);
            var sin = Mathf.Sin(rot);
            for (var i = 0; i < steps; i++)
            {
                var a = i * Mathf.PI * 2f / steps;
                var x = Mathf.Cos(a) * rx;
                var y = Mathf.Sin(a) * ry;
                points[i] = new Vector2(cx + x * cos - y * sin, cy + x * sin + y * cos);
            }

            return points;
        }

        private static Vector2[] Box(float x0, float y0, float x1, float y1)
        {
            return new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) };
        }

        private static void LockShackleShape(ShapeCanvas shape)
        {
            shape.Arc(new Vector2(0.5f, 0.6f), 0.2f, 0f, 180f, 0.11f);
            shape.Segment(new Vector2(0.3f, 0.6f), new Vector2(0.3f, 0.46f), 0.11f);
            shape.Segment(new Vector2(0.7f, 0.6f), new Vector2(0.7f, 0.46f), 0.11f);
        }

        private static void LockBodyShape(ShapeCanvas shape)
        {
            shape.Polygon(Box(0.285f, 0.165f, 0.715f, 0.4f), 0.085f);
        }

        // Whole padlock, used to draw the outline behind the coloured layers.
        private static Sprite BuildLock()
        {
            var shape = new ShapeCanvas(IconResolution);
            LockShackleShape(shape);
            LockBodyShape(shape);
            return shape.Bake();
        }

        private static Sprite BuildLockShackle()
        {
            var shape = new ShapeCanvas(IconResolution);
            LockShackleShape(shape);
            return shape.Bake();
        }

        private static Sprite BuildLockBody()
        {
            var shape = new ShapeCanvas(IconResolution);
            LockBodyShape(shape);
            return shape.Bake();
        }

        private static Sprite BuildLockKeyhole()
        {
            var shape = new ShapeCanvas(IconResolution);
            shape.Circle(new Vector2(0.5f, 0.31f), 0.06f);
            shape.Polygon(new[] { new Vector2(0.47f, 0.3f), new Vector2(0.53f, 0.3f), new Vector2(0.55f, 0.15f), new Vector2(0.45f, 0.15f) }, 0.012f);
            return shape.Bake();
        }

        private static Sprite BuildLockShine()
        {
            var shape = new ShapeCanvas(IconResolution);
            shape.Segment(new Vector2(0.255f, 0.17f), new Vector2(0.255f, 0.36f), 0.04f);
            shape.Circle(new Vector2(0.255f, 0.4f), 0.02f);
            return shape.Bake();
        }

        // A soft vertical band that is brightest in the middle, used for the "shine" sweeping over buttons.
        private static Sprite BuildStreak()
        {
            var width = 64;
            var height = 4;
            var pixels = new Color32[width * height];
            for (var x = 0; x < width; x++)
            {
                var u = Mathf.Abs((x + 0.5f) / width * 2f - 1f);
                var a = Mathf.Pow(1f - u, 1.6f);
                for (var y = 0; y < height; y++)
                {
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            var texture = SpriteFactory.MakeTexture(width, height, pixels);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
        }

        // Sunburst: alternating wedges that fade out towards the edge.
        private static Sprite BuildRays()
        {
            var size = 256;
            var pixels = new Color32[size * size];
            var half = size * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = x + 0.5f - half;
                    var dy = y + 0.5f - half;
                    var r = Mathf.Sqrt(dx * dx + dy * dy) / half;
                    var angle = Mathf.Atan2(dy, dx);
                    var wedge = Mathf.Clamp01(Mathf.Sin(angle * 12f) * 3f + 0.5f);
                    var fade = Mathf.Clamp01(1f - r);
                    var a = wedge * fade * fade * Mathf.Clamp01(r * 6f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            var texture = SpriteFactory.MakeTexture(size, size, pixels);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
        }

        private static void SkullSilhouetteShape(ShapeCanvas shape)
        {
            // Rounded cranium, cheekbones tapering into the jaw, and a narrower row of teeth.
            shape.Polygon(Ellipse(0.5f, 0.6f, 0.355f, 0.335f), 0f);
            shape.Polygon(new[]
            {
                new Vector2(0.28f, 0.52f), new Vector2(0.72f, 0.52f), new Vector2(0.69f, 0.36f),
                new Vector2(0.62f, 0.25f), new Vector2(0.38f, 0.25f), new Vector2(0.31f, 0.36f)
            }, 0.05f);
            shape.Polygon(Box(0.385f, 0.15f, 0.615f, 0.22f), 0.055f);
        }

        private static Sprite BuildSkull()
        {
            var shape = new ShapeCanvas(IconResolution);
            SkullSilhouetteShape(shape);
            return shape.Bake();
        }

        // Faint shading on the lower face so the skull reads as a solid shape.
        private static Sprite BuildSkullShade()
        {
            var shape = new ShapeCanvas(IconResolution);
            shape.Polygon(new[]
            {
                new Vector2(0.3f, 0.4f), new Vector2(0.7f, 0.4f), new Vector2(0.69f, 0.36f),
                new Vector2(0.62f, 0.25f), new Vector2(0.38f, 0.25f), new Vector2(0.31f, 0.36f)
            }, 0.04f);
            return shape.Bake();
        }

        private static Sprite BuildSkullShine()
        {
            var shape = new ShapeCanvas(IconResolution);
            shape.Polygon(Ellipse(0.35f, 0.82f, 0.1f, 0.045f, 28f), 0f);
            shape.Circle(new Vector2(0.255f, 0.72f), 0.02f);
            return shape.Bake();
        }

        private static Sprite BuildSkullDetails()
        {
            var shape = new ShapeCanvas(IconResolution);
            // Eye sockets tilt slightly towards the nose.
            shape.Polygon(Ellipse(0.355f, 0.575f, 0.105f, 0.098f, -14f), 0f);
            shape.Polygon(Ellipse(0.645f, 0.575f, 0.105f, 0.098f, 14f), 0f);
            // Nose: an upside-down heart.
            shape.Polygon(new[]
            {
                new Vector2(0.5f, 0.485f), new Vector2(0.445f, 0.385f), new Vector2(0.47f, 0.36f),
                new Vector2(0.5f, 0.385f), new Vector2(0.53f, 0.36f), new Vector2(0.555f, 0.385f)
            }, 0.012f);
            // Gaps between the teeth and the line of the mouth.
            shape.Segment(new Vector2(0.44f, 0.12f), new Vector2(0.44f, 0.25f), 0.024f);
            shape.Segment(new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.25f), 0.024f);
            shape.Segment(new Vector2(0.56f, 0.12f), new Vector2(0.56f, 0.25f), 0.024f);
            shape.Segment(new Vector2(0.4f, 0.255f), new Vector2(0.6f, 0.255f), 0.024f);
            return shape.Bake();
        }

        private static Sprite BuildSpeaker(bool on)
        {
            var shape = new ShapeCanvas(128);
            shape.Polygon(new[]
            {
                new Vector2(0.18f, 0.40f), new Vector2(0.32f, 0.40f), new Vector2(0.50f, 0.24f),
                new Vector2(0.50f, 0.76f), new Vector2(0.32f, 0.60f), new Vector2(0.18f, 0.60f)
            }, 0.02f);
            if (on)
            {
                shape.Arc(new Vector2(0.48f, 0.5f), 0.2f, -42f, 42f, 0.07f);
                shape.Arc(new Vector2(0.48f, 0.5f), 0.31f, -42f, 42f, 0.07f);
            }
            else
            {
                shape.Segment(new Vector2(0.62f, 0.38f), new Vector2(0.84f, 0.62f), 0.08f);
                shape.Segment(new Vector2(0.62f, 0.62f), new Vector2(0.84f, 0.38f), 0.08f);
            }

            return shape.Bake();
        }

        private static void Head(ShapeCanvas shape, Vector2 tip, Vector2 dir, float length, float halfWidth)
        {
            var d = dir.normalized;
            var n = new Vector2(-d.y, d.x);
            var back = tip - d * length;
            shape.Polygon(new[] { tip, back + n * halfWidth, back - n * halfWidth }, 0.02f);
        }

        private static Sprite BuildCurvedArrow(float startDeg, float endDeg)
        {
            var shape = new ShapeCanvas(128);
            var c = new Vector2(0.5f, 0.5f);
            var r = 0.27f;
            shape.Arc(c, r, startDeg, endDeg, 0.11f);
            var a = endDeg * Mathf.Deg2Rad;
            var end = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            var tangent = new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
            Head(shape, end + tangent * 0.15f, tangent, 0.2f, 0.14f);
            return shape.Bake();
        }

        private static Sprite BuildShuffle()
        {
            var shape = new ShapeCanvas(128);
            shape.Segment(new Vector2(0.18f, 0.28f), new Vector2(0.66f, 0.68f), 0.1f);
            Head(shape, new Vector2(0.84f, 0.76f), new Vector2(1f, 0.66f), 0.2f, 0.14f);
            shape.Segment(new Vector2(0.18f, 0.72f), new Vector2(0.66f, 0.32f), 0.1f);
            Head(shape, new Vector2(0.84f, 0.24f), new Vector2(1f, -0.66f), 0.2f, 0.14f);
            return shape.Bake();
        }

        private static Vector2[] Sparkle(Vector2 c, float r)
        {
            var pts = new Vector2[8];
            for (var i = 0; i < 8; i++)
            {
                var rad = i % 2 == 0 ? r : r * 0.3f;
                var a = Mathf.PI * 0.5f + i * Mathf.PI / 4f;
                pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad;
            }

            return pts;
        }

        private static Sprite BuildWand()
        {
            var shape = new ShapeCanvas(128);
            shape.Segment(new Vector2(0.2f, 0.2f), new Vector2(0.6f, 0.6f), 0.12f);
            shape.Polygon(Sparkle(new Vector2(0.68f, 0.68f), 0.24f), 0.015f);
            shape.Polygon(Sparkle(new Vector2(0.27f, 0.78f), 0.11f), 0.01f);
            shape.Polygon(Sparkle(new Vector2(0.84f, 0.3f), 0.09f), 0.01f);
            return shape.Bake();
        }
    }
}
