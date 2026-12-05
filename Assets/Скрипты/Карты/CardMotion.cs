using System.Collections;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class CardMotion
    {
        private const float MinShakeDuration = 0.01f;

        private readonly MonoBehaviour host;
        private readonly Transform target;
        private readonly TrailRenderer trail;
        private readonly float shakeDuration;
        private readonly float shakeDistance;
        private readonly float shakeFrequency;
        private Coroutine moveRoutine;
        private Coroutine shakeRoutine;

        public CardMotion(MonoBehaviour host, TrailRenderer trail, float shakeDuration, float shakeDistance, float shakeFrequency)
        {
            this.host = host;
            target = host.transform;
            this.trail = trail;
            this.shakeDuration = shakeDuration;
            this.shakeDistance = shakeDistance;
            this.shakeFrequency = shakeFrequency;
            if (trail != null)
            {
                trail.emitting = false;
            }
        }

        public bool IsMoving => moveRoutine != null;
        public float Flight { get; private set; }
        public float ShakeOffset { get; private set; }
        public EffectsSettings Effects { get; set; }

        public Coroutine MoveTo(Vector3 position, Quaternion rotation, Vector3 localScale, float duration)
        {
            if (moveRoutine != null)
            {
                host.StopCoroutine(moveRoutine);
            }
            moveRoutine = host.StartCoroutine(MoveRoutine(position, rotation, localScale, duration));
            return moveRoutine;
        }

        public void Shake()
        {
            if (shakeRoutine != null)
            {
                host.StopCoroutine(shakeRoutine);
            }
            shakeRoutine = host.StartCoroutine(ShakeRoutine());
        }

        private IEnumerator ShakeRoutine()
        {
            float time = 0f;
            float length = Mathf.Max(MinShakeDuration, shakeDuration);
            while (time < length)
            {
                time += Time.unscaledDeltaTime;
                float damp = 1f - Mathf.Clamp01(time / length);
                ShakeOffset = Mathf.Sin(time * shakeFrequency) * shakeDistance * damp;
                yield return null;
            }
            ShakeOffset = 0f;
            shakeRoutine = null;
        }

        private IEnumerator MoveRoutine(Vector3 position, Quaternion rotation, Vector3 localScale, float duration)
        {
            Vector3 startPosition = target.position;
            Quaternion startRotation = target.rotation;
            Vector3 startScale = target.localScale;
            float lean = Effects != null ? Effects.FlightLean : 0f;
            float direction = Mathf.Sign(position.x - startPosition.x);
            if (trail != null)
            {
                trail.Clear();
                trail.emitting = Effects != null && Effects.ShowsCardTrails;
            }
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float linear = Mathf.Clamp01(time / duration);
                float t = Mathf.SmoothStep(0f, 1f, linear);
                Flight = Mathf.Sin(linear * Mathf.PI);
                Quaternion leanRotation = Quaternion.Euler(0f, 0f, -direction * lean * Flight);
                target.SetPositionAndRotation(Vector3.Lerp(startPosition, position, t), Quaternion.Slerp(startRotation, rotation, t) * leanRotation);
                target.localScale = Vector3.Lerp(startScale, localScale, t);
                yield return null;
            }
            target.SetPositionAndRotation(position, rotation);
            target.localScale = localScale;
            Flight = 0f;
            if (trail != null)
            {
                trail.emitting = false;
            }
            moveRoutine = null;
        }
    }
}
