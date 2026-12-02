using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Level;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public static class TileSetBuilder
    {
        private const string TilesFolder = "Assets/_Project/Generated/Tiles";
        private const string BaseFolder = "Assets/_Project/Generated/TileBase";
        private const string OutputPath = "Assets/_Project/Levels/TileSet_Default.asset";

        [MenuItem("Tools/TileMatch/Process Art And Build Tile Set")]
        public static void BuildFromArt()
        {
            TileArtProcessor.ProcessAll();
            Build();
        }

        [MenuItem("Tools/TileMatch/Build Tile Set From Generated")]
        public static void Build()
        {
            var basePaths = FindTextures(BaseFolder);
            if (basePaths.Count != 1)
            {
                Debug.LogError("TileSet: " + BaseFolder + " klasorunde tam olarak 1 texture olmali, bulunan: " + basePaths.Count);
                return;
            }

            var tilePaths = FindTextures(TilesFolder);
            if (tilePaths.Count == 0)
            {
                Debug.LogError("TileSet: " + TilesFolder + " klasorunde texture bulunamadi.");
                return;
            }

            var duplicateIds = tilePaths.GroupBy(Path.GetFileNameWithoutExtension).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (duplicateIds.Count > 0)
            {
                Debug.LogError("TileSet: ayni adli dosyalar var: " + string.Join(", ", duplicateIds));
                return;
            }

            var baseSprite = PrepareSprite(basePaths[0]);
            if (baseSprite == null)
            {
                Debug.LogError("TileSet: taban sprite yuklenemedi: " + basePaths[0]);
                return;
            }

            var sprites = new List<(string id, Sprite sprite)>();
            foreach (var path in tilePaths)
            {
                var sprite = PrepareSprite(path);
                if (sprite == null)
                {
                    Debug.LogError("TileSet: sprite yuklenemedi: " + path);
                    return;
                }
                sprites.Add((Path.GetFileNameWithoutExtension(path), sprite));
            }

            var tileSet = AssetDatabase.LoadAssetAtPath<TileSet>(OutputPath);
            var created = false;
            if (tileSet == null)
            {
                tileSet = ScriptableObject.CreateInstance<TileSet>();
                AssetDatabase.CreateAsset(tileSet, OutputPath);
                created = true;
            }

            var existing = AssetDatabase.LoadAllAssetsAtPath(OutputPath).OfType<TileDefinition>().ToList();
            var byId = new Dictionary<string, TileDefinition>();
            foreach (var def in existing)
            {
                if (!string.IsNullOrEmpty(def.Id) && !byId.ContainsKey(def.Id))
                {
                    byId.Add(def.Id, def);
                }
            }

            var ordered = new List<TileDefinition>();
            foreach (var (id, sprite) in sprites)
            {
                if (!byId.TryGetValue(id, out var def) || def == null)
                {
                    def = ScriptableObject.CreateInstance<TileDefinition>();
                    def.name = id;
                    AssetDatabase.AddObjectToAsset(def, tileSet);
                }
                var defSo = new SerializedObject(def);
                defSo.FindProperty("id").stringValue = id;
                defSo.FindProperty("sprite").objectReferenceValue = sprite;
                defSo.ApplyModifiedPropertiesWithoutUndo();
                def.name = id;
                EditorUtility.SetDirty(def);
                ordered.Add(def);
            }

            var keep = new HashSet<TileDefinition>(ordered);
            foreach (var def in existing)
            {
                if (!keep.Contains(def))
                {
                    AssetDatabase.RemoveObjectFromAsset(def);
                    UnityEngine.Object.DestroyImmediate(def, true);
                }
            }

            var so = new SerializedObject(tileSet);
            so.FindProperty("baseSprite").objectReferenceValue = baseSprite;
            var list = so.FindProperty("tiles");
            list.arraySize = ordered.Count;
            for (var i = 0; i < ordered.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = ordered[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(tileSet);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("TileSet " + (created ? "olusturuldu" : "guncellendi") + ": " + ordered.Count + " tur, taban: " + Path.GetFileName(basePaths[0]) + " (" + OutputPath + ")");
        }

        private static List<string> FindTextures(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                return new List<string>();
            }
            return AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetDirectoryName(p).Replace('\\', '/') == folder)
                .OrderBy(p => Path.GetFileName(p), StringComparer.Ordinal)
                .ToList();
        }

        private static Sprite PrepareSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return null;
            }

            var changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }
            if (changed)
            {
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
