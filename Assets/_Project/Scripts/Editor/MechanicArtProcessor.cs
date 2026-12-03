using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Turns the supplied art for the special tile kinds (Art/Mechanics) into sprites the game loads from
    /// Resources/MechanicArt: the white background is removed the same way as for the fruit faces.
    /// </summary>
    public static class MechanicArtProcessor
    {
        private const string SourceFolder = "Assets/_Project/Art/Mechanics";
        private const string OutputFolder = "Assets/_Project/Resources/MechanicArt";

        // name, margin around the picture inside the 256 px sprite
        private static readonly (string name, int margin)[] Items =
        {
            ("hidden_face", TileArtProcessor.FaceMargin),
            ("ice_overlay", TileArtProcessor.BaseMargin)
        };

        [MenuItem("Tools/TileMatch/Process Mechanic Art")]
        public static void ProcessAll()
        {
            var root = Directory.GetParent(Application.dataPath).FullName;
            var outDir = Path.Combine(root, OutputFolder);
            Directory.CreateDirectory(outDir);

            var written = 0;
            foreach (var item in Items)
            {
                var source = Find(Path.Combine(root, SourceFolder), item.name);
                if (source == null)
                {
                    Debug.LogWarning("MechanicArt: " + item.name + " bulunamadi (" + SourceFolder + ").");
                    continue;
                }

                if (TileArtProcessor.ProcessFile(source, Path.Combine(outDir, item.name + ".png"), item.margin))
                {
                    written++;
                }
            }

            AssetDatabase.Refresh();
            foreach (var item in Items)
            {
                var assetPath = OutputFolder + "/" + item.name + ".png";
                if (File.Exists(Path.Combine(root, assetPath)))
                {
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                    TileArtProcessor.ApplyImportSettings(assetPath);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("MechanicArt: " + written + " gorsel islendi.");
        }

        private static string Find(string dir, string name)
        {
            foreach (var ext in new[] { ".png", ".jpg", ".jpeg" })
            {
                var path = Path.Combine(dir, name + ext);
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }
    }
}
