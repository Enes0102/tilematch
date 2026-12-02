using Game.Core;
using Game.UI;
using TMPro;
using UnityEngine;

namespace Game.Fx
{
    public sealed class FloatingTextPool : MonoBehaviour
    {
        private const float Duration = 0.95f;

        private RectTransform canvasRect;
        private Camera worldCamera;
        private TextMeshProUGUI[] labels;
        private float[] ages;
        private Vector2[] origins;
        private float[] sizes;
        private Color[] colors;
        private int cursor;

        public void Build(RectTransform parent, Camera camera, int count)
        {
            canvasRect = parent;
            worldCamera = camera;
            labels = new TextMeshProUGUI[count];
            ages = new float[count];
            origins = new Vector2[count];
            sizes = new float[count];
            colors = new Color[count];
            for (var i = 0; i < count; i++)
            {
                var label = UiKit.Label(parent, "Float" + i, string.Empty, 80f, Palette.Cream, Palette.ForestDark, 0.34f);
                label.gameObject.SetActive(false);
                labels[i] = label;
                ages[i] = -1f;
            }
        }

        public void Spawn(Vector3 world, int value, Color color, float fontSize)
        {
            var screen = worldCamera.WorldToScreenPoint(world);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, worldCamera, out var local))
            {
                return;
            }

            var i = cursor;
            cursor = (cursor + 1) % labels.Length;
            ages[i] = 0f;
            origins[i] = local;
            sizes[i] = fontSize;
            colors[i] = color;
            var label = labels[i];
            label.gameObject.SetActive(true);
            label.transform.SetAsLastSibling();
            label.fontSize = fontSize;
            label.color = color;
            label.SetText("+{0}", value);
            label.rectTransform.anchoredPosition = local;
            label.rectTransform.localScale = Vector3.one * 0.4f;
        }

        public void Clear()
        {
            if (labels == null)
            {
                return;
            }

            for (var i = 0; i < labels.Length; i++)
            {
                ages[i] = -1f;
                labels[i].gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (labels == null)
            {
                return;
            }

            for (var i = 0; i < labels.Length; i++)
            {
                if (ages[i] < 0f)
                {
                    continue;
                }

                ages[i] += Time.deltaTime;
                var u = ages[i] / Duration;
                if (u >= 1f)
                {
                    ages[i] = -1f;
                    labels[i].gameObject.SetActive(false);
                    continue;
                }

                var rect = labels[i].rectTransform;
                var rise = Ease.OutCubic(u) * 170f;
                rect.anchoredPosition = origins[i] + new Vector2(0f, rise);
                var pop = u < 0.25f ? Mathf.LerpUnclamped(0.4f, 1.1f, Ease.OutBack(u / 0.25f)) : Mathf.Lerp(1.1f, 1f, (u - 0.25f) * 3f);
                rect.localScale = Vector3.one * pop;
                var c = colors[i];
                c.a = u < 0.6f ? 1f : 1f - (u - 0.6f) / 0.4f;
                labels[i].color = c;
            }
        }
    }
}
