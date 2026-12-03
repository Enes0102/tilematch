using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>Loads the sprites of the special tile kinds (question mark, ice) from Resources/MechanicArt.</summary>
    public static class MechanicArt
    {
        public const string HiddenFace = "hidden_face";
        public const string IceOverlay = "ice_overlay";

        private const string Folder = "MechanicArt/";
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            if (Cache.TryGetValue(name, out var cached))
            {
                return cached;
            }

            var sprite = Resources.Load<Sprite>(Folder + name);
            Cache[name] = sprite;
            return sprite;
        }
    }
}
