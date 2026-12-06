using System.IO;
using Game.Core;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Game.Editor
{
    public static class UiContentBuilder
    {
        private const string FontSourcePath = "Assets/_Project/Fonts/LilitaOne-Regular.ttf";
        private const string FontAssetPath = "Assets/_Project/Fonts/LilitaOne SDF.asset";
        private const string MaterialPath = "Assets/_Project/Fonts/LilitaOne UI Text.mat";
        // The bolder font for titles, ribbons and the main menu buttons.
        private const string TitleFontSourcePath = "Assets/_Project/Fonts/LuckiestGuy-Regular.ttf";
        private const string TitleFontAssetPath = "Assets/_Project/Fonts/LuckiestGuy SDF.asset";
        private const string TitleMaterialPath = "Assets/_Project/Fonts/LuckiestGuy UI Text.mat";
        private const string ConfigPath = "Assets/_Project/Levels/GameConfig.asset";
        private const string EssentialsFolder = "Assets/TextMesh Pro";
        private const string EssentialsPackage = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        [MenuItem("Tools/TileMatch/Import TMP Essentials")]
        public static void ImportTmpEssentials()
        {
            if (AssetDatabase.IsValidFolder(EssentialsFolder))
            {
                Debug.Log("UiContent: TMP Essential Resources zaten mevcut.");
                return;
            }

            var full = Path.GetFullPath(EssentialsPackage);
            if (!File.Exists(full))
            {
                Debug.LogError("UiContent: paket bulunamadi: " + full);
                return;
            }

            AssetDatabase.ImportPackage(full, false);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("UiContent: TMP Essential Resources icin ice aktarma istendi.");
        }

        public static void ImportTmpEssentialsAndExit()
        {
            AssetDatabase.importPackageCompleted += name => EditorApplication.Exit(0);
            AssetDatabase.importPackageFailed += (name, error) => EditorApplication.Exit(1);
            AssetDatabase.importPackageCancelled += name => EditorApplication.Exit(2);
            ImportTmpEssentials();
            if (AssetDatabase.IsValidFolder(EssentialsFolder))
            {
                EditorApplication.Exit(0);
            }
        }

        [MenuItem("Tools/TileMatch/Prepare UI Content")]
        public static bool Prepare()
        {
            if (!AssetDatabase.IsValidFolder(EssentialsFolder))
            {
                ImportTmpEssentials();
                if (!AssetDatabase.IsValidFolder(EssentialsFolder))
                {
                    Debug.LogError("UiContent: TMP Essential Resources henuz yok. Batchmode'u bir kez daha calistir.");
                    return false;
                }
            }

            AudioSynth.Generate();
            var fontAsset = EnsureFontAsset(FontSourcePath, FontAssetPath, "LilitaOne SDF");
            if (fontAsset == null)
            {
                return false;
            }

            var material = EnsureTextMaterial(fontAsset, MaterialPath);

            // The title font is optional: without its file the game keeps using the normal font everywhere.
            TMP_FontAsset titleAsset = null;
            Material titleMaterial = null;
            if (File.Exists(Path.GetFullPath(TitleFontSourcePath)))
            {
                titleAsset = EnsureFontAsset(TitleFontSourcePath, TitleFontAssetPath, "LuckiestGuy SDF");
                if (titleAsset != null)
                {
                    titleMaterial = EnsureTextMaterial(titleAsset, TitleMaterialPath);
                }
            }

            TuneConfig(fontAsset, material, titleAsset, titleMaterial);
            AssetDatabase.SaveAssets();
            return true;
        }

        private static TMP_FontAsset EnsureFontAsset(string sourcePath, string assetPath, string assetName)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (font == null)
            {
                Debug.LogError("UiContent: font bulunamadi: " + sourcePath);
                return null;
            }

            var asset = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (asset == null)
            {
                Debug.LogError("UiContent: TMP font asset olusturulamadi.");
                return null;
            }

            asset.name = assetName;
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            for (var i = 0; i < asset.atlasTextures.Length; i++)
            {
                asset.atlasTextures[i].name = assetName + " Atlas " + i;
                AssetDatabase.AddObjectToAsset(asset.atlasTextures[i], asset);
            }

            var chars = new System.Text.StringBuilder();
            for (var c = 32; c < 127; c++)
            {
                chars.Append((char)c);
            }

            asset.TryAddCharacters(chars.ToString(), out _);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static Material EnsureTextMaterial(TMP_FontAsset fontAsset, string materialPath)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(fontAsset.material);
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.shader = fontAsset.material.shader;
            material.SetTexture(ShaderUtilities.ID_MainTex, fontAsset.atlasTexture);
            material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.114f, 0.227f, 0.078f, 1f));
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.05f, 0.14f, 0.04f, 0.45f));
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.55f);
            material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.3f);
            material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void TuneConfig(TMP_FontAsset fontAsset, Material material, TMP_FontAsset titleAsset, Material titleMaterial)
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (config == null)
            {
                Debug.LogWarning("UiContent: GameConfig bulunamadi: " + ConfigPath);
                return;
            }

            var so = new SerializedObject(config);
            SetObject(so, "uiFont", fontAsset);
            SetObject(so, "uiTextMaterial", material);
            if (titleAsset != null && titleMaterial != null)
            {
                SetObject(so, "titleFont", titleAsset);
                SetObject(so, "titleMaterial", titleMaterial);
            }

            SetObject(so, "soundBank", AssetDatabase.LoadAssetAtPath<Game.Audio.SoundBank>(AudioSynth.BankPath));
            SetFloat(so, "hudHeightRatio", 0.21f);
            SetFloat(so, "buttonsHeightRatio", 0.12f);
            SetFloat(so, "bottomMarginRatio", 0.06f);
            SetFloat(so, "trayBoardGapRatio", 0.02f);
            SetFloat(so, "boardWidthRatio", 0.92f);
            SetFloat(so, "flyDuration", 0.3f);
            SetFloat(so, "shiftDuration", 0.2f);
            SetFloat(so, "matchPopDuration", 0.2f);
            SetFloat(so, "blockedFadeDuration", 0.18f);
            SetColor(so, "blockedTint", new Color(0.58f, 0.66f, 0.80f, 1f));
            SetColor(so, "trayColor", new Color(0.95f, 0.58f, 0.2f, 1f));
            SetColor(so, "trayRimColor", new Color(0.42f, 0.2f, 0.06f, 1f));
            SetColor(so, "trayInnerColor", new Color(0.78f, 0.4f, 0.12f, 1f));
            SetColor(so, "backgroundTop", new Color(0.24f, 0.78f, 0.92f, 1f));
            SetColor(so, "backgroundMiddle", new Color(0.22f, 0.82f, 0.62f, 1f));
            SetColor(so, "backgroundBottom", new Color(0.55f, 0.92f, 0.38f, 1f));
            SetColor(so, "backgroundGlow", new Color(1f, 0.98f, 0.72f, 1f));
            SetFloat(so, "backgroundGlowStrength", 0.42f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        private static void SetObject(SerializedObject so, string name, Object value)
        {
            var p = so.FindProperty(name);
            if (p != null)
            {
                p.objectReferenceValue = value;
            }
        }

        private static void SetFloat(SerializedObject so, string name, float value)
        {
            var p = so.FindProperty(name);
            if (p != null)
            {
                p.floatValue = value;
            }
        }

        private static void SetColor(SerializedObject so, string name, Color value)
        {
            var p = so.FindProperty(name);
            if (p != null)
            {
                p.colorValue = value;
            }
        }
    }
}
