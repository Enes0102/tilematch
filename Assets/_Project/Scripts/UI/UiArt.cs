using System.Collections.Generic;
using UnityEngine;

namespace Game.UI
{
    /// <summary>Access to the artist-made sprites in Resources/UiArt. Returns null when a file has not been delivered yet.</summary>
    public static class UiArt
    {
        private const string Folder = "UiArt/";

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly HashSet<Sprite> Known = new HashSet<Sprite>();

        public static Sprite Get(string name)
        {
            if (Cache.TryGetValue(name, out var cached))
            {
                return cached;
            }

            var sprite = Resources.Load<Sprite>(Folder + name);
            Cache[name] = sprite;
            if (sprite != null)
            {
                Known.Add(sprite);
            }

            return sprite;
        }

        public static bool IsArt(Sprite sprite)
        {
            return sprite != null && Known.Contains(sprite);
        }

        /// <summary>Picks the button art whose colour is closest to the requested body colour.</summary>
        public static string ColorName(Color color)
        {
            var names = new[] { "orange", "green", "blue", "red", "purple", "gray" };
            var colors = new[] { Palette.Orange, Palette.MintDark, Palette.Blue, Palette.Red, Palette.Purple, Palette.Gray };
            var best = 0;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < names.Length; i++)
            {
                var d = (color.r - colors[i].r) * (color.r - colors[i].r)
                    + (color.g - colors[i].g) * (color.g - colors[i].g)
                    + (color.b - colors[i].b) * (color.b - colors[i].b);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }

            return names[best];
        }
    }
}
