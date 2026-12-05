using System;

namespace LieGame.Core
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
        InBack,
        OutBack,
        OutBounce
    }

    public static class Easing
    {
        private const float BackOvershoot = 1.70158f;

        public static float Evaluate(EaseType type, float t)
        {
            if (float.IsNaN(t) || t <= 0f)
            {
                return 0f;
            }
            if (t >= 1f)
            {
                return 1f;
            }
            switch (type)
            {
                case EaseType.InQuad:
                    return t * t;
                case EaseType.OutQuad:
                    return 1f - (1f - t) * (1f - t);
                case EaseType.InOutQuad:
                    return t < 0.5f ? 2f * t * t : 1f - MathF.Pow(-2f * t + 2f, 2f) / 2f;
                case EaseType.InCubic:
                    return t * t * t;
                case EaseType.OutCubic:
                    return 1f - MathF.Pow(1f - t, 3f);
                case EaseType.InOutCubic:
                    return t < 0.5f ? 4f * t * t * t : 1f - MathF.Pow(-2f * t + 2f, 3f) / 2f;
                case EaseType.InBack:
                    return (BackOvershoot + 1f) * t * t * t - BackOvershoot * t * t;
                case EaseType.OutBack:
                    return 1f + (BackOvershoot + 1f) * MathF.Pow(t - 1f, 3f) + BackOvershoot * MathF.Pow(t - 1f, 2f);
                case EaseType.OutBounce:
                    return OutBounce(t);
                default:
                    return t;
            }
        }

        public static float Punch(float t)
        {
            if (t <= 0f || t >= 1f)
            {
                return 0f;
            }
            return MathF.Sin(t * MathF.PI) * (1f - t);
        }

        private static float OutBounce(float t)
        {
            const float bounceScale = 7.5625f;
            const float bounceSpan = 2.75f;
            if (t < 1f / bounceSpan)
            {
                return bounceScale * t * t;
            }
            if (t < 2f / bounceSpan)
            {
                t -= 1.5f / bounceSpan;
                return bounceScale * t * t + 0.75f;
            }
            if (t < 2.5f / bounceSpan)
            {
                t -= 2.25f / bounceSpan;
                return bounceScale * t * t + 0.9375f;
            }
            t -= 2.625f / bounceSpan;
            return bounceScale * t * t + 0.984375f;
        }
    }
}
