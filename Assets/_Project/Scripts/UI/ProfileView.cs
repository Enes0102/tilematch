using System;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// The profile page: the player's picture, name and level, and three statistics (wins on the first try, the longest
    /// streak and the daily levels won).
    /// </summary>
    public sealed class ProfileView : FullScreenView
    {
        private TextMeshProUGUI nameLabel;
        private TextMeshProUGUI levelLabel;
        private readonly TextMeshProUGUI[] values = new TextMeshProUGUI[3];
        private AvatarView avatar;

        public event Action CloseClicked;

        public event Action EditClicked;

        public static ProfileView Create(RectTransform parent)
        {
            var view = CreateRoot<ProfileView>(parent, "Profile", null, true);
            var root = (RectTransform)view.transform;

            // Everything sits inside the safe area, so nothing hides behind a notch.
            var content = UiKit.Rect("Content", root);
            UiKit.Stretch(content);
            content.gameObject.AddComponent<SafeAreaFitter>();

            var close = PageKit.Header(content, "Profile");
            close.Clicked += () => view.CloseClicked?.Invoke();

            var top = new Vector2(0.5f, 1f);
            var middle = new Vector2(0.5f, 0.5f);

            // ---- Name card ----
            var card = PageKit.Card(content, "IdentityCard", top, new Vector2(1040f, 388f), new Vector2(0f, -523f));

            var avatarButton = AvatarKit.BuildButton(card, "Avatar", 250f, middle, new Vector2(-355f, -5f), out view.avatar);
            avatarButton.Clicked += () => view.EditClicked?.Invoke();

            var pen = UiKit.Button(card, "Edit", new Vector2(92f, 92f), Palette.Orange, null, 0f, PageKit.PenIcon, true);
            UiKit.Place(pen.Root, middle, new Vector2(92f, 92f), new Vector2(-450f, -100f));
            pen.Clicked += () => view.EditClicked?.Invoke();

            view.nameLabel = UiKit.Label(card, "Name", SaveData.DefaultName, 64f, PageKit.Brown, PageKit.Brown, 0f, false, true);
            view.nameLabel.alignment = TextAlignmentOptions.Left;
            view.nameLabel.enableAutoSizing = true;
            view.nameLabel.fontSizeMin = 34f;
            view.nameLabel.fontSizeMax = 64f;
            UiKit.Place(view.nameLabel.rectTransform, middle, new Vector2(420f, 110f), new Vector2(15f, 70f));

            // The level badge: a gold-edged crimson shield that hangs over the top of the card.
            var badge = UiKit.Rect("LevelBadge", card);
            UiKit.Place(badge, middle, new Vector2(215f, 210f), new Vector2(358f, 98f));
            var shieldGold = UiKit.Img(badge, "Gold", PageKit.Shield, PageKit.Gold, 1f, false);
            UiKit.Stretch(shieldGold.rectTransform);
            var shieldFace = UiKit.Img(badge, "Face", PageKit.Shield, Palette.Hex("B00B41"), 1f, false);
            UiKit.Place(shieldFace.rectTransform, middle, new Vector2(186f, 182f), new Vector2(0f, 2f));
            var levelWord = UiKit.Label(badge, "LevelWord", "Level", 38f, Palette.Cream, PinkDarkOutline, 0.2f, true);
            UiKit.Place(levelWord.rectTransform, middle, new Vector2(190f, 50f), new Vector2(0f, 58f));
            view.levelLabel = UiKit.Label(badge, "LevelNumber", "1", 82f, Color.white, PinkDarkOutline, 0.25f, true, true);
            UiKit.Place(view.levelLabel.rectTransform, middle, new Vector2(190f, 100f), new Vector2(0f, -10f));

            // ---- Statistics card ----
            var stats = PageKit.Card(content, "StatsCard", top, new Vector2(1000f, 461f), new Vector2(0f, -1050f));
            PageKit.PinkPlate(stats, "Plate", middle, new Vector2(650f, 118f), new Vector2(0f, 196f), "General Stats", 56f);

            var names = new[] { "First-Try\nWins", "Longest\nStreak", "Daily\nWins" };
            var xs = new[] { -330f, 0f, 330f };
            for (var i = 0; i < 3; i++)
            {
                RectTransform icon;
                if (i == 0)
                {
                    icon = GameIcons.Target(stats, "Icon" + i, 130f);
                }
                else if (i == 1)
                {
                    icon = GameIcons.FlameIcon(stats, "Icon" + i, 130f, true);
                }
                else
                {
                    var calendar = UiKit.Img(stats, "Icon" + i, GameIcons.Calendar, UiArt.IsArt(GameIcons.Calendar) ? Color.white : Palette.Orange, 1f, false);
                    calendar.preserveAspect = true;
                    icon = calendar.rectTransform;
                }

                UiKit.Place(icon, middle, new Vector2(130f, 130f), new Vector2(xs[i], 42f));

                var label = UiKit.Label(stats, "Name" + i, names[i], 42f, PageKit.Brown, PageKit.Brown, 0f, false);
                UiKit.Place(label.rectTransform, middle, new Vector2(300f, 110f), new Vector2(xs[i], -58f));

                PageKit.ValuePill(stats, "Pill" + i, new Vector2(250f, 76f), new Vector2(xs[i], -152f), out view.values[i]);
            }

            return view;
        }

        private static readonly Color PinkDarkOutline = PageKit.PinkDark;

        public void SetIdentity(string playerName, int avatarIndex)
        {
            nameLabel.text = playerName;
            avatar.Set(avatarIndex);
        }

        public void Show(string playerName, int avatarIndex, int level, int firstTryWins, int bestStreak, int dailyWins)
        {
            SetIdentity(playerName, avatarIndex);
            levelLabel.SetText("{0}", level);
            values[0].SetText("{0}", firstTryWins);
            values[1].SetText("{0}", bestStreak);
            values[2].SetText("{0}", dailyWins);
            Open();
        }
    }
}
