using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Keeps the browser build small: the interface art is drawn at 512 px or more but only ever shows at 40-300 px on a
    /// phone, so the WebGL build gets a lower maximum size for each picture. Other platforms (the Windows exe) keep the full
    /// size because only the "WebGL" override is set.
    /// </summary>
    public static class WebGlTextureLimits
    {
        private const string Folder = "Assets/_Project/Resources/UiArt";

        // Longest side, in pixels, the WebGL build keeps. Pictures not listed keep their size.
        private static readonly Dictionary<string, int> Limits = new Dictionary<string, int>
        {
            { "bg_menu", 512 }, { "bg_game", 512 },
            { "app_icon", 256 },
            { "round_red", 256 }, { "round_gray", 256 }, { "round_purple", 256 }, { "round_blue", 256 }, { "round_orange", 256 }, { "round_green", 256 },
            { "star", 256 }, { "star_empty", 256 }, { "star_plate", 256 },
            { "badge_red", 128 }, { "badge_dark", 128 }, { "skull", 128 }, { "lock", 128 },
            { "dock", 512 }, { "tray_frame", 512 },
            { "sparkle", 128 },
            { "icon_shuffle", 128 }, { "icon_retry", 128 }, { "icon_pause", 128 }, { "icon_undo", 128 }, { "icon_play", 128 },
            { "icon_wand", 128 }, { "icon_sound_off", 128 }, { "icon_sound_on", 128 }
        };

        public static void Apply()
        {
            var changed = 0;
            foreach (var pair in Limits)
            {
                var path = Folder + "/" + pair.Key + ".png";
                if (!File.Exists(path))
                {
                    continue;
                }

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                var current = importer.GetPlatformTextureSettings("WebGL");
                if (current.overridden && current.maxTextureSize == pair.Value)
                {
                    continue;
                }

                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = "WebGL",
                    overridden = true,
                    maxTextureSize = pair.Value,
                    format = TextureImporterFormat.RGBA32,
                    textureCompression = TextureImporterCompression.Uncompressed,
                    resizeAlgorithm = TextureResizeAlgorithm.Mitchell
                });
                importer.SaveAndReimport();
                changed++;
            }

            Debug.Log("WebGlTextureLimits: " + changed + " gorsel kucultuldu.");
        }
    }
}
