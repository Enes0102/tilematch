using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Sounds made by the user: drop `tap_new.mp3` (or .mpeg/.wav/.ogg) into Assets/_Project/Audio and it replaces the
    /// generated `tap` sound. The file is trimmed, faded and levelled, and written as a mono WAV next to the other sounds.
    /// </summary>
    public static class UserSoundProcessor
    {
        private const string SourceFolder = "Assets/_Project/Audio";
        private const string ImportFolder = "Assets/_Project/Audio/Imported";
        private const string OutputFolder = "Assets/_Project/Audio/Generated";
        private const string Suffix = "_new";

        private static readonly string[] KnownSounds = { "tap", "land", "match", "star", "win", "lose", "button", "warning" };

        // Longest a sound may be after trimming; short effects should never ring on.
        private static float MaxSeconds(string name)
        {
            switch (name)
            {
                case "tap":
                case "button":
                case "land":
                    return 0.4f;
                case "star":
                    return 1.2f;
                default:
                    return 4f;
            }
        }

        [MenuItem("Tools/TileMatch/Process User Sounds")]
        public static void ProcessAll()
        {
            var root = Directory.GetParent(Application.dataPath).FullName;
            var sourceDir = Path.Combine(root, SourceFolder);
            if (!Directory.Exists(sourceDir))
            {
                return;
            }

            var files = Directory.GetFiles(sourceDir)
                .Where(f => !f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                .Where(f => Path.GetFileNameWithoutExtension(f).EndsWith(Suffix, StringComparison.OrdinalIgnoreCase))
                .GroupBy(f => Path.GetFileNameWithoutExtension(f).ToLowerInvariant())
                .Select(g => g.OrderByDescending(File.GetLastWriteTimeUtc).First()) // newest file wins when a sound exists in two formats
                .ToList();
            var processed = 0;
            foreach (var file in files)
            {
                var stem = Path.GetFileNameWithoutExtension(file);
                var name = stem.Substring(0, stem.Length - Suffix.Length).ToLowerInvariant();
                if (!KnownSounds.Contains(name))
                {
                    Debug.LogWarning("UserSound: bilinmeyen ses adi: " + name);
                    continue;
                }

                if (ProcessFile(root, file, name))
                {
                    processed++;
                }
            }

            if (processed > 0)
            {
                AssetDatabase.SaveAssets();
            }
        }

        private static bool ProcessFile(string root, string file, string name)
        {
            // Unity only reads sound files with a known extension, so an .mpeg file is copied as .mp3.
            var extension = Path.GetExtension(file).ToLowerInvariant();
            if (extension == ".mpeg" || extension == ".mpg" || extension == ".mpga")
            {
                extension = ".mp3";
            }

            var importAssetPath = ImportFolder + "/" + name + "_source" + extension;
            Directory.CreateDirectory(Path.Combine(root, ImportFolder));
            File.Copy(file, Path.Combine(root, importAssetPath), true);
            AssetDatabase.ImportAsset(importAssetPath, ImportAssetOptions.ForceSynchronousImport);

            if (AssetImporter.GetAtPath(importAssetPath) is AudioImporter importer)
            {
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.preloadAudioData = true;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(importAssetPath);
            if (clip == null)
            {
                Debug.LogError("UserSound: ses okunamadi: " + file);
                return false;
            }

            clip.LoadAudioData();
            var channels = clip.channels;
            var raw = new float[clip.samples * channels];
            if (!clip.GetData(raw, 0))
            {
                Debug.LogError("UserSound: ornekler alinamadi: " + file);
                return false;
            }

            var mono = new float[clip.samples];
            for (var i = 0; i < mono.Length; i++)
            {
                var sum = 0f;
                for (var c = 0; c < channels; c++)
                {
                    sum += raw[i * channels + c];
                }

                mono[i] = sum / channels;
            }

            var sampleRate = clip.frequency;
            var trimmed = TrimAndLevel(mono, sampleRate, MaxSeconds(name), out var peakBefore);
            var outputPath = OutputFolder + "/" + name + ".wav";
            Directory.CreateDirectory(Path.Combine(root, OutputFolder));
            WriteWav(Path.Combine(root, outputPath), trimmed, sampleRate);
            AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceSynchronousImport);

            if (AssetImporter.GetAtPath(outputPath) is AudioImporter outImporter)
            {
                var settings = outImporter.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.preloadAudioData = true;
                outImporter.defaultSampleSettings = settings;
                outImporter.forceToMono = true;
                outImporter.SaveAndReimport();
            }

            Debug.Log(string.Format("UserSound: {0} -> {1}  kaynak {2:0.000}s tepe {3:0.00}  sonuc {4:0.000}s",
                Path.GetFileName(file), outputPath, mono.Length / (float)sampleRate, peakBefore, trimmed.Length / (float)sampleRate));
            return true;
        }

        private static float[] TrimAndLevel(float[] samples, int sampleRate, float maxSeconds, out float peakBefore)
        {
            peakBefore = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                peakBefore = Mathf.Max(peakBefore, Mathf.Abs(samples[i]));
            }

            if (peakBefore <= 0.0001f)
            {
                return new float[sampleRate / 20];
            }

            // Start just before the first audible sample so there is no lag between touch and sound.
            var startThreshold = peakBefore * 0.04f;
            var start = 0;
            while (start < samples.Length && Mathf.Abs(samples[start]) < startThreshold)
            {
                start++;
            }

            start = Mathf.Max(0, start - sampleRate / 500);

            // End where the sound has faded to almost nothing, but never later than the limit.
            var window = Mathf.Max(1, sampleRate / 200);
            var endThreshold = peakBefore * 0.012f;
            var end = Mathf.Min(samples.Length, start + Mathf.RoundToInt(maxSeconds * sampleRate));
            while (end - window > start)
            {
                var peak = 0f;
                for (var i = end - window; i < end; i++)
                {
                    peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
                }

                if (peak >= endThreshold)
                {
                    break;
                }

                end -= window;
            }

            var length = Mathf.Max(sampleRate / 50, end - start);
            var result = new float[length];
            Array.Copy(samples, start, result, 0, Mathf.Min(length, samples.Length - start));

            // Short fade in and out so the edges never click, then bring the loudest point to a comfortable level.
            var fadeIn = Mathf.Min(length / 4, sampleRate / 400);
            var fadeOut = Mathf.Min(length / 2, Mathf.RoundToInt(sampleRate * 0.02f));
            for (var i = 0; i < fadeIn; i++)
            {
                result[i] *= i / (float)fadeIn;
            }

            for (var i = 0; i < fadeOut; i++)
            {
                result[length - 1 - i] *= i / (float)fadeOut;
            }

            var gain = 0.7f / peakBefore;
            for (var i = 0; i < length; i++)
            {
                result[i] *= gain;
            }

            return result;
        }

        private static void WriteWav(string path, float[] samples, int sampleRate)
        {
            using (var stream = new FileStream(path, FileMode.Create))
            using (var writer = new BinaryWriter(stream))
            {
                var dataSize = samples.Length * 2;
                writer.Write(new[] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + dataSize);
                writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(sampleRate);
                writer.Write(sampleRate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(new[] { 'd', 'a', 't', 'a' });
                writer.Write(dataSize);
                for (var i = 0; i < samples.Length; i++)
                {
                    writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f));
                }
            }
        }
    }
}
