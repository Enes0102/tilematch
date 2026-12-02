using System;
using Game.Core;
using UnityEngine;

namespace Game.UI
{
    public sealed class ShapeCanvas
    {
        private readonly int size;
        private readonly float[] alpha;

        public ShapeCanvas(int size)
        {
            this.size = size;
            alpha = new float[size * size];
        }

        private Vector2 ToPixel(Vector2 unit)
        {
            return unit * size;
        }

        private void Splat(Func<Vector2, float> distance)
        {
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = distance(new Vector2(x + 0.5f, y + 0.5f));
                    var a = Mathf.Clamp01(0.5f - d);
                    var index = y * size + x;
                    if (a > alpha[index])
                    {
                        alpha[index] = a;
                    }
                }
            }
        }

        public void Circle(Vector2 center, float radius)
        {
            var c = ToPixel(center);
            var r = radius * size;
            Splat(p => Vector2.Distance(p, c) - r);
        }

        public void Segment(Vector2 a, Vector2 b, float width)
        {
            var pa = ToPixel(a);
            var pb = ToPixel(b);
            var half = width * size * 0.5f;
            Splat(p => SegmentDistance(p, pa, pb) - half);
        }

        public void Arc(Vector2 center, float radius, float startDegrees, float endDegrees, float width)
        {
            var c = ToPixel(center);
            var r = radius * size;
            var half = width * size * 0.5f;
            var start = startDegrees;
            var span = Mathf.Repeat(endDegrees - startDegrees, 360f);
            if (span < 0.001f)
            {
                span = 360f;
            }

            var e0 = c + new Vector2(Mathf.Cos(start * Mathf.Deg2Rad), Mathf.Sin(start * Mathf.Deg2Rad)) * r;
            var e1 = c + new Vector2(Mathf.Cos((start + span) * Mathf.Deg2Rad), Mathf.Sin((start + span) * Mathf.Deg2Rad)) * r;
            Splat(p =>
            {
                var v = p - c;
                var ang = Mathf.Repeat(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - start, 360f);
                if (ang <= span)
                {
                    return Mathf.Abs(v.magnitude - r) - half;
                }

                return Mathf.Min(Vector2.Distance(p, e0), Vector2.Distance(p, e1)) - half;
            });
        }

        public void Polygon(Vector2[] points, float rounding = 0f)
        {
            var pts = new Vector2[points.Length];
            for (var i = 0; i < points.Length; i++)
            {
                pts[i] = ToPixel(points[i]);
            }

            var round = rounding * size;
            Splat(p => PolygonDistance(p, pts) - round);
        }

        public Sprite Bake()
        {
            var pixels = new Color32[size * size];
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha[i] * 255f));
            }

            var texture = SpriteFactory.MakeTexture(size, size, pixels);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }

        private static float PolygonDistance(Vector2 p, Vector2[] pts)
        {
            var min = float.MaxValue;
            var inside = false;
            for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            {
                min = Mathf.Min(min, SegmentDistance(p, pts[i], pts[j]));
                if ((pts[i].y > p.y) != (pts[j].y > p.y) &&
                    p.x < (pts[j].x - pts[i].x) * (p.y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                {
                    inside = !inside;
                }
            }

            return inside ? -min : min;
        }
    }
}
