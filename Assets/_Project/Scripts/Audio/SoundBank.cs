using UnityEngine;

namespace Game.Audio
{
    public enum SoundId
    {
        Tap,
        Land,
        Match,
        Star,
        Win,
        Lose,
        Button,
        Warning
    }

    [CreateAssetMenu(menuName = "Game/Sound Bank", fileName = "SoundBank")]
    public sealed class SoundBank : ScriptableObject
    {
        [SerializeField] private AudioClip tap;
        [SerializeField] private AudioClip land;
        [SerializeField] private AudioClip match;
        [SerializeField] private AudioClip star;
        [SerializeField] private AudioClip win;
        [SerializeField] private AudioClip lose;
        [SerializeField] private AudioClip button;
        [SerializeField] private AudioClip warning;

        public AudioClip Get(SoundId id)
        {
            switch (id)
            {
                case SoundId.Tap: return tap;
                case SoundId.Land: return land;
                case SoundId.Match: return match;
                case SoundId.Star: return star;
                case SoundId.Win: return win;
                case SoundId.Lose: return lose;
                case SoundId.Button: return button;
                case SoundId.Warning: return warning;
                default: return null;
            }
        }
    }
}
