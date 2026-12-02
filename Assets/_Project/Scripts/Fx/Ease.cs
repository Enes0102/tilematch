using UnityEngine;

namespace Game.Fx
{
    public enum EaseType
    {
        Linear,
        InQuad,
        OutQuad,
        InOutQuad,
        InCubic,
        OutCubic,
        InOutCubic,
        OutQuint,
        InSine,
        OutSine,
        InOutSine,
        InBack,
        OutBack,
        InOutBack,
        OutElastic,
        OutBounce
    }

    public static class Ease
    {
        private const float C1 = 1.70158f;
        private const float C2 = C1 * 1.525f;
        private const float C3 = C1 + 1f;
        private const float C4 = 2f * Mathf.PI / 3f;

        public static float Evaluate(EaseType type, float t)
        {
            t = Mathf.Clamp01(t);
            switch (type)
            {
                case EaseType.InQuad: return t * t;
                case EaseType.OutQuad: return 1f - (1f - t) * (1f - t);
                case EaseType.InOutQuad: return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
                case EaseType.InCubic: return t * t * t;
                case EaseType.OutCubic: return OutCubic(t);
                case EaseType.InOutCubic: return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
                case EaseType.OutQuint: return 1f - Mathf.Pow(1f - t, 5f);
                case EaseType.InSine: return 1f - Mathf.Cos(t * Mathf.PI * 0.5f);
                case EaseType.OutSine: return Mathf.Sin(t * Mathf.PI * 0.5f);
                case EaseType.InOutSine: return InOutSine(t);
                case EaseType.InBack: return C3 * t * t * t - C1 * t * t;
                case EaseType.OutBack: return OutBack(t);
                case EaseType.InOutBack:
                    return t < 0.5f
                        ? (Mathf.Pow(2f * t, 2f) * ((C2 + 1f) * 2f * t - C2)) * 0.5f
                        : (Mathf.Pow(2f * t - 2f, 2f) * ((C2 + 1f) * (t * 2f - 2f) + C2) + 2f) * 0.5f;
                case EaseType.OutElastic: return OutElastic(t);
                case EaseType.OutBounce: return OutBounce(t);
                default: return t;
            }
        }

        public static float OutCubic(float t)
        {
            var u = 1f - t;
            return 1f - u * u * u;
        }

        public static float InOutSine(float t)
        {
            return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
        }

        public static float OutBack(float t)
        {
            var u = t - 1f;
            return 1f + C3 * u * u * u + C1 * u * u;
        }

        public static float OutElastic(float t)
        {
            if (t <= 0f)
            {
                return 0f;
            }

            if (t >= 1f)
            {
                return 1f;
            }

            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * C4) + 1f;
        }

        public static float OutBounce(float t)
        {
            const float n1 = 7.5625f;
            const float d1 = 2.75f;
            if (t < 1f / d1)
            {
                return n1 * t * t;
            }

            if (t < 2f / d1)
            {
                t -= 1.5f / d1;
                return n1 * t * t + 0.75f;
            }

            if (t < 2.5f / d1)
            {
                t -= 2.25f / d1;
                return n1 * t * t + 0.9375f;
            }

            t -= 2.625f / d1;
            return n1 * t * t + 0.984375f;
        }
    }
}
