using System;
using System.IO;
using Game.Audio;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public static class AudioSynth
    {
        private const int SampleRate = 44100;
        private const string Folder = "Assets/_Project/Audio/Generated";
        public const string BankPath = "Assets/_Project/Audio/SoundBank.asset";

        [MenuItem("Tools/TileMatch/Generate Sounds")]
        public static void Generate()
        {
            Directory.CreateDirectory(Folder);
            Write("tap", Tap());
            Write("land", Land());
            Write("match", Match());
            Write("star", Star());
            Write("win", Win());
            Write("lose", Lose());
            Write("button", Button());
            Write("warning", Warning());
            AssetDatabase.Refresh();

            foreach (var name in new[] { "tap", "land", "match", "star", "win", "lose", "button", "warning" })
            {
                var path = Folder + "/" + name + ".wav";
                if (AssetImporter.GetAtPath(path) is AudioImporter importer)
                {
                    var settings = importer.defaultSampleSettings;
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    settings.compressionFormat = AudioCompressionFormat.PCM;
                    settings.preloadAudioData = true;
                    importer.defaultSampleSettings = settings;
                    importer.forceToMono = true;
                    
                    importer.SaveAndReimport();
                }
            }

            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }

            var so = new SerializedObject(bank);
            foreach (var name in new[] { "tap", "land", "match", "star", "win", "lose", "button", "warning" })
            {
                so.FindProperty(name).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + "/" + name + ".wav");
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
        }

        private static float[] Buffer(float seconds)
        {
            return new float[Mathf.CeilToInt(seconds * SampleRate)];
        }

        private static void Tone(float[] buffer, float start, float duration, Func<float, float> freq, Func<float, float> amp, float[] partials, float[] gains, float gain = 1f)
        {
            var first = Mathf.RoundToInt(start * SampleRate);
            var count = Mathf.RoundToInt(duration * SampleRate);
            var phase = 0.0;
            for (var i = 0; i < count && first + i < buffer.Length; i++)
            {
                var t = i / (float)SampleRate;
                phase += 2.0 * Math.PI * freq(t) / SampleRate;
                var v = 0f;
                for (var p = 0; p < partials.Length; p++)
                {
                    v += (float)Math.Sin(phase * partials[p]) * gains[p];
                }

                buffer[first + i] += v * amp(t) * gain;
            }
        }

        private static float Env(float t, float attack, float decay)
        {
            return (1f - Mathf.Exp(-t / Mathf.Max(0.0001f, attack * 0.4f))) * Mathf.Exp(-t * decay);
        }

        private static readonly float[] Sine = { 1f };
        private static readonly float[] SineGain = { 1f };
        private static readonly float[] Soft = { 1f, 2f, 3f };
        private static readonly float[] SoftGain = { 1f, 0.3f, 0.1f };
        private static readonly float[] Bell = { 1f, 2.76f, 5.4f, 2f };
        private static readonly float[] BellGain = { 1f, 0.28f, 0.1f, 0.4f };

        private static float[] Tap()
        {
            var b = Buffer(0.16f);
            Tone(b, 0f, 0.16f, t => 250f + 520f * Mathf.Exp(-t * 38f), t => Env(t, 0.004f, 26f), Soft, SoftGain);
            return Finish(b, 0.8f);
        }

        private static float[] Land()
        {
            var b = Buffer(0.18f);
            Tone(b, 0f, 0.18f, t => 70f + 120f * Mathf.Exp(-t * 28f), t => Env(t, 0.003f, 24f), Sine, SineGain);
            var rng = new System.Random(7);
            var low = 0f;
            for (var i = 0; i < Mathf.RoundToInt(0.03f * SampleRate); i++)
            {
                var n = (float)(rng.NextDouble() * 2.0 - 1.0);
                low += (n - low) * 0.18f;
                b[i] += low * 0.5f * Mathf.Exp(-i / (0.008f * SampleRate));
            }

            return Finish(b, 0.8f);
        }

        private static float[] Match()
        {
            var b = Buffer(0.95f);
            var notes = new[] { 1046.5f, 1318.5f, 1568f };
            for (var i = 0; i < notes.Length; i++)
            {
                var f = notes[i];
                Tone(b, i * 0.075f, 0.8f, t => f, t => Env(t, 0.004f, 6.5f), Bell, BellGain, 0.6f);
            }

            return Finish(b, 0.85f);
        }

        private static float[] Star()
        {
            var b = Buffer(0.7f);
            var notes = new[] { 1318.5f, 1975.5f, 2637f };
            for (var i = 0; i < notes.Length; i++)
            {
                var f = notes[i];
                Tone(b, i * 0.07f, 0.5f, t => f, t => Env(t, 0.003f, 8f), Bell, BellGain, 0.6f);
            }

            return Finish(b, 0.8f);
        }

        private static float[] Win()
        {
            var b = Buffer(2.0f);
            var notes = new[] { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (var i = 0; i < notes.Length; i++)
            {
                var f = notes[i];
                Tone(b, i * 0.13f, 0.7f, t => f, t => Env(t, 0.01f, 4.2f), Soft, SoftGain, 0.5f);
                Tone(b, i * 0.13f, 0.7f, t => f * 1.004f, t => Env(t, 0.01f, 4.2f), Soft, SoftGain, 0.3f);
            }

            var chord = new[] { 1046.5f, 1318.5f, 1568f };
            for (var i = 0; i < chord.Length; i++)
            {
                var f = chord[i];
                Tone(b, 0.56f, 1.4f, t => f, t => Env(t, 0.012f, 2.4f), Soft, SoftGain, 0.42f);
                Tone(b, 0.56f, 1.4f, t => f * 0.997f, t => Env(t, 0.012f, 2.4f), Soft, SoftGain, 0.25f);
            }

            return Finish(b, 0.85f);
        }

        private static float[] Lose()
        {
            var b = Buffer(1.0f);
            Tone(b, 0f, 0.95f, t => 392f * Mathf.Exp(-t * 0.75f) + 4f * Mathf.Sin(t * 30f), t => Env(t, 0.02f, 2.6f), Soft, SoftGain, 0.7f);
            Tone(b, 0.18f, 0.8f, t => 311f * Mathf.Exp(-t * 0.75f), t => Env(t, 0.02f, 3f), Soft, SoftGain, 0.5f);
            return Finish(b, 0.8f);
        }

        private static float[] Button()
        {
            var b = Buffer(0.1f);
            Tone(b, 0f, 0.1f, t => 880f - 180f * Mathf.Clamp01(t * 12f), t => Env(t, 0.002f, 48f), Soft, SoftGain);
            return Finish(b, 0.7f);
        }

        private static float[] Warning()
        {
            var b = Buffer(0.4f);
            for (var i = 0; i < 2; i++)
            {
                Tone(b, i * 0.17f, 0.16f, t => 330f - 40f * t * 4f, t => Env(t, 0.006f, 15f), Soft, SoftGain, 0.8f);
            }

            return Finish(b, 0.75f);
        }

        private static float[] Finish(float[] data, float peak)
        {
            var max = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                max = Mathf.Max(max, Mathf.Abs(data[i]));
            }

            var gain = max > 0f ? peak / max : 1f;
            var fadeOut = Mathf.RoundToInt(0.008f * SampleRate);
            var fadeIn = Mathf.RoundToInt(0.001f * SampleRate);
            for (var i = 0; i < data.Length; i++)
            {
                var g = gain;
                if (i < fadeIn)
                {
                    g *= i / (float)fadeIn;
                }

                var fromEnd = data.Length - 1 - i;
                if (fromEnd < fadeOut)
                {
                    g *= fromEnd / (float)fadeOut;
                }

                data[i] *= g;
            }

            return data;
        }

        private static void Write(string name, float[] data)
        {
            var bytes = new byte[44 + data.Length * 2];
            WriteAscii(bytes, 0, "RIFF");
            WriteInt(bytes, 4, 36 + data.Length * 2);
            WriteAscii(bytes, 8, "WAVE");
            WriteAscii(bytes, 12, "fmt ");
            WriteInt(bytes, 16, 16);
            WriteShort(bytes, 20, 1);
            WriteShort(bytes, 22, 1);
            WriteInt(bytes, 24, SampleRate);
            WriteInt(bytes, 28, SampleRate * 2);
            WriteShort(bytes, 32, 2);
            WriteShort(bytes, 34, 16);
            WriteAscii(bytes, 36, "data");
            WriteInt(bytes, 40, data.Length * 2);
            for (var i = 0; i < data.Length; i++)
            {
                var s = (short)Mathf.Clamp(Mathf.RoundToInt(data[i] * 32767f), -32767, 32767);
                bytes[44 + i * 2] = (byte)(s & 0xff);
                bytes[45 + i * 2] = (byte)((s >> 8) & 0xff);
            }

            var path = Folder + "/" + name + ".wav";
            if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
            {
                return;
            }

            File.WriteAllBytes(path, bytes);
        }

        private static void WriteAscii(byte[] bytes, int offset, string text)
        {
            for (var i = 0; i < text.Length; i++)
            {
                bytes[offset + i] = (byte)text[i];
            }
        }

        private static void WriteInt(byte[] bytes, int offset, int value)
        {
            bytes[offset] = (byte)(value & 0xff);
            bytes[offset + 1] = (byte)((value >> 8) & 0xff);
            bytes[offset + 2] = (byte)((value >> 16) & 0xff);
            bytes[offset + 3] = (byte)((value >> 24) & 0xff);
        }

        private static void WriteShort(byte[] bytes, int offset, int value)
        {
            bytes[offset] = (byte)(value & 0xff);
            bytes[offset + 1] = (byte)((value >> 8) & 0xff);
        }
    }
}
