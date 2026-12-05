using System;
using System.Collections;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public static class Tween
    {
        private const float MinDuration = 0.01f;

        public static IEnumerator Run(float from, float to, float duration, EaseType easing, Action<float> onUpdate, Action onComplete = null)
        {
            float time = 0f;
            float length = Mathf.Max(0f, duration);
            while (time < length)
            {
                time += Time.unscaledDeltaTime;
                float t = Easing.Evaluate(easing, Mathf.Clamp01(time / length));
                onUpdate?.Invoke(from + (to - from) * t);
                yield return null;
            }
            onUpdate?.Invoke(to);
            onComplete?.Invoke();
        }

        public static IEnumerator Punch(float duration, Action<float> onUpdate)
        {
            float time = 0f;
            float length = Mathf.Max(MinDuration, duration);
            while (time < length)
            {
                time += Time.unscaledDeltaTime;
                onUpdate?.Invoke(Easing.Punch(Mathf.Clamp01(time / length)));
                yield return null;
            }
            onUpdate?.Invoke(0f);
        }

        public static IEnumerator Delay(float seconds)
        {
            float time = 0f;
            while (time < seconds)
            {
                time += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        public static void Restart(MonoBehaviour host, ref Coroutine routine, IEnumerator next)
        {
            if (host == null)
            {
                return;
            }
            if (routine != null)
            {
                host.StopCoroutine(routine);
            }
            routine = host.isActiveAndEnabled ? host.StartCoroutine(next) : null;
        }
    }
}
