using System;
using Game.Audio;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>The settings page: switches for the music and for the sound effects.</summary>
    public sealed class SettingsView : FullScreenView
    {
        private PressButton musicButton;
        private PressButton soundButton;
        private GameObject musicOffMark;
        private GameObject soundOffMark;

        public event Action CloseClicked;

        public static SettingsView Create(RectTransform parent)
        {
            var view = CreateRoot<SettingsView>(parent, "Settings", null, true);
            var root = (RectTransform)view.transform;

            var content = UiKit.Rect("Content", root);
            UiKit.Stretch(content);
            content.gameObject.AddComponent<SafeAreaFitter>();

            var close = PageKit.Header(content, "Settings");
            close.Clicked += () => view.CloseClicked?.Invoke();

            var frame = PageKit.DarkFrame(content, "Switches", new Vector2(0.5f, 1f), new Vector2(1040f, 380f), new Vector2(0f, -540f));
            var middle = new Vector2(0.5f, 0.5f);
            var xs = new[] { -190f, 190f };
            var names = new[] { "Music", "Sound" };
            for (var i = 0; i < 2; i++)
            {
                var button = UiKit.Button(frame, names[i] + "Button", new Vector2(190f, 190f), Palette.MintDark, null, 0f, i == 0 ? PageKit.MusicOn : UiSprites.SoundOn, true);
                UiKit.Place(button.Root, middle, new Vector2(190f, 190f), new Vector2(xs[i], 38f));
                var label = UiKit.Label(frame, names[i] + "Label", names[i], 54f, Color.white, PageKit.Maroon, 0.24f, true);
                UiKit.Place(label.rectTransform, middle, new Vector2(300f, 70f), new Vector2(xs[i], -112f));
                // "Off" is the same picture with a bar across it (drawn in code over the clean icon).
                var offMark = PageKit.AddOffMark(button.Icon);
                if (i == 0)
                {
                    view.musicButton = button;
                    view.musicOffMark = offMark;
                    button.Clicked += () => AudioManager.SetMusicMuted(!AudioManager.MusicMuted);
                }
                else
                {
                    view.soundButton = button;
                    view.soundOffMark = offMark;
                    button.Clicked += () => AudioManager.SetSoundMuted(!AudioManager.SoundMuted);
                }
            }

            AudioManager.MuteChanged += view.OnMuteChanged;
            return view;
        }

        private void OnDestroy()
        {
            AudioManager.MuteChanged -= OnMuteChanged;
        }

        private void OnMuteChanged(bool muted)
        {
            Refresh();
        }

        private void Refresh()
        {
            musicButton.Icon.sprite = PageKit.MusicOn;
            musicOffMark.SetActive(AudioManager.MusicMuted);
            soundButton.Icon.sprite = UiSprites.SoundOn;
            soundOffMark.SetActive(AudioManager.SoundMuted);
        }

        public void Show()
        {
            Refresh();
            Open();
        }
    }
}
