using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>One profile picture: a gold-framed square with a fruit on a sky-blue ground.</summary>
    public sealed class AvatarView : MonoBehaviour
    {
        public Image Picture;

        public void Set(int index)
        {
            var face = AvatarKit.Face(index);
            Picture.sprite = face;
            Picture.enabled = face != null;
        }
    }

    /// <summary>Builds the profile pictures. The pictures are the fruit tiles of the game's own tile set.</summary>
    public static class AvatarKit
    {
        private static IReadOnlyList<Sprite> faces;

        public static int Count => faces != null ? faces.Count : 0;

        public static void SetFaces(IReadOnlyList<Sprite> list)
        {
            if (list != null && list.Count > 0)
            {
                faces = list;
            }
        }

        /// <summary>The fruit for a saved index (wraps around, never fails).</summary>
        public static Sprite Face(int index)
        {
            if (Count == 0)
            {
                return null;
            }

            return faces[((index % Count) + Count) % Count];
        }

        public static AvatarView Build(Transform parent, string name, float size, Vector2 anchor, Vector2 position)
        {
            var root = UiKit.Rect(name, parent);
            UiKit.Place(root, anchor, new Vector2(size, size), position);
            return Layers(root, size);
        }

        /// <summary>A pressable picture (the pictures in the menu corner and in the choice grid).</summary>
        public static PressButton BuildButton(Transform parent, string name, float size, Vector2 anchor, Vector2 position, out AvatarView view)
        {
            var root = UiKit.Rect(name, parent);
            UiKit.Place(root, anchor, new Vector2(size, size), position);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            var button = root.gameObject.AddComponent<PressButton>();

            var visual = UiKit.Rect("Visual", root);
            UiKit.Stretch(visual);
            var group = visual.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            view = Layers(visual, size);

            var disabled = UiKit.Rect("Disabled", visual);
            disabled.gameObject.SetActive(false);
            button.Setup(root, visual, group, disabled.gameObject, null, null);
            return button;
        }

        private static AvatarView Layers(RectTransform root, float size)
        {
            var view = root.gameObject.AddComponent<AvatarView>();
            var shadow = UiKit.Img(root, "Shadow", UiSprites.SoftShadow, new Color(0.1f, 0f, 0.04f, 0.35f));
            UiKit.Stretch(shadow.rectTransform, -8, -18, -8, 2);
            var rim = UiKit.Img(root, "Rim", UiSprites.Round, PageKit.GoldDark, 0.45f);
            UiKit.Stretch(rim.rectTransform);
            var gold = UiKit.Img(root, "Gold", UiSprites.RoundGradient, PageKit.Gold, 0.45f);
            UiKit.Stretch(gold.rectTransform, 4, 4, 4, 6);
            var inset = size * 0.07f;
            var sky = UiKit.Img(root, "Sky", UiSprites.RoundGradient, new Color(0.45f, 0.78f, 1f, 1f), 0.5f);
            UiKit.Stretch(sky.rectTransform, inset, inset, inset, inset);
            var picture = UiKit.Img(root, "Picture", null, Color.white, 1f, false);
            picture.preserveAspect = true;
            UiKit.Stretch(picture.rectTransform, size * 0.13f, size * 0.13f, size * 0.13f, size * 0.13f);
            view.Picture = picture;
            return view;
        }
    }
}
