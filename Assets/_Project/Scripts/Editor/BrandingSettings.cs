using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Makes the game look like its own product: no Unity start-up screen, the artist's app icon everywhere
    /// (Android's adaptive icon needs a background and a foreground layer, made here from the same icon).
    /// </summary>
    public static class BrandingSettings
    {
        private const string IconSource = "Assets/_Project/Resources/UiArt/app_icon.png";
        private const string BrandingFolder = "Assets/_Project/Art/Branding";
        private const int LayerSize = 432;

        public static void ApplySplash()
        {
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            Debug.Log("Branding: Unity acilis ekrani kapali (show=" + PlayerSettings.SplashScreen.show + ").");
        }

        public static void ApplyAndroidIcons()
        {
            var root = Directory.GetParent(Application.dataPath).FullName;
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!source.LoadImage(File.ReadAllBytes(Path.Combine(root, IconSource))))
            {
                Debug.LogWarning("Branding: app_icon okunamadi.");
                return;
            }

            Directory.CreateDirectory(Path.Combine(root, BrandingFolder));
            var foregroundPath = BrandingFolder + "/android_icon_foreground.png";
            var backgroundPath = BrandingFolder + "/android_icon_background.png";

            // Foreground: the whole icon, shrunk into the middle two thirds so no launcher mask can cut it.
            var foreground = new Texture2D(LayerSize, LayerSize, TextureFormat.RGBA32, false);
            var clear = new Color32[LayerSize * LayerSize];
            foreground.SetPixels32(clear);
            const float inner = 2f / 3f;
            var margin = (int)(LayerSize * (1f - inner) * 0.5f);
            var innerSize = LayerSize - margin * 2;
            for (var y = 0; y < innerSize; y++)
            {
                for (var x = 0; x < innerSize; x++)
                {
                    foreground.SetPixel(margin + x, margin + y, source.GetPixelBilinear((x + 0.5f) / innerSize, (y + 0.5f) / innerSize));
                }
            }

            foreground.Apply();
            File.WriteAllBytes(Path.Combine(root, foregroundPath), foreground.EncodeToPNG());

            // Background: a smooth blend of the icon's own four corner colours.
            var bl = source.GetPixelBilinear(0.02f, 0.02f);
            var br = source.GetPixelBilinear(0.98f, 0.02f);
            var tl = source.GetPixelBilinear(0.02f, 0.98f);
            var tr = source.GetPixelBilinear(0.98f, 0.98f);
            var background = new Texture2D(LayerSize, LayerSize, TextureFormat.RGBA32, false);
            for (var y = 0; y < LayerSize; y++)
            {
                for (var x = 0; x < LayerSize; x++)
                {
                    var u = x / (float)(LayerSize - 1);
                    var v = y / (float)(LayerSize - 1);
                    var color = Color.Lerp(Color.Lerp(bl, br, u), Color.Lerp(tl, tr, u), v);
                    color.a = 1f;
                    background.SetPixel(x, y, color);
                }
            }

            background.Apply();
            File.WriteAllBytes(Path.Combine(root, backgroundPath), background.EncodeToPNG());

            Object.DestroyImmediate(foreground);
            Object.DestroyImmediate(background);
            Object.DestroyImmediate(source);
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(foregroundPath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(backgroundPath, ImportAssetOptions.ForceSynchronousImport);

            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(foregroundPath);
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(backgroundPath);
            if (fg == null || bg == null)
            {
                Debug.LogWarning("Branding: ikon katmanlari yuklenemedi.");
                return;
            }

            var android = NamedBuildTarget.Android;
            var adaptive = PlayerSettings.GetPlatformIcons(android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            foreach (var icon in adaptive)
            {
                icon.SetTextures(bg, fg);
            }

            PlayerSettings.SetPlatformIcons(android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, adaptive);

            Debug.Log("Branding: Android uyarlanabilir ikonu ayarlandi (" + adaptive.Length + " boyut).");
        }
    }
}
