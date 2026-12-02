using UnityEngine;

namespace Game.Core
{
    public static class SpriteColor
    {
        private const int Size = 16;

        public static Color Average(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null)
            {
                return new Color(1f, 0.8f, 0.3f, 1f);
            }

            var rt = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            Graphics.Blit(sprite.texture, rt);
            RenderTexture.active = rt;
            var read = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0f, 0f, Size, Size), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);

            var pixels = read.GetPixels();
            Object.Destroy(read);
            var sum = Vector3.zero;
            var weight = 0f;
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                if (p.a < 0.2f)
                {
                    continue;
                }

                sum += new Vector3(p.r, p.g, p.b) * p.a;
                weight += p.a;
            }

            if (weight <= 0f)
            {
                return new Color(1f, 0.8f, 0.3f, 1f);
            }

            var color = new Color(sum.x / weight, sum.y / weight, sum.z / weight, 1f);
            Color.RGBToHSV(color, out var h, out var s, out var v);
            return Color.HSVToRGB(h, Mathf.Clamp01(s * 1.25f + 0.1f), Mathf.Max(v, 0.8f));
        }
    }
}
