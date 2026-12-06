using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Editor
{
    public static class BuildScript
    {
        private const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string WindowsOutput = "Builds/Windows/TileMatch.exe";

        public static void PrepareContent()
        {
            BrandingSettings.ApplySplash();
            UiArtProcessor.ProcessAll();
            MechanicArtProcessor.ProcessAll();
            LevelGeneratorMenu.RunAll();
            TestLevelBuilder.Create();
            if (!UiContentBuilder.Prepare())
            {
                throw new Exception("Build: UI icerigi hazirlanamadi.");
            }

            // After the generated sounds, so the user's own sounds replace them.
            UserSoundProcessor.ProcessAll();
            if (!GameSceneBuilder.Create(false))
            {
                throw new Exception("Build: Game sahnesi olusturulamadi.");
            }
            AssetDatabase.SaveAssets();
        }

        private const string WebGLOutput = "Builds/WebGL";

        // A browser build for testing on a phone: no compression, so any plain web server can serve it.
        public static void BuildWebGL()
        {
            PrepareContent();
            WebGlTextureLimits.Apply();

            // The server (GitHub Pages) already compresses what it sends, so the files stay plain. Data caching keeps the
            // downloaded game in the browser, so a second visit does not download it again.
            // Our own page: the game's icon and name instead of the Unity logo, favicon and title.
            PlayerSettings.WebGL.template = "PROJECT:TileMatch";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = WebGLOutput,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("Build: WebGL build basarisiz: " + report.summary.result + ", hata sayisi: " + report.summary.totalErrors);
            }

            LimitWebGLPixelRatio();
            Debug.Log("Build: WebGL build tamam: " + WebGLOutput + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
        }

        // Phones draw the game at 3 pixels per screen point by default, which is expensive in a browser. The page now
        // renders at most 1.5 per point, and "?dpr=1.5" (any number) in the address overrides it for quick tests.
        private static void LimitWebGLPixelRatio()
        {
            var path = System.IO.Path.Combine(WebGLOutput, "index.html");
            if (!System.IO.File.Exists(path))
            {
                return;
            }

            const string marker = "// config.devicePixelRatio = 1;";
            var html = System.IO.File.ReadAllText(path);
            if (html.Contains("dprParam"))
            {
                // Our own page template already limits the pixel ratio.
                return;
            }

            if (!html.Contains(marker))
            {
                Debug.LogWarning("Build: index.html icinde devicePixelRatio satiri bulunamadi.");
                return;
            }

            const string replacement =
                "var dprParam = parseFloat(new URLSearchParams(window.location.search).get('dpr'));\n" +
                "        config.devicePixelRatio = dprParam > 0 ? dprParam : Math.min(window.devicePixelRatio || 1, 1.5);";
            System.IO.File.WriteAllText(path, html.Replace(marker, replacement));
        }

        private const string AndroidOutput = "Builds/Android/TileMatch.apk";

        // An .apk to install straight on a phone: signed with Unity's debug key, 64 bit ARM only (every phone of the last years).
        public static void BuildAndroid()
        {
            PrepareContent();

            var android = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.productName = "TileMatch";
            PlayerSettings.SetApplicationIdentifier(android, "com.enes0102.tilematch");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = false;

            BrandingSettings.ApplyAndroidIcons();

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(AndroidOutput));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = AndroidOutput,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("Build: Android build basarisiz: " + report.summary.result + ", hata sayisi: " + report.summary.totalErrors);
            }

            Debug.Log("Build: Android build tamam: " + AndroidOutput + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
        }

        public static void BuildWindows()
        {
            PrepareContent();

            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 450;
            PlayerSettings.defaultScreenHeight = 975;
            PlayerSettings.resizableWindow = true;

            // The artist's app icon becomes the game's default icon.
            var appIcon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Resources/UiArt/app_icon.png");
            if (appIcon != null)
            {
                PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { appIcon }, IconKind.Any);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = WindowsOutput,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("Build: Windows build basarisiz: " + report.summary.result + ", hata sayisi: " + report.summary.totalErrors);
            }

            Debug.Log("Build: Windows build tamam: " + WindowsOutput + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
        }
    }
}
