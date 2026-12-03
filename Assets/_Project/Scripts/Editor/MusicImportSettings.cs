using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Keeps the background music small in the build: stereo Vorbis at moderate quality, kept compressed in memory so a
    /// 50 second track does not turn into a 10 MB buffer. Applies to everything under Resources/Music.
    /// </summary>
    public sealed class MusicImportSettings : AssetPostprocessor
    {
        private const string Folder = "Assets/_Project/Resources/Music/";

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder))
            {
                return;
            }

            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = false;
            importer.loadInBackground = false;
            var settings = new AudioImporterSampleSettings
            {
                loadType = AudioClipLoadType.CompressedInMemory,
                compressionFormat = AudioCompressionFormat.Vorbis,
                quality = 0.5f,
                sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
                preloadAudioData = false
            };
            importer.defaultSampleSettings = settings;
            importer.SetOverrideSampleSettings("WebGL", settings);
        }
    }
}
