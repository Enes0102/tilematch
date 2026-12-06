using System;
using UnityEngine;

namespace Game.Audio
{
    public enum MusicId
    {
        None,
        Menu,
        Game,
        Hard
    }

    public sealed class AudioManager : MonoBehaviour
    {
        private const string MuteKey = "sound_muted";
        private const string MusicMuteKey = "music_muted";
        private const string SoundMuteKey = "sfx_muted";
        private const int PoolSize = 10;

        // Background music sits well under the sound effects so taps and matches stay clear.
        private const float MusicVolume = 0.32f;
        private const float MusicFadeOut = 0.6f;
        private const float MusicFadeIn = 1.2f;
        private const float MusicDuckSpeed = 1.5f;

        private static AudioManager instance;

        private AudioSource[] sources;
        private SoundBank bank;
        private float masterVolume = 1f;
        private float pitchVariation = 0.04f;
        private int next;
        private bool musicMuted;
        private bool soundMuted;
        private AudioSource musicSource;
        private MusicId wantedMusic;
        private MusicId playingMusic;
        private float musicLevel;
        private float duck = 1f;
        private float duckTarget = 1f;
        private readonly AudioClip[] musicClips = new AudioClip[4];

        public static event Action<bool> MuteChanged;

        /// <summary>True when both the music and the sound effects are off (what the quick sound buttons show).</summary>
        public static bool Muted => instance != null && instance.musicMuted && instance.soundMuted;

        public static bool MusicMuted => instance != null && instance.musicMuted;

        public static bool SoundMuted => instance != null && instance.soundMuted;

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

            manager.musicSource = go.AddComponent<AudioSource>();
            manager.musicSource.playOnAwake = false;
            manager.musicSource.spatialBlend = 0f;
            manager.musicSource.loop = true;
            manager.musicSource.volume = 0f;

            if (PlayerPrefs.HasKey(MusicMuteKey) || PlayerPrefs.HasKey(SoundMuteKey))
            {
                manager.musicMuted = PlayerPrefs.GetInt(MusicMuteKey, 0) == 1;
                manager.soundMuted = PlayerPrefs.GetInt(SoundMuteKey, 0) == 1;
            }
            else
            {
                // The old single switch turned both off.
                var legacy = PlayerPrefs.GetInt(MuteKey, 0) == 1;
                manager.musicMuted = legacy;
                manager.soundMuted = legacy;
            }

            instance = manager;
            return manager;
        }

        /// <summary>Starts a background track (fading the old one out first). Asking for the track already playing does nothing.</summary>
        public static void PlayMusic(MusicId id)
        {
            if (instance != null)
            {
                instance.wantedMusic = id;
            }
        }

        /// <summary>Lowers the music (1 = normal, 0.3 = quiet) so a jingle can be heard. Fades smoothly.</summary>
        public static void DuckMusic(float level)
        {
            if (instance != null)
            {
                instance.duckTarget = Mathf.Clamp01(level);
            }
        }

        private AudioClip MusicClip(MusicId id)
        {
            if (id == MusicId.None)
            {
                return null;
            }

            var index = (int)id;
            if (musicClips[index] == null)
            {
                var name = id == MusicId.Menu ? "music_menu_loop" : id == MusicId.Hard ? "music_hard_loop" : "music_game_loop";
                musicClips[index] = Resources.Load<AudioClip>("Music/" + name);
            }

            return musicClips[index];
        }

        private void Update()
        {
            if (musicSource == null)
            {
                return;
            }

            var dt = Time.unscaledDeltaTime;
            duck = Mathf.MoveTowards(duck, duckTarget, MusicDuckSpeed * dt);
            if (playingMusic != wantedMusic)
            {
                // Fade the current track out, then switch.
                musicLevel = Mathf.MoveTowards(musicLevel, 0f, dt / MusicFadeOut);
                if (musicLevel <= 0.001f)
                {
                    musicSource.Stop();
                    musicSource.clip = MusicClip(wantedMusic);
                    playingMusic = wantedMusic;
                    if (musicSource.clip != null)
                    {
                        musicSource.loop = true;
                        musicSource.Play();
                    }
                }
            }
            else
            {
                var target = musicMuted || playingMusic == MusicId.None ? 0f : 1f;
                musicLevel = Mathf.MoveTowards(musicLevel, target, dt / (target > musicLevel ? MusicFadeIn : MusicFadeOut));
            }

            musicSource.volume = musicLevel * duck * MusicVolume * masterVolume;
        }

        /// <summary>Turns the music and the sound effects on or off together (the quick sound buttons).</summary>
        public static void SetMuted(bool value)
        {
            if (instance == null || (instance.musicMuted == value && instance.soundMuted == value))
            {
                return;
            }

            instance.musicMuted = value;
            instance.soundMuted = value;
            instance.SaveMute();
        }

        public static void SetMusicMuted(bool value)
        {
            if (instance == null || instance.musicMuted == value)
            {
                return;
            }

            instance.musicMuted = value;
            instance.SaveMute();
        }

        public static void SetSoundMuted(bool value)
        {
            if (instance == null || instance.soundMuted == value)
            {
                return;
            }

            instance.soundMuted = value;
            instance.SaveMute();
        }

        private void SaveMute()
        {
            PlayerPrefs.SetInt(MusicMuteKey, musicMuted ? 1 : 0);
            PlayerPrefs.SetInt(SoundMuteKey, soundMuted ? 1 : 0);
            PlayerPrefs.Save();
            MuteChanged?.Invoke(musicMuted && soundMuted);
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
            if (soundMuted || bank == null)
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
