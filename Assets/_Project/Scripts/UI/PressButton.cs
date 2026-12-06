using System;
using Game.Audio;
using Game.Fx;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class PressButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
    {
        private RectTransform root;
        private RectTransform visual;
        private CanvasGroup group;
        private GameObject disabledOverlay;
        private Coroutine scaleRoutine;
        private Coroutine shakeRoutine;
        private bool pressed;
        private bool interactable = true;

        private Image sweep;
        private float forcedSweep = -1f;
        private float sweepInterval = 3.2f;
        private float sweepWidth;

        public event Action Clicked;
        public event Action Rejected;

        /// <summary>Freezes the light band at a point of its run (0 = start, 1 = end); a negative value lets it run on its own again. For screenshots.</summary>
        public void ForceSweep(float progress)
        {
            forcedSweep = progress;
        }

        /// <summary>A soft band of light that glides across the button every few seconds.</summary>
        public void EnableSweep(float interval = 3.2f)
        {
            if (sweep != null || visual == null)
            {
                return;
            }

            sweepInterval = interval;
            // The light is clipped to the button's own rounded shape (a mask made from the body picture), so it can run
            // across the whole button, from the very first to the very last point, without ever showing outside it.
            var mask = UiKit.Rect("SweepMask", visual);
            UiKit.Stretch(mask);
            var shape = mask.gameObject.AddComponent<Image>();
            shape.raycastTarget = false;
            var body = visual.Find("Body");
            var bodyImage = body != null ? body.GetComponent<Image>() : null;
            if (bodyImage != null)
            {
                shape.sprite = bodyImage.sprite;
                shape.type = bodyImage.type;
                shape.pixelsPerUnitMultiplier = bodyImage.pixelsPerUnitMultiplier;
            }

            var clip = mask.gameObject.AddComponent<Mask>();
            clip.showMaskGraphic = false;
            sweepWidth = root.rect.width + root.rect.height * 1.6f;
            sweep = UiKit.Img(mask, "Sweep", UiSprites.Streak, new Color(1f, 1f, 1f, 0.55f), 1f, false);
            UiKit.Place(sweep.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(root.rect.height * 0.9f, root.rect.height * 2.2f), new Vector2(-sweepWidth * 0.5f, 0f));
            sweep.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 22f);
            sweep.enabled = false;
        }

        private void Update()
        {
            if (sweep == null)
            {
                return;
            }

            var u = forcedSweep >= 0f ? forcedSweep : (Time.unscaledTime % sweepInterval) / 0.85f;
            if (u >= 1f)
            {
                sweep.enabled = false;
                return;
            }

            sweep.enabled = true;
            var x = Mathf.Lerp(-sweepWidth * 0.5f, sweepWidth * 0.5f, Ease.Evaluate(EaseType.InOutSine, u));
            sweep.rectTransform.anchoredPosition = new Vector2(x, 0f);
        }

        public TextMeshProUGUI Label { get; private set; }
        public Image Icon { get; private set; }
        public RectTransform Root => root;
        public bool PlaySound { get; set; } = true;

        public bool Interactable
        {
            get => interactable;
            set
            {
                interactable = value;
                if (disabledOverlay != null)
                {
                    disabledOverlay.SetActive(!value);
                }

                if (group != null)
                {
                    group.alpha = value ? 1f : 0.6f;
                }
            }
        }

        public void Setup(RectTransform rootRect, RectTransform visualRect, CanvasGroup canvasGroup, GameObject overlay, TextMeshProUGUI label, Image icon)
        {
            root = rootRect;
            visual = visualRect;
            group = canvasGroup;
            disabledOverlay = overlay;
            Label = label;
            Icon = icon;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!interactable)
            {
                return;
            }

            pressed = true;
            ScaleTo(0.9f, 0.07f, EaseType.OutQuad);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Release();
        }

        private void Release()
        {
            if (!pressed)
            {
                return;
            }

            pressed = false;
            ScaleTo(1f, 0.32f, EaseType.OutBack);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!interactable)
            {
                AudioManager.Play(SoundId.Button, 0.5f, 0.7f);
                Shake();
                Rejected?.Invoke();
                return;
            }

            if (PlaySound)
            {
                AudioManager.Play(SoundId.Button);
            }

            Clicked?.Invoke();
        }

        private void ScaleTo(float target, float duration, EaseType ease)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            Tween.Stop(this, ref scaleRoutine);
            var start = visual.localScale.x;
            scaleRoutine = Tween.Run(this, duration, ease, k =>
            {
                var s = Mathf.LerpUnclamped(start, target, k);
                visual.localScale = new Vector3(s, s, 1f);
            }, null, true);
        }

        public void Shake()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            Tween.Stop(this, ref shakeRoutine);
            shakeRoutine = Tween.Run(this, 0.38f, EaseType.Linear, k =>
            {
                var angle = Mathf.Sin(k * Mathf.PI * 6f) * (1f - k) * 9f;
                visual.localRotation = Quaternion.Euler(0f, 0f, angle);
            }, () => visual.localRotation = Quaternion.identity, true);
        }

        private void OnDisable()
        {
            pressed = false;
            scaleRoutine = null;
            shakeRoutine = null;
            if (visual != null)
            {
                visual.localScale = Vector3.one;
                visual.localRotation = Quaternion.identity;
            }
        }
    }
}
