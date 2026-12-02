using System;
using System.Collections;
using UnityEngine;

namespace Game.Fx
{
    public static class Tween
    {
        public static Coroutine Run(MonoBehaviour owner, float duration, EaseType ease, Action<float> update, Action done = null, bool unscaled = false, float delay = 0f)
        {
            if (owner == null || !owner.isActiveAndEnabled)
            {
                return null;
            }

            return owner.StartCoroutine(Routine(duration, ease, update, done, unscaled, delay));
        }

        public static void Stop(MonoBehaviour owner, ref Coroutine coroutine)
        {
            if (coroutine != null && owner != null)
            {
                owner.StopCoroutine(coroutine);
            }

            coroutine = null;
        }

        public static float Delta(bool unscaled)
        {
            return unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
        }

        private static IEnumerator Routine(float duration, EaseType ease, Action<float> update, Action done, bool unscaled, float delay)
        {
            var wait = delay;
            while (wait > 0f)
            {
                wait -= Delta(unscaled);
                yield return null;
            }

            if (duration > 0f)
            {
                var t = 0f;
                while (t < 1f)
                {
                    t += Delta(unscaled) / duration;
                    update?.Invoke(Ease.Evaluate(ease, t));
                    yield return null;
                }
            }

            update?.Invoke(Ease.Evaluate(ease, 1f));
            done?.Invoke();
        }
    }
}
