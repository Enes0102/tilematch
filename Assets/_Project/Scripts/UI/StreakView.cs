using System;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The streak page (opened from the streak capsule in the menu): a big flame, the number of days, the days of this week
    /// that are part of the streak, and a line saying what to do next.
    /// </summary>
    public sealed class StreakView : FullScreenView
    {
        private static readonly string[] DayNames = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };

        private RectTransform flameLit;
        private RectTransform flameDim;
        private TextMeshProUGUI countLabel;
        private TextMeshProUGUI message;
        private readonly TextMeshProUGUI[] dayLabels = new TextMeshProUGUI[7];
        private readonly Image[] rings = new Image[7];
        private readonly Image[] faces = new Image[7];
        private readonly RectTransform[] dotFlames = new RectTransform[7];

        public event Action CloseClicked;

        public static StreakView Create(RectTransform parent)
        {
            var view = CreateRoot<StreakView>(parent, "Streak", null, true);
            var root = (RectTransform)view.transform;

            var content = UiKit.Rect("Content", root);
            UiKit.Stretch(content);
            content.gameObject.AddComponent<SafeAreaFitter>();

            var close = PageKit.Header(content, "Streak");
            close.Clicked += () => view.CloseClicked?.Invoke();

            var top = new Vector2(0.5f, 1f);
            var middle = new Vector2(0.5f, 0.5f);

            // The flame stands on a soft shadow; the lit one burns once today's win is in, the grey one waits.
            var shadow = UiKit.Img(content, "FlameShadow", UiSprites.SoftShadow, new Color(0.08f, 0f, 0.03f, 0.5f));
            UiKit.Place(shadow.rectTransform, top, new Vector2(460f, 90f), new Vector2(0f, -1010f));
            view.flameLit = GameIcons.FlameIcon(content, "FlameLit", 560f, true);
            UiKit.Place(view.flameLit, top, new Vector2(560f, 560f), new Vector2(0f, -690f));
            view.flameDim = GameIcons.FlameIcon(content, "FlameDim", 560f, false);
            UiKit.Place(view.flameDim, top, new Vector2(560f, 560f), new Vector2(0f, -690f));

            view.countLabel = UiKit.Label(content, "Count", "0 Day Streak", 108f, Color.white, PageKit.Maroon, 0.3f, true, true);
            UiKit.Place(view.countLabel.rectTransform, top, new Vector2(1000f, 160f), new Vector2(0f, -1130f));

            // Monday to Sunday: a letter row over a row of round marks.
            for (var i = 0; i < 7; i++)
            {
                var x = (i - 3) * 138f;
                var day = UiKit.Label(content, "Day" + i, DayNames[i], 44f, Palette.Cream, PageKit.Maroon, 0.2f, false, true);
                UiKit.Place(day.rectTransform, top, new Vector2(130f, 60f), new Vector2(x, -1285f));
                view.dayLabels[i] = day;

                var dot = UiKit.Rect("Dot" + i, content);
                UiKit.Place(dot, top, new Vector2(112f, 112f), new Vector2(x, -1385f));
                view.rings[i] = UiKit.Img(dot, "Ring", UiSprites.Circle, PageKit.GoldDark, 1f, false);
                UiKit.Stretch(view.rings[i].rectTransform);
                view.faces[i] = UiKit.Img(dot, "Face", UiSprites.Circle, PageKit.Maroon, 1f, false);
                UiKit.Stretch(view.faces[i].rectTransform, 6, 6, 6, 8);
                view.dotFlames[i] = GameIcons.FlameIcon(dot, "Flame", 84f, true);
                UiKit.Place(view.dotFlames[i], middle, new Vector2(84f, 84f), new Vector2(0f, 2f));
            }

            view.message = UiKit.Label(content, "Message", string.Empty, 54f, Palette.Cream, PageKit.Maroon, 0.2f, true);
            UiKit.Place(view.message.rectTransform, top, new Vector2(1000f, 200f), new Vector2(0f, -1600f));

            var button = UiKit.Button(content, "Close", new Vector2(600f, 150f), Palette.Orange, "Close", 84f, null, false, true);
            UiKit.Place(button.Root, new Vector2(0.5f, 0f), new Vector2(600f, 150f), new Vector2(0f, 230f));
            button.Clicked += () => view.CloseClicked?.Invoke();
            return view;
        }

        /// <summary>Fills the page. <paramref name="week"/> says which days (Monday first) are part of the streak.</summary>
        public void Show(int streak, bool wonToday, bool[] week, int todayIndex)
        {
            var burning = streak > 0 && wonToday;
            flameLit.gameObject.SetActive(burning);
            flameDim.gameObject.SetActive(!burning);
            countLabel.SetText("{0} Day Streak", streak);

            for (var i = 0; i < 7; i++)
            {
                var done = week != null && i < week.Length && week[i];
                var today = i == todayIndex;
                dotFlames[i].gameObject.SetActive(done);
                faces[i].color = done ? PageKit.Gold : PageKit.Maroon;
                rings[i].color = done ? PageKit.GoldDark : today ? PageKit.Gold : Palette.Hex("9B4A63");
                dayLabels[i].color = today ? PageKit.Gold : Palette.Cream;
            }

            if (streak <= 0)
            {
                message.SetText("Win a level to start\nyour streak!");
            }
            else if (!wonToday)
            {
                message.SetText("Win a level today to keep\nyour streak going!");
            }
            else
            {
                message.SetText("Streak kept for today!\nCome back tomorrow.");
            }

            Open();
        }
    }
}
