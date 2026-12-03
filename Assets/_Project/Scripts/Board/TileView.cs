using System;
using System.Collections;
using Game.Core;
using Game.Fx;
using UnityEngine;

namespace Game.Board
{
    public sealed class TileView : MonoBehaviour
    {
        public const int PartShadow = 0;
        public const int PartBase = 1;
        public const int PartFace = 2;
        public const int PartFlash = 3;
        // How solid the ice cover looks (1 = fully opaque). Lower it to see the fruit through the ice more clearly.
        private const float IceOpacity = 0.5f;

        public const int PartIce = 3; // shares the top slot with the flash: ice sits in front of the face

        private SpriteRenderer shadowRenderer;
        private SpriteRenderer baseRenderer;
        private SpriteRenderer faceRenderer;
        private SpriteRenderer flashRenderer;
        private SpriteRenderer iceRenderer;
        private Sprite realFace;
        private Sprite hiddenFace;
        private bool covered;
        private float iceFade = 1f;
        private Coroutine melting;
        private Color blockedTint;
        private Color shadowColor;
        private float fadeDuration;
        private float blend;
        private float opacity = 1f;
        private float worldSize;
        private float faceFill;
        private float squashDuration;
        private float flyDuration;
        private float bounceDuration;
        private float shiftDuration;
        private float flashDuration;
        private Coroutine motion;
        private Coroutine fading;
        private Coroutine flashing;
        private Vector3 flightTarget;

        public BoardTile Tile { get; private set; }
        public int SortingOrder { get; private set; }
        public bool IsFlying { get; private set; }

        public static TileView Create(Transform parent, BoardTile tile, Sprite baseSprite, Sprite faceSprite, Sprite shadowSprite, float tileWorldSize, GameConfig config)
        {
            var go = new GameObject("Tile_" + tile.Id);
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<TileView>();
            view.Setup(tile, baseSprite, faceSprite, shadowSprite, tileWorldSize, config);
            return view;
        }

        private void Setup(BoardTile tile, Sprite baseSprite, Sprite faceSprite, Sprite shadowSprite, float tileWorldSize, GameConfig config)
        {
            Tile = tile;
            worldSize = tileWorldSize;
            blockedTint = config.BlockedTint;
            shadowColor = config.ShadowColor;
            fadeDuration = config.BlockedFadeDuration;
            squashDuration = config.SquashDuration;
            flyDuration = config.FlyDuration;
            bounceDuration = config.LandBounceDuration;
            shiftDuration = config.ShiftDuration;
            flashDuration = config.OpenFlashDuration;

            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
            shadowGo.transform.localPosition = new Vector3(config.ShadowOffset.x * tileWorldSize, config.ShadowOffset.y * tileWorldSize, 0f);
            shadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = shadowSprite;
            shadowRenderer.color = shadowColor;
            FitTo(shadowGo.transform, shadowSprite, tileWorldSize * config.ShadowScale / SpriteFactory.BlobCoreRatio);

            var baseGo = new GameObject("Base");
            baseGo.transform.SetParent(transform, false);
            baseRenderer = baseGo.AddComponent<SpriteRenderer>();
            baseRenderer.sprite = baseSprite;
            FitTo(baseGo.transform, baseSprite, tileWorldSize);

            var faceGo = new GameObject("Face");
            faceGo.transform.SetParent(transform, false);
            faceGo.transform.localPosition = new Vector3(0f, config.FaceOffsetY * tileWorldSize, 0f);
            faceRenderer = faceGo.AddComponent<SpriteRenderer>();
            faceRenderer.sprite = faceSprite;
            realFace = faceSprite;
            hiddenFace = tile.Kind == Game.Level.TileKind.Hidden ? MechanicArt.Get(MechanicArt.HiddenFace) : null;
            faceFill = config.FaceFill;
            FitTo(faceGo.transform, faceSprite, tileWorldSize * faceFill);

            var flashGo = new GameObject("Flash");
            flashGo.transform.SetParent(transform, false);
            flashRenderer = flashGo.AddComponent<SpriteRenderer>();
            flashRenderer.sprite = baseSprite;
            flashRenderer.color = new Color(1f, 1f, 1f, 0f);
            // Only drawn while a flash is playing; an invisible renderer still costs a draw call per tile.
            flashRenderer.enabled = false;
            FitTo(flashGo.transform, baseSprite, tileWorldSize);

            if (tile.Kind == Game.Level.TileKind.Ice)
            {
                var iceSprite = MechanicArt.Get(MechanicArt.IceOverlay);
                if (iceSprite != null)
                {
                    var iceGo = new GameObject("Ice");
                    iceGo.transform.SetParent(transform, false);
                    iceRenderer = iceGo.AddComponent<SpriteRenderer>();
                    iceRenderer.sprite = iceSprite;
                    FitTo(iceGo.transform, iceSprite, tileWorldSize * 1.03f);
                    iceRenderer.enabled = tile.IsFrozen;
                }
            }

            SetBlocked(tile.IsCovered, true);
        }

        /// <summary>Shows the ice cover while the tile is frozen and melts it away when it thaws.</summary>
        public void SetFrozen(bool frozen, bool instant = false)
        {
            if (iceRenderer == null)
            {
                return;
            }

            if (melting != null)
            {
                StopCoroutine(melting);
                melting = null;
            }

            if (frozen)
            {
                iceFade = 1f;
                iceRenderer.transform.localScale = IceBaseScale();
                iceRenderer.enabled = true;
                ApplyColors();
                return;
            }

            if (!iceRenderer.enabled)
            {
                return;
            }

            if (instant || !isActiveAndEnabled)
            {
                iceRenderer.enabled = false;
                return;
            }

            melting = StartCoroutine(MeltRoutine());
            Flash();
        }

        private Vector3 IceBaseScale()
        {
            var size = iceRenderer.sprite.bounds.size;
            var largest = Mathf.Max(size.x, size.y);
            var scale = largest > 0f ? worldSize * 1.03f / largest : 1f;
            return new Vector3(scale, scale, 1f);
        }

        private IEnumerator MeltRoutine()
        {
            var baseScale = IceBaseScale();
            var t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.4f;
                var u = Mathf.Clamp01(t);
                iceFade = 1f - Ease.Evaluate(EaseType.OutQuad, u);
                iceRenderer.transform.localScale = baseScale * (1f + 0.18f * u);
                ApplyColors();
                yield return null;
            }

            iceFade = 1f;
            iceRenderer.enabled = false;
            iceRenderer.transform.localScale = baseScale;
            melting = null;
        }

        private void UpdateFace()
        {
            var showHidden = hiddenFace != null && covered;
            var sprite = showHidden ? hiddenFace : realFace;
            if (faceRenderer.sprite != sprite)
            {
                faceRenderer.sprite = sprite;
                FitTo(faceRenderer.transform, sprite, worldSize * faceFill);
            }
        }

        private static void FitTo(Transform target, Sprite sprite, float worldSize)
        {
            if (sprite == null)
            {
                return;
            }

            var size = sprite.bounds.size;
            var largest = Mathf.Max(size.x, size.y);
            if (largest <= 0f)
            {
                return;
            }

            var scale = worldSize / largest;
            target.localScale = new Vector3(scale, scale, 1f);
        }

        public void SetBlocked(bool blocked, bool instant = false)
        {
            covered = blocked;
            UpdateFace();
            var target = blocked ? 1f : 0f;
            if (fading != null)
            {
                StopCoroutine(fading);
                fading = null;
            }

            if (instant || fadeDuration <= 0f || !isActiveAndEnabled)
            {
                blend = target;
                ApplyColors();
                return;
            }

            if (Mathf.Approximately(blend, target))
            {
                return;
            }

            if (!blocked)
            {
                Flash();
            }

            fading = StartCoroutine(FadeRoutine(target));
        }

        private IEnumerator FadeRoutine(float target)
        {
            var start = blend;
            var t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / fadeDuration;
                blend = Mathf.Lerp(start, target, Ease.InOutSine(Mathf.Clamp01(t)));
                ApplyColors();
                yield return null;
            }

            blend = target;
            ApplyColors();
            fading = null;
        }

        private void ApplyColors()
        {
            var color = Color.Lerp(Color.white, blockedTint, blend);
            color.a = opacity;
            baseRenderer.color = color;
            faceRenderer.color = color;
            var shadow = shadowColor;
            shadow.a *= opacity;
            shadowRenderer.color = shadow;
            if (iceRenderer != null)
            {
                iceRenderer.color = new Color(1f, 1f, 1f, IceOpacity * opacity * iceFade);
            }
        }

        private void Flash()
        {
            if (flashing != null)
            {
                StopCoroutine(flashing);
            }

            flashing = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            var t = 0f;
            var duration = Mathf.Max(0.01f, flashDuration);
            var baseScale = transform.localScale.x;
            flashRenderer.enabled = true;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                var u = Mathf.Clamp01(t);
                flashRenderer.color = new Color(1f, 1f, 1f, 0.9f * (1f - Ease.Evaluate(EaseType.OutQuad, u)));
                if (motion == null)
                {
                    var s = baseScale * (1f + 0.07f * Mathf.Sin(u * Mathf.PI));
                    transform.localScale = new Vector3(s, s, 1f);
                }

                yield return null;
            }

            flashRenderer.color = new Color(1f, 1f, 1f, 0f);
            flashRenderer.enabled = false;
            if (motion == null)
            {
                transform.localScale = new Vector3(baseScale, baseScale, 1f);
            }

            flashing = null;
        }

        public void SetSortingOrder(int order)
        {
            SortingOrder = order;
            shadowRenderer.sortingOrder = order + PartShadow;
            baseRenderer.sortingOrder = order + PartBase;
            faceRenderer.sortingOrder = order + PartFace;
            flashRenderer.sortingOrder = order + PartFlash;
            if (iceRenderer != null)
            {
                iceRenderer.sortingOrder = order + PartIce;
            }
        }

        private void StopMotion()
        {
            if (motion != null)
            {
                StopCoroutine(motion);
                motion = null;
            }

            IsFlying = false;
        }

        public void SetFace(Sprite sprite)
        {
            realFace = sprite;
            UpdateFace();
        }

        public void Highlight()
        {
            if (isActiveAndEnabled)
            {
                Flash();
            }
        }

        public void PlayIntro(float delay, float dropHeight, float duration, Action onLand)
        {
            StopMotion();
            var target = transform.position;
            var baseScale = transform.localScale.x;
            transform.localScale = Vector3.zero;
            opacity = 0f;
            ApplyColors();
            motion = StartCoroutine(IntroRoutine(target, baseScale, delay, dropHeight, duration, onLand));
        }

        private IEnumerator IntroRoutine(Vector3 target, float baseScale, float delay, float dropHeight, float duration, Action onLand)
        {
            var wait = delay;
            while (wait > 0f)
            {
                wait -= Time.deltaTime;
                yield return null;
            }

            var start = target + Vector3.up * dropHeight;
            var t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                var u = Mathf.Clamp01(t);
                transform.position = Vector3.LerpUnclamped(start, target, Ease.OutBack(u));
                var s = baseScale * Mathf.Lerp(0.8f, 1f, Ease.OutCubic(u));
                transform.localScale = new Vector3(s, s, 1f);
                opacity = Mathf.Clamp01(u * 5f);
                ApplyColors();
                yield return null;
            }

            transform.position = target;
            transform.localScale = new Vector3(baseScale, baseScale, 1f);
            opacity = 1f;
            ApplyColors();
            motion = null;
            onLand?.Invoke();
        }

        public void FlyTo(Vector3 target, float scale, Action onLanded)
        {
            StopMotion();
            flightTarget = target;
            IsFlying = true;
            motion = StartCoroutine(FlyRoutine(scale, onLanded));
        }

        private IEnumerator FlyRoutine(float scale, Action onLanded)
        {
            var baseScale = transform.localScale.x;
            var t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, squashDuration);
                var k = Ease.OutCubic(Mathf.Clamp01(t));
                transform.localScale = new Vector3(baseScale * (1f + 0.16f * k), baseScale * (1f - 0.14f * k), 1f);
                yield return null;
            }

            var start = transform.position;
            var side = flightTarget.x >= start.x ? -1f : 1f;
            t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / flyDuration;
                var u = Mathf.Clamp01(t);
                var e = Mathf.Lerp(Ease.InOutSine(u), Ease.OutCubic(u), 0.55f);
                var distance = Vector3.Distance(start, flightTarget);
                var control = (start + flightTarget) * 0.5f + Vector3.up * (worldSize * 0.7f + distance * 0.12f);
                var a = 1f - e;
                transform.position = a * a * start + 2f * a * e * control + e * e * flightTarget;
                var arc = Mathf.Sin(u * Mathf.PI);
                var s = Mathf.Lerp(baseScale, scale, e) * (1f + 0.16f * arc);
                var stretch = 1f - 0.08f * arc;
                transform.localScale = new Vector3(s * stretch, s / stretch, 1f);
                transform.rotation = Quaternion.Euler(0f, 0f, side * 13f * arc);
                yield return null;
            }

            transform.position = flightTarget;
            transform.rotation = Quaternion.identity;
            IsFlying = false;
            onLanded?.Invoke();

            t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, bounceDuration);
                var u = Mathf.Clamp01(t);
                var squash = Mathf.Sin(u * Mathf.PI * 2.5f) * (1f - u) * (1f - u) * 0.2f;
                transform.localScale = new Vector3(scale * (1f + squash), scale * (1f - squash), 1f);
                yield return null;
            }

            transform.localScale = new Vector3(scale, scale, 1f);
            motion = null;
        }

        public void ShiftTo(Vector3 target, float scale, float delay = 0f)
        {
            if (IsFlying)
            {
                flightTarget = target;
                return;
            }

            if (Vector3.SqrMagnitude(transform.position - target) < 0.00001f && delay <= 0f && motion == null)
            {
                return;
            }

            MoveTo(target, scale, shiftDuration, EaseType.OutCubic, delay, null);
        }

        public void MoveTo(Vector3 target, float scale, float duration, EaseType ease, float delay, Action onDone)
        {
            StopMotion();
            motion = StartCoroutine(MoveRoutine(target, scale, duration, ease, delay, onDone));
        }

        private IEnumerator MoveRoutine(Vector3 target, float scale, float duration, EaseType ease, float delay, Action onDone)
        {
            var wait = delay;
            while (wait > 0f)
            {
                wait -= Time.deltaTime;
                yield return null;
            }

            var startPos = transform.position;
            var startScale = transform.localScale.x;
            var t = 0f;
            while (t < 1f && duration > 0f)
            {
                t += Time.deltaTime / duration;
                var k = Ease.Evaluate(ease, t);
                transform.position = Vector3.LerpUnclamped(startPos, target, k);
                var s = Mathf.LerpUnclamped(startScale, scale, k);
                transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            transform.position = target;
            transform.localScale = new Vector3(scale, scale, 1f);
            motion = null;
            onDone?.Invoke();
        }

        public void PopOut(float duration, Action onBurst, Action onDone)
        {
            StopMotion();
            motion = StartCoroutine(PopRoutine(duration, onBurst, onDone));
        }

        private IEnumerator PopRoutine(float duration, Action onBurst, Action onDone)
        {
            var startScale = transform.localScale.x;
            var grow = duration * 0.4f;
            var t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / grow;
                var s = startScale * Mathf.Lerp(1f, 1.3f, Ease.OutCubic(Mathf.Clamp01(t)));
                transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            onBurst?.Invoke();
            t = 0f;
            var peak = startScale * 1.3f;
            while (t < 1f)
            {
                t += Time.deltaTime / (duration - grow);
                var k = Ease.Evaluate(EaseType.InBack, Mathf.Clamp01(t));
                var s = Mathf.Max(0f, peak * (1f - k));
                transform.localScale = new Vector3(s, s, 1f);
                opacity = 1f - Mathf.Clamp01(t) * 0.5f;
                ApplyColors();
                yield return null;
            }

            motion = null;
            onDone?.Invoke();
            Destroy(gameObject);
        }

        public void Wobble()
        {
            if (!isActiveAndEnabled || motion != null)
            {
                return;
            }

            motion = StartCoroutine(WobbleRoutine());
        }

        private IEnumerator WobbleRoutine()
        {
            var origin = transform.position;
            var phase = UnityEngine.Random.value * 6f;
            var t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.6f;
                var u = Mathf.Clamp01(t);
                var amp = (1f - u) * (1f - u);
                transform.position = origin + new Vector3(Mathf.Sin(u * 38f + phase) * 0.07f * amp, 0f, 0f);
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(u * 30f + phase) * 7f * amp);
                yield return null;
            }

            transform.position = origin;
            transform.rotation = Quaternion.identity;
            motion = null;
        }
    }
}
