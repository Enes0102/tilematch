using Game.Core;
using Game.Level;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public static class TestLevelBuilder
    {
        private const string TileSetPath = "Assets/_Project/Levels/TileSet_Default.asset";
        private const string LevelPath = "Assets/_Project/Levels/Level_Test.asset";
        private const string ConfigPath = "Assets/_Project/Levels/GameConfig.asset";

        [MenuItem("Tools/TileMatch/Create Test Level")]
        public static void Create()
        {
            var tileSet = AssetDatabase.LoadAssetAtPath<TileSet>(TileSetPath);
            if (tileSet == null)
            {
                Debug.LogError("TestLevel: " + TileSetPath + " bulunamadi. Once Tools/TileMatch/Build Tile Set From Art menusunu calistir.");
                return;
            }

            if (tileSet.Count < TestLevelLayout.TypeCount)
            {
                Debug.LogError("TestLevel: TileSet en az " + TestLevelLayout.TypeCount + " tur icermeli, bulunan: " + tileSet.Count);
                return;
            }

            var level = AssetDatabase.LoadAssetAtPath<LevelData>(LevelPath);
            if (level == null)
            {
                level = ScriptableObject.CreateInstance<LevelData>();
                AssetDatabase.CreateAsset(level, LevelPath);
            }

            var placements = TestLevelLayout.CreatePlacements();
            var so = new SerializedObject(level);
            so.FindProperty("tileSet").objectReferenceValue = tileSet;
            so.FindProperty("targetScore").intValue = TestLevelLayout.TargetScore;

            var list = so.FindProperty("placements");
            list.arraySize = placements.Count;
            for (var i = 0; i < placements.Count; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("position").vector2IntValue = placements[i].position;
                element.FindPropertyRelative("layer").intValue = placements[i].layer;
                element.FindPropertyRelative("typeIndex").intValue = placements[i].typeIndex;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(level);

            if (AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath) == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameConfig>(), ConfigPath);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("TestLevel: " + LevelPath + " olusturuldu/guncellendi (" + placements.Count + " tas).");
        }
    }
}
