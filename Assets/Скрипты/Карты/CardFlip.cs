using System;
using System.Collections;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class CardFlip
    {
        private const float MinHalfDuration = 0.01f;
        private const float EdgeAngle = 90f;

        private readonly MonoBehaviour host;
        private readonly float duration;
        private Coroutine routine;

        public CardFlip(MonoBehaviour host, float duration)
        {
            this.host = host;
            this.duration = duration;
        }

        public float Angle { get; private set; }
        public bool IsFlipping => routine != null;

        public Coroutine Play(Action atEdge)
        {
            Stop();
            routine = host.StartCoroutine(FlipRoutine(atEdge));
            return routine;
        }

        public void Stop()
        {
            if (routine != null)
            {
                host.StopCoroutine(routine);
                routine = null;
            }
            Angle = 0f;
        }

        private IEnumerator FlipRoutine(Action atEdge)
        {
            float half = Mathf.Max(MinHalfDuration, duration * 0.5f);
            yield return Rotate(0f, EdgeAngle, half);
            atEdge();
            yield return Rotate(-EdgeAngle, 0f, half);
            routine = null;
        }

        private IEnumerator Rotate(float from, float to, float time)
        {
            float elapsed = 0f;
            while (elapsed < time)
            {
                elapsed += Time.deltaTime;
                Angle = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / time)));
                yield return null;
            }
            Angle = to;
        }
    }
}
