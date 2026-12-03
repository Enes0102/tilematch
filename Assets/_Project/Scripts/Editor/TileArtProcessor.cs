using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public static class TileArtProcessor
    {
        public const string SourceTilesFolder = "Assets/_Project/Art/Tiles";
        public const string SourceBaseFolder = "Assets/_Project/Art/TileBase";
        public const string OutputTilesFolder = "Assets/_Project/Generated/Tiles";
        public const string OutputBaseFolder = "Assets/_Project/Generated/TileBase";
        public const string BaseOutputName = "tile_base";
        public const int OutputSize = 256;
        public const int FaceMargin = 8;
        public const int BaseMargin = 2;
        public const float PixelsPerUnit = 128f;

        private const int WhiteMin = 232;
        private const int WhiteSaturation = 30;
        private const int HaloMin = 205;

        [MenuItem("Tools/TileMatch/Process Tile Art")]
        public static void ProcessAll()
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var tilesDir = Path.Combine(projectRoot, SourceTilesFolder);
            var baseDir = Path.Combine(projectRoot, SourceBaseFolder);
            var outTiles = Path.Combine(projectRoot, OutputTilesFolder);
            var outBase = Path.Combine(projectRoot, OutputBaseFolder);
            Directory.CreateDirectory(outTiles);
            Directory.CreateDirectory(outBase);

            var written = new List<string>();
            foreach (var file in ListImages(tilesDir))
            {
                var target = Path.Combine(outTiles, Path.GetFileNameWithoutExtension(file) + ".png");
                if (ProcessFile(file, target, FaceMargin))
                {
                    written.Add(OutputTilesFolder + "/" + Path.GetFileName(target));
                }
            }

            var baseFiles = ListImages(baseDir);
            if (baseFiles.Count > 0)
            {
                var target = Path.Combine(outBase, BaseOutputName + ".png");
                if (ProcessFile(baseFiles[0], target, BaseMargin))
                {
                    written.Add(OutputBaseFolder + "/" + BaseOutputName + ".png");
                }
            }

            AssetDatabase.Refresh();
            foreach (var assetPath in written)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                ApplyImportSettings(assetPath);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("TileArt: " + written.Count + " gorsel islendi.");
        }

        public static void WritePreviewFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "-previewPath");
            if (index < 0 || index + 1 >= args.Length)
            {
                Debug.LogError("TileArt: -previewPath verilmedi.");
                return;
            }

            WritePreview(args[index + 1]);
        }

        public static void WritePreview(string outputPath)
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var files = new List<string>();
            files.AddRange(Directory.GetFiles(Path.Combine(projectRoot, OutputBaseFolder), "*.png"));
            files.AddRange(Directory.GetFiles(Path.Combine(projectRoot, OutputTilesFolder), "*.png").OrderBy(f => f, StringComparer.Ordinal));

            const int columns = 5;
            var rows = (files.Count + columns - 1) / columns;
            var width = columns * OutputSize;
            var height = rows * OutputSize;
            var canvas = new Color32[width * height];
            var bg = new Color32(38, 40, 52, 255);
            for (var i = 0; i < canvas.Length; i++)
            {
                canvas[i] = bg;
            }

            for (var f = 0; f < files.Count; f++)
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(File.ReadAllBytes(files[f]));
                var px = tex.GetPixels32();
                var ox = (f % columns) * OutputSize;
                var oy = (rows - 1 - f / columns) * OutputSize;
                for (var y = 0; y < tex.height && y < OutputSize; y++)
                {
                    for (var x = 0; x < tex.width && x < OutputSize; x++)
                    {
                        var s = px[y * tex.width + x];
                        var d = canvas[(oy + y) * width + ox + x];
                        var a = s.a / 255f;
                        canvas[(oy + y) * width + ox + x] = new Color32(
                            (byte)(s.r * a + d.r * (1f - a)),
                            (byte)(s.g * a + d.g * (1f - a)),
                            (byte)(s.b * a + d.b * (1f - a)),
                            255);
                    }
                }

                UnityEngine.Object.DestroyImmediate(tex);
            }

            var preview = new Texture2D(width, height, TextureFormat.RGBA32, false);
            preview.SetPixels32(canvas);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            File.WriteAllBytes(outputPath, preview.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(preview);
            Debug.Log("TileArt: onizleme yazildi: " + outputPath);
        }

        private static List<string> ListImages(string dir)
        {
            if (!Directory.Exists(dir))
            {
                return new List<string>();
            }

            return Directory.GetFiles(dir)
                .Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => Path.GetFileName(f), StringComparer.Ordinal)
                .ToList();
        }

        internal static bool ProcessFile(string sourcePath, string targetPath, int margin)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(File.ReadAllBytes(sourcePath)))
            {
                Debug.LogError("TileArt: gorsel okunamadi: " + sourcePath);
                UnityEngine.Object.DestroyImmediate(tex);
                return false;
            }

            var w = tex.width;
            var h = tex.height;
            var src = tex.GetPixels32();
            UnityEngine.Object.DestroyImmediate(tex);

            var rgba = RemoveBackground(src, w, h);
            var result = CropAndScale(rgba, w, h, OutputSize, margin);

            var outTex = new Texture2D(OutputSize, OutputSize, TextureFormat.RGBA32, false);
            outTex.SetPixels32(result);
            File.WriteAllBytes(targetPath, outTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(outTex);
            return true;
        }

        private static bool IsNearWhite(Color32 c, int min)
        {
            var mn = Math.Min(c.r, Math.Min(c.g, c.b));
            var mx = Math.Max(c.r, Math.Max(c.g, c.b));
            return mn >= min && mx - mn <= WhiteSaturation;
        }

        private static Color32[] RemoveBackground(Color32[] src, int w, int h)
        {
            var bg = new bool[w * h];
            var stack = new Stack<int>();
            for (var x = 0; x < w; x++)
            {
                TrySeed(src, bg, stack, x, 0, w);
                TrySeed(src, bg, stack, x, h - 1, w);
            }

            for (var y = 0; y < h; y++)
            {
                TrySeed(src, bg, stack, 0, y, w);
                TrySeed(src, bg, stack, w - 1, y, w);
            }

            while (stack.Count > 0)
            {
                var i = stack.Pop();
                var x = i % w;
                var y = i / w;
                if (x > 0) TrySeed(src, bg, stack, x - 1, y, w);
                if (x < w - 1) TrySeed(src, bg, stack, x + 1, y, w);
                if (y > 0) TrySeed(src, bg, stack, x, y - 1, w);
                if (y < h - 1) TrySeed(src, bg, stack, x, y + 1, w);
            }

            var dist = new int[w * h];
            var queue = new Queue<int>();
            for (var i = 0; i < dist.Length; i++)
            {
                if (bg[i])
                {
                    dist[i] = 0;
                    queue.Enqueue(i);
                }
                else
                {
                    dist[i] = int.MaxValue;
                }
            }

            while (queue.Count > 0)
            {
                var i = queue.Dequeue();
                if (dist[i] >= 3)
                {
                    continue;
                }

                var x = i % w;
                var y = i / w;
                for (var k = 0; k < 4; k++)
                {
                    var nx = x + (k == 0 ? -1 : k == 1 ? 1 : 0);
                    var ny = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                    {
                        continue;
                    }

                    var ni = ny * w + nx;
                    if (dist[ni] == int.MaxValue)
                    {
                        dist[ni] = dist[i] + 1;
                        queue.Enqueue(ni);
                    }
                }
            }

            var result = new Color32[w * h];
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var i = y * w + x;
                    var d = dist[i];
                    if (d == 0)
                    {
                        result[i] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    var c = src[i];
                    if (d >= 3)
                    {
                        result[i] = c;
                        continue;
                    }

                    if (IsNearWhite(c, HaloMin) && d == 1)
                    {
                        result[i] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    var inner = InnerColor(src, dist, w, h, x, y);
                    var alpha = d == 1 ? 120 : 215;
                    result[i] = new Color32(inner.r, inner.g, inner.b, (byte)alpha);
                }
            }

            return result;
        }

        private static void TrySeed(Color32[] src, bool[] bg, Stack<int> stack, int x, int y, int w)
        {
            var i = y * w + x;
            if (!bg[i] && IsNearWhite(src[i], WhiteMin))
            {
                bg[i] = true;
                stack.Push(i);
            }
        }

        private static Color32 InnerColor(Color32[] src, int[] dist, int w, int h, int x, int y)
        {
            for (var r = 1; r <= 6; r++)
            {
                var sr = 0;
                var sg = 0;
                var sb = 0;
                var n = 0;
                for (var dy = -r; dy <= r; dy++)
                {
                    for (var dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r)
                        {
                            continue;
                        }

                        var nx = x + dx;
                        var ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                        {
                            continue;
                        }

                        var ni = ny * w + nx;
                        if (dist[ni] >= 3 && dist[ni] != 0)
                        {
                            sr += src[ni].r;
                            sg += src[ni].g;
                            sb += src[ni].b;
                            n++;
                        }
                    }
                }

                if (n > 0)
                {
                    return new Color32((byte)(sr / n), (byte)(sg / n), (byte)(sb / n), 255);
                }
            }

            return src[y * w + x];
        }

        private static Color32[] CropAndScale(Color32[] src, int w, int h, int size, int margin)
        {
            var minX = w;
            var minY = h;
            var maxX = -1;
            var maxY = -1;
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    if (src[y * w + x].a > 16)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            var result = new Color32[size * size];
            if (maxX < 0)
            {
                return result;
            }

            var cw = maxX - minX + 1;
            var ch = maxY - minY + 1;
            var box = size - margin * 2;
            var scale = Math.Min(box / (double)cw, box / (double)ch);
            var dw = Math.Max(1, (int)Math.Round(cw * scale));
            var dh = Math.Max(1, (int)Math.Round(ch * scale));
            var offX = (size - dw) / 2;
            var offY = (size - dh) / 2;
            var step = 1.0 / scale;

            for (var dy = 0; dy < dh; dy++)
            {
                var y0 = minY + dy * step;
                var y1 = y0 + step;
                for (var dx = 0; dx < dw; dx++)
                {
                    var x0 = minX + dx * step;
                    var x1 = x0 + step;
                    double r = 0, g = 0, b = 0, a = 0, wsum = 0;
                    for (var sy = (int)Math.Floor(y0); sy < Math.Ceiling(y1); sy++)
                    {
                        var wy = Math.Min(sy + 1, y1) - Math.Max(sy, y0);
                        if (wy <= 0 || sy < 0 || sy >= h) continue;
                        for (var sx = (int)Math.Floor(x0); sx < Math.Ceiling(x1); sx++)
                        {
                            var wx = Math.Min(sx + 1, x1) - Math.Max(sx, x0);
                            if (wx <= 0 || sx < 0 || sx >= w) continue;
                            var weight = wx * wy;
                            var c = src[sy * w + sx];
                            var ca = c.a / 255.0;
                            r += c.r * ca * weight;
                            g += c.g * ca * weight;
                            b += c.b * ca * weight;
                            a += ca * weight;
                            wsum += weight;
                        }
                    }

                    if (wsum <= 0 || a <= 0)
                    {
                        continue;
                    }

                    var alpha = a / wsum;
                    result[(offY + dy) * size + offX + dx] = new Color32(
                        (byte)Math.Round(r / a),
                        (byte)Math.Round(g / a),
                        (byte)Math.Round(b / a),
                        (byte)Math.Round(alpha * 255));
                }
            }

            return result;
        }

        internal static void ApplyImportSettings(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.isReadable = false;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
