using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor
{
    public static class GameSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string LevelPath = "Assets/_Project/Levels/Level_Test.asset";
        private const string ConfigPath = "Assets/_Project/Levels/GameConfig.asset";
        private const string DatabasePath = "Assets/_Project/Levels/LevelDatabase.asset";
        private const float CameraSize = 8f;
        private static readonly Color BackgroundColor = new Color(0.118f, 0.165f, 0.22f, 1f);

        [MenuItem("Tools/TileMatch/Create Game Scene")]
        public static void Build()
        {
            Create(true);
        }

        public static bool Create(bool interactive)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelData>(LevelPath);
            if (level == null || level.TileSet == null)
            {
                Debug.LogError("GameScene: " + LevelPath + " bulunamadi veya TileSet bos. Once Tools/TileMatch/Create Test Level calistir.");
                return false;
            }

            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (config == null)
            {
                Debug.LogWarning("GameScene: " + ConfigPath + " bulunamadi, varsayilan config kullanilacak.");
            }

            if (interactive)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                    !EditorUtility.DisplayDialog("Create Game Scene", ScenePath + " zaten var. Uzerine yazilsin mi?", "Overwrite", "Cancel"))
                {
                    return false;
                }

                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return false;
                }
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            level = AssetDatabase.LoadAssetAtPath<LevelData>(LevelPath);
            config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath);

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 1000f;
            cameraGo.AddComponent<AudioListener>();

            var bootstrapGo = new GameObject("GameBootstrap");
            var bootstrap = bootstrapGo.AddComponent<GameBootstrap>();
            var so = new SerializedObject(bootstrap);
            so.FindProperty("levelData").objectReferenceValue = level;
            so.FindProperty("levelDatabase").objectReferenceValue = database;
            so.FindProperty("config").objectReferenceValue = config;
            so.FindProperty("gameCamera").objectReferenceValue = camera;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (so.FindProperty("levelData").objectReferenceValue == null)
            {
                Debug.LogError("GameScene: Level Data atanamadi.");
                return false;
            }

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("GameScene: sahne kaydedilemedi: " + ScenePath);
                return false;
            }

            AddToBuildScenes();

            Debug.Log("GameScene olusturuldu: " + ScenePath);
            Selection.activeObject = bootstrapGo;
            return true;
        }

        private static void AddToBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            scenes.AddRange(EditorBuildSettings.scenes.Where(s => s.path != ScenePath));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
