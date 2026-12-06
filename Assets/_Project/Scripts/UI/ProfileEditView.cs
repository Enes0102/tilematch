using System;
using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>A small window for the player's name (typed) and picture (one of the game's fruits).</summary>
    public sealed class ProfileEditView : OverlayBase
    {
        private const int Columns = 5;
        private const float CellSize = 112f;
        private const float CellStep = 130f;

        private TMP_InputField input;
        private Image highlight;
        private bool gridBuilt;
        private int selected;
        private readonly List<RectTransform> cells = new List<RectTransform>();

        /// <summary>The player pressed Save: the cleaned-up name and the chosen picture.</summary>
        public event Action<string, int> Saved;

        public static ProfileEditView Create(RectTransform parent)
        {
            var view = CreateRoot<ProfileEditView>(parent, "ProfileEdit", new Vector2(900f, 1200f), 0.6f);
            var panel = view.Panel;
            var middle = new Vector2(0.5f, 0.5f);

            var ribbon = UiKit.Ribbon(panel, "Ribbon", new Vector2(700f, 168f), Palette.Orange, "Edit Profile", 76f);
            ribbon.anchoredPosition = new Vector2(0f, 640f);

            var closeButton = PageKit.RoundIconButton(panel, "Close", middle, new Vector2(408f, 560f), 96f, PageKit.CloseIcon);
            closeButton.Clicked += () => view.Close();

            var nameCaption = UiKit.Label(panel, "NameCaption", "Name", 48f, Palette.Forest, Palette.Forest, 0f, false);
            UiKit.Place(nameCaption.rectTransform, middle, new Vector2(400f, 64f), new Vector2(0f, 440f));

            // The name field: a cream capsule with a typed line in it.
            var field = UiKit.Rect("NameField", panel);
            UiKit.Place(field, middle, new Vector2(520f, 112f), new Vector2(0f, 335f));
            var hit = field.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            var rim = UiKit.SlicedArt(field, "Rim", UiSprites.Capsule, 112f, new Color(0.72f, 0.55f, 0.3f, 1f));
            var plate = UiKit.SlicedArt(field, "Plate", UiSprites.Capsule, 100f, new Color(1f, 0.97f, 0.9f, 1f));
            UiKit.Stretch(plate.rectTransform, 6, 6, 6, 8);
            var viewport = UiKit.Rect("Viewport", field);
            UiKit.Stretch(viewport, 36, 8, 36, 8);
            viewport.gameObject.AddComponent<RectMask2D>();
            var text = UiKit.Label(viewport, "Text", string.Empty, 58f, PageKit.Brown, PageKit.Brown, 0f, false);
            UiKit.Stretch(text.rectTransform);
            var placeholder = UiKit.Label(viewport, "Placeholder", "Your name", 58f, new Color(0.5f, 0.4f, 0.3f, 0.55f), PageKit.Brown, 0f, false);
            UiKit.Stretch(placeholder.rectTransform);

            view.input = field.gameObject.AddComponent<TMP_InputField>();
            view.input.targetGraphic = hit;
            view.input.textViewport = viewport;
            view.input.textComponent = text;
            view.input.placeholder = placeholder;
            view.input.characterLimit = SaveData.NameMaxLength;
            view.input.lineType = TMP_InputField.LineType.SingleLine;
            view.input.customCaretColor = true;
            view.input.caretColor = PageKit.Brown;

            var pictureCaption = UiKit.Label(panel, "PictureCaption", "Picture", 48f, Palette.Forest, Palette.Forest, 0f, false);
            UiKit.Place(pictureCaption.rectTransform, middle, new Vector2(400f, 64f), new Vector2(0f, 250f));

            var save = UiKit.Button(panel, "Save", new Vector2(560f, 130f), Palette.Orange, "Save", 80f, null, false, true);
            UiKit.Place(save.Root, middle, new Vector2(560f, 130f), new Vector2(0f, -510f));
            save.Clicked += () =>
            {
                view.Saved?.Invoke(SaveData.CleanName(view.input.text), view.selected);
                view.Close();
            };
            return view;
        }

        // The fruit choices are built the first time the window opens (the tile set is known by then).
        private void BuildGrid()
        {
            gridBuilt = true;
            var count = AvatarKit.Count;
            if (count == 0)
            {
                return;
            }

            var middle = new Vector2(0.5f, 0.5f);
            highlight = UiKit.Img(Panel, "Highlight", UiSprites.Round, new Color(1f, 0.95f, 0.45f, 1f), 0.45f);
            UiKit.Place(highlight.rectTransform, middle, new Vector2(CellStep, CellStep), Vector2.zero);

            for (var i = 0; i < count; i++)
            {
                var index = i;
                // Five to a row; a shorter last row is centred.
                var row = i / Columns;
                var inRow = Mathf.Min(Columns, count - row * Columns);
                var x = (i % Columns - (inRow - 1) * 0.5f) * CellStep;
                var y = 140f - row * CellStep;
                var button = AvatarKit.BuildButton(Panel, "Pick" + i, CellSize, middle, new Vector2(x, y), out var avatar);
                avatar.Set(i);
                button.Clicked += () => Select(index);
                cells.Add(button.Root);
            }
        }

        private void Select(int index)
        {
            selected = index;
            if (highlight != null && index >= 0 && index < cells.Count)
            {
                highlight.rectTransform.anchoredPosition = cells[index].anchoredPosition;
            }
        }

        public void Show(string playerName, int avatarIndex)
        {
            if (!gridBuilt)
            {
                BuildGrid();
            }

            input.text = playerName;
            Select(AvatarKit.Count > 0 ? ((avatarIndex % AvatarKit.Count) + AvatarKit.Count) % AvatarKit.Count : 0);
            Open();
        }
    }
}
