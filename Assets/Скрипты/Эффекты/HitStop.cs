using UnityEngine;

namespace LieGame.Game
{
    public sealed class HitStop : MonoBehaviour
    {
        private const float MinTimeScale = 0.01f;

        private float freezeUntil;
        private float slowUntil;
        private float slowScale = 1f;
        private bool isOwning;
        private bool isPaused;

        public bool IsActive => isOwning;

        public bool Paused
        {
            get => isPaused;
            set
            {
                isPaused = value;
                Apply();
            }
        }

        private void Update()
        {
            if (isOwning || freezeUntil > Time.unscaledTime || slowUntil > Time.unscaledTime)
            {
                Apply();
            }
        }

        private void OnDisable()
        {
            isPaused = false;
            if (isOwning)
            {
                Time.timeScale = 1f;
                isOwning = false;
            }
        }

        public void Freeze(float duration)
        {
            if (duration <= 0f)
            {
                return;
            }
            freezeUntil = Mathf.Max(freezeUntil, Time.unscaledTime + duration);
            Apply();
        }

        public void SlowMotion(float scale, float duration)
        {
            if (duration <= 0f)
            {
                return;
            }
            float now = Time.unscaledTime;
            slowScale = now < slowUntil ? Mathf.Min(slowScale, Mathf.Clamp(scale, MinTimeScale, 1f)) : Mathf.Clamp(scale, MinTimeScale, 1f);
            slowUntil = Mathf.Max(slowUntil, now + duration);
            Apply();
        }

        public void Cancel()
        {
            freezeUntil = 0f;
            slowUntil = 0f;
            Apply();
        }

        private void Apply()
        {
            float now = Time.unscaledTime;
            if (isPaused)
            {
                Time.timeScale = 0f;
                isOwning = true;
                return;
            }
            if (now < freezeUntil)
            {
                Time.timeScale = 0f;
                isOwning = true;
            }
            else if (now < slowUntil)
            {
                Time.timeScale = slowScale;
                isOwning = true;
            }
            else if (isOwning)
            {
                Time.timeScale = 1f;
                isOwning = false;
            }
        }
    }
}
