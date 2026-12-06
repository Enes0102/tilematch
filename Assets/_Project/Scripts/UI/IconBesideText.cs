using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Keeps an icon right beside a line of text. The text is measured when it is actually on screen (the moment the
    /// label becomes active, or when <see cref="Apply"/> is called after the text changed): measuring while a screen is
    /// still hidden gives a width of zero, which is what made icons sit on top of their text.
    /// </summary>
    public sealed class IconBesideText : MonoBehaviour
    {
        public RectTransform Icon;
        public TMP_Text Label;
        public float IconSize;
        public float Gap = 22f;

        /// <summary>Raises the icon a little above the row's middle line.</summary>
        public float IconLift;

        /// <summary>False: the text stays where it is and the icon goes to its left. True: icon and text are moved together so the pair is centred.</summary>
        public bool CentreGroup;

        /// <summary>For a centred pair: the height of the row, in canvas units.</summary>
        public float RowY;

        /// <summary>For a centred pair: the height of the text's rectangle.</summary>
        public float LabelHeight = 80f;

        private void OnEnable()
        {
            Apply();
        }

        public void Apply()
        {
            if (Icon == null || Label == null || !isActiveAndEnabled)
            {
                return;
            }

            var text = Label.text;
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            Label.ForceMeshUpdate();
            var width = Label.GetPreferredValues(text).x;
            var half = new Vector2(0.5f, 0.5f);
            if (CentreGroup)
            {
                var total = IconSize + Gap + width;
                var left = -total * 0.5f;
                Label.alignment = TextAlignmentOptions.Center;
                UiKit.Place(Icon, half, new Vector2(IconSize, IconSize), new Vector2(left + IconSize * 0.5f, RowY + IconLift));
                UiKit.Place(Label.rectTransform, half, new Vector2(width + 24f, LabelHeight), new Vector2(left + IconSize + Gap + width * 0.5f, RowY));
            }
            else
            {
                var x = Label.rectTransform.anchoredPosition.x - (width * 0.5f + Gap + IconSize * 0.5f);
                UiKit.Place(Icon, half, new Vector2(IconSize, IconSize), new Vector2(x, Label.rectTransform.anchoredPosition.y + IconLift));
            }
        }
    }
}
