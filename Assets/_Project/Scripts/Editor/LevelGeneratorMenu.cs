using System.Collections.Generic;
using Game.Level;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public static class LevelGeneratorMenu
    {
        public const string LevelsFolder = "Assets/_Project/Levels";
        private const string TileSetPath = "Assets/_Project/Levels/TileSet_Default.asset";
        private const string DatabasePath = "Assets/_Project/Levels/LevelDatabase.asset";

        public static void VisibilityReport()
        {
            for (var i = 0; i < LevelPresets.Count; i++)
            {
                GeneratedLevel level;
                try
                {
                    level = LevelGenerator.Generate(LevelPresets.Get(i));
                }
                catch (System.InvalidOperationException)
                {
                    var failed = LevelPresets.Get(i);
                    Debug.Log("VisReport level " + (i + 1) + " BASARISIZ tas " + failed.tileCount + " katman " + failed.layerCount + " sekil " + failed.shape + " kutu " + failed.widthUnits + "x" + failed.heightUnits);
                    continue;
                }

                var all = new List<(Vector2Int pos, int layer)>();
                foreach (var p in level.Placements)
                {
                    all.Add((p.position, p.layer));
                }

                var hidden = 0;
                var mostlyHidden = 0;
                foreach (var p in level.Placements)
                {
                    var visible = LevelGenerator.VisibleSamples(p.position, p.layer, all);
                    if (visible == 0)
                    {
                        hidden++;
                    }

                    if (visible < 4)
                    {
                        mostlyHidden++;
                    }
                }

                Debug.Log("VisReport level " + (i + 1) + " tas " + level.Placements.Count + " tamamen_gizli " + hidden + " cok_gizli " + mostlyHidden + " deneme " + level.Attempts);
            }
        }

        [MenuItem("Tools/TileMatch/Generate Levels")]
        public static void GenerateAll()
        {
            var tileSet = AssetDatabase.LoadAssetAtPath<TileSet>(TileSetPath);
            if (tileSet == null)
            {
                Debug.LogError("Levels: " + TileSetPath + " bulunamadi.");
                return;
            }

            var levels = new List<LevelData>();
            for (var i = 0; i < LevelPresets.Count; i++)
            {
                var settings = LevelPresets.Get(i);
                if (settings.typeCount > tileSet.Count)
                {
                    Debug.LogError("Levels: TileSet " + tileSet.Count + " tur iceriyor, seviye " + (i + 1) + " " + settings.typeCount + " tur istiyor.");
                    return;
                }

                var generated = LevelGenerator.Generate(settings);
                var path = LevelsFolder + "/Level_" + (i + 1).ToString("00") + ".asset";
                var level = AssetDatabase.LoadAssetAtPath<LevelData>(path);
                if (level == null)
                {
                    level = ScriptableObject.CreateInstance<LevelData>();
                    AssetDatabase.CreateAsset(level, path);
                }

                Write(level, tileSet, generated.Placements, 0);
                levels.Add(level);
                Debug.Log("Levels: " + path + " tas " + generated.Placements.Count + " tur " + settings.typeCount + " katman " + settings.layerCount + " acik " + generated.InitialOpen + " tepsi " + generated.MaxTrayUsage + " kutu " + generated.WidthUnits + "x" + generated.HeightUnits + " deneme " + generated.Attempts);
            }

            var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath);
            if (database == null)
            {
                database = ScriptableObject.CreateInstance<LevelDatabase>();
                AssetDatabase.CreateAsset(database, DatabasePath);
            }

            var so = new SerializedObject(database);
            var list = so.FindProperty("levels");
            list.arraySize = levels.Count;
            for (var i = 0; i < levels.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            Debug.Log("Levels: " + DatabasePath + " " + levels.Count + " seviye ile guncellendi.");
        }

        [MenuItem("Tools/TileMatch/Validate Levels")]
        public static void ValidateAll()
        {
            var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath);
            if (database == null)
            {
                Debug.LogError("Levels: " + DatabasePath + " bulunamadi.");
                return;
            }

            var allOk = true;
            for (var i = 0; i < database.Count; i++)
            {
                var report = LevelValidator.Validate(database[i]);
                allOk &= report.Ok;
                var text = report.ToText(database[i].name);
                if (report.Ok)
                {
                    Debug.Log(text);
                }
                else
                {
                    Debug.LogError(text);
                }
            }

            Debug.Log("Levels: dogrulama " + (allOk ? "basarili" : "BASARISIZ"));
        }

        public static void RunAll()
        {
            TileSetBuilder.BuildFromArt();
            GenerateAll();
            ValidateAll();
        }

        private static void Write(LevelData level, TileSet tileSet, List<TilePlacement> placements, int targetScore)
        {
            var so = new SerializedObject(level);
            so.FindProperty("tileSet").objectReferenceValue = tileSet;
            so.FindProperty("targetScore").intValue = targetScore;
            var list = so.FindProperty("placements");
            list.arraySize = placements.Count;
            for (var i = 0; i < placements.Count; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("position").vector2IntValue = placements[i].position;
                element.FindPropertyRelative("layer").intValue = placements[i].layer;
                element.FindPropertyRelative("typeIndex").intValue = placements[i].typeIndex;
                element.FindPropertyRelative("kind").intValue = (int)placements[i].kind;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(level);
        }
    }
}
