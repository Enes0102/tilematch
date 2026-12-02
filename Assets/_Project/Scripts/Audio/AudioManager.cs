using System;
using UnityEngine;

namespace Game.Audio
{
    public sealed class AudioManager : MonoBehaviour
    {
        private const string MuteKey = "sound_muted";
        private const int PoolSize = 10;

        private static AudioManager instance;

        private AudioSource[] sources;
        private SoundBank bank;
        private float masterVolume = 1f;
        private float pitchVariation = 0.04f;
        private int next;
        private bool muted;

        public static event Action<bool> MuteChanged;

        public static bool Muted => instance != null && instance.muted;

        public static AudioManager Create(Transform parent, SoundBank soundBank, float volume, float variation)
        {
            if (instance != null)
            {
                instance.bank = soundBank;
                instance.masterVolume = volume;
                instance.pitchVariation = variation;
                return instance;
            }

            var go = new GameObject("AudioManager");
            go.transform.SetParent(parent, false);
            var manager = go.AddComponent<AudioManager>();
            manager.bank = soundBank;
            manager.masterVolume = volume;
            manager.pitchVariation = variation;
            manager.sources = new AudioSource[PoolSize];
            for (var i = 0; i < PoolSize; i++)
            {
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                manager.sources[i] = source;
            }

            manager.muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
            instance = manager;
            return manager;
        }

        public static void SetMuted(bool value)
        {
            if (instance == null || instance.muted == value)
            {
                return;
            }

            instance.muted = value;
            PlayerPrefs.SetInt(MuteKey, value ? 1 : 0);
            PlayerPrefs.Save();
            MuteChanged?.Invoke(value);
        }

        public static void Play(SoundId id, float volume = 1f, float pitch = 1f, bool vary = true)
        {
            if (instance != null)
            {
                instance.PlayInternal(id, volume, pitch, vary);
            }
        }

        private void PlayInternal(SoundId id, float volume, float pitch, bool vary)
        {
            if (muted || bank == null)
            {
                return;
            }

            var clip = bank.Get(id);
            if (clip == null)
            {
                return;
            }

            var source = sources[next];
            for (var i = 0; i < sources.Length; i++)
            {
                var candidate = sources[(next + i) % sources.Length];
                if (!candidate.isPlaying)
                {
                    source = candidate;
                    break;
                }
            }

            next = (next + 1) % sources.Length;
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume * masterVolume);
            source.pitch = pitch * (vary ? 1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation) : 1f);
            source.Play();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
    }
}
