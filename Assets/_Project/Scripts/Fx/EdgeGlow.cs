using Game.Core;
using Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Fx
{
    public sealed class EdgeGlow : MonoBehaviour
    {
        private static Color Warm => new Color(1f, 0.75f, 0.2f, 1f);
        private static Color Hot => new Color(1f, 0.92f, 0.45f, 1f);

        private Image image;
        private float target;
        private float current;
        private Color tint = Warm;

        public static EdgeGlow Create(RectTransform parent)
        {
            var rt = UiKit.Rect("EdgeGlow", parent);
            UiKit.Stretch(rt);
            var glow = rt.gameObject.AddComponent<EdgeGlow>();
            glow.image = rt.gameObject.AddComponent<Image>();
            glow.image.sprite = UiSprites.Vignette;
            glow.image.raycastTarget = false;
            glow.image.color = new Color(1f, 1f, 1f, 0f);
            return glow;
        }

        public void SetCombo(int combo)
        {
            if (combo < 5)
            {
                target = 0f;
                return;
            }

            var level = Mathf.Clamp01((combo - 4) / 8f);
            target = Mathf.Lerp(0.06f, 0.14f, level);
            tint = Color.Lerp(Warm, Hot, level);
        }

        private void Update()
        {
            current = Mathf.MoveTowards(current, target, Time.unscaledDeltaTime * (target > current ? 2.5f : 1.2f));
            var pulse = target > 0f ? 0.92f + 0.08f * Mathf.Sin(Time.unscaledTime * 3f) : 1f;
            var c = tint;
            c.a = current * pulse;
            image.color = c;
            image.enabled = current > 0.001f;
        }
    }
}
