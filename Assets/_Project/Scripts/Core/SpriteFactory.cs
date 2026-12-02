using UnityEngine;

namespace Game.Core
{
    public static class SpriteFactory
    {
        public const int SlicedSize = 64;
        public const int SlicedBorder = 26;
        public const float BlobCoreRatio = 0.75f;

        /// <summary>shade 0 = flat, 1 = lit from the top (raised), 2 = darker at the top (pressed in).</summary>
        public static Sprite CreateSlicedRoundedRect(float cornerWorld, int shade = 0)
        {
            var size = SlicedSize;
            var pixels = new Color32[size * size];
            var half = size * 0.5f;
            var radius = SlicedBorder - 2f;
            for (var y = 0; y < size; y++)
            {
                var v = (float)y / (size - 1);
                var level = shade == 1 ? Mathf.Lerp(0.74f, 1f, Mathf.SmoothStep(0f, 1f, v))
                    : shade == 2 ? Mathf.Lerp(1f, 0.66f, Mathf.SmoothStep(0f, 1f, v))
                    : 1f;
                var c = (byte)Mathf.RoundToInt(level * 255f);
                for (var x = 0; x < size; x++)
                {
                    var d = RoundedBoxDistance(x + 0.5f - half, y + 0.5f - half, half, half, radius);
                    var a = Mathf.Clamp01(0.5f - d);
                    pixels[y * size + x] = new Color32(c, c, c, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            var texture = MakeTexture(size, size, pixels);
            var ppu = SlicedBorder / Mathf.Max(0.01f, cornerWorld);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), ppu, 0u, SpriteMeshType.FullRect, new Vector4(SlicedBorder, SlicedBorder, SlicedBorder, SlicedBorder));
        }

        public static Sprite CreateSoftBlob()
        {
            var size = 64;
            var pixels = new Color32[size * size];
            var half = size * 0.5f;
            var core = half * BlobCoreRatio;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = RoundedBoxDistance(x + 0.5f - half, y + 0.5f - half, core, core, 14f);
                    var a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-8f, 8f, d));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            var texture = MakeTexture(size, size, pixels);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size, 0u, SpriteMeshType.FullRect);
        }

        public static void Release(Sprite sprite)
        {
            if (sprite == null)
            {
                return;
            }

            var texture = sprite.texture;
            Object.Destroy(sprite);
            if (texture != null)
            {
                Object.Destroy(texture);
            }
        }

        public static Texture2D MakeTexture(int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static float RoundedBoxDistance(float px, float py, float halfX, float halfY, float radius)
        {
            var qx = Mathf.Abs(px) - (halfX - radius);
            var qy = Mathf.Abs(py) - (halfY - radius);
            var outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }
    }
}
