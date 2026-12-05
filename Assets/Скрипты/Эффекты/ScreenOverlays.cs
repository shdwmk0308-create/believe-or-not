using System.Collections;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class ScreenOverlays : MonoBehaviour
    {
        [Tooltip("Чёрный оверлей на весь экран для затемнения между раундами.")]
        [SerializeField] private CanvasGroup fade;
        [Tooltip("Тёмная виньетка по краям (атмосфера).")]
        [SerializeField] private CanvasGroup vignette;
        [Tooltip("Красная виньетка на низком здоровье.")]
        [SerializeField] private CanvasGroup lowHealthVignette;
        [Tooltip("Серый оверлей «обесцвечивания» при поражении.")]
        [SerializeField] private CanvasGroup desaturate;
        [SerializeField, Range(0f, 1f)] private float vignetteAlpha = 0.85f;
        [SerializeField, Range(0f, 1f)] private float lowHealthMaxAlpha = 0.7f;
        [SerializeField, Range(0.1f, 5f)] private float lowHealthPulseSpeed = 1.6f;
        [SerializeField, Range(0f, 1f)] private float desaturateAlpha = 0.55f;

        private const float LowHealthPulseBase = 0.65f;
        private const float LowHealthPulseRange = 0.35f;

        private Coroutine fadeRoutine;
        private Coroutine desaturateRoutine;
        private bool isLowHealth;
        private float lowHealthWeight;

        private void Awake()
        {
            SetAlpha(fade, 0f);
            SetAlpha(lowHealthVignette, 0f);
            SetAlpha(desaturate, 0f);
        }

        private void Update()
        {
            lowHealthWeight = Mathf.MoveTowards(lowHealthWeight, isLowHealth ? 1f : 0f, Time.unscaledDeltaTime * 2f);
            if (lowHealthVignette != null)
            {
                float pulse = LowHealthPulseBase + LowHealthPulseRange * Mathf.Sin(Time.unscaledTime * lowHealthPulseSpeed * Mathf.PI * 2f);
                lowHealthVignette.alpha = lowHealthWeight * pulse * lowHealthMaxAlpha;
            }
        }

        public void SetVignette(bool isEnabled)
        {
            SetAlpha(vignette, isEnabled ? vignetteAlpha : 0f);
        }

        public void SetLowHealth(bool value)
        {
            isLowHealth = value;
        }

        public Coroutine FadeTo(float alpha, float duration)
        {
            Tween.Restart(this, ref fadeRoutine, FadeRoutine(alpha, duration));
            return fadeRoutine;
        }

        public void SetFade(float alpha)
        {
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
                fadeRoutine = null;
            }
            SetAlpha(fade, alpha);
        }

        public void Desaturate(bool shouldDesaturate, float duration)
        {
            if (desaturate == null)
            {
                return;
            }
            Tween.Restart(this, ref desaturateRoutine, Tween.Run(desaturate.alpha, shouldDesaturate ? desaturateAlpha : 0f, duration, EaseType.InOutQuad, value => desaturate.alpha = value, () => desaturateRoutine = null));
        }

        private IEnumerator FadeRoutine(float alpha, float duration)
        {
            if (fade == null)
            {
                fadeRoutine = null;
                yield break;
            }
            fade.blocksRaycasts = alpha > 0.5f;
            yield return Tween.Run(fade.alpha, alpha, duration, EaseType.InOutQuad, value => fade.alpha = value);
            fade.blocksRaycasts = alpha > 0.5f;
            fadeRoutine = null;
        }

        private static void SetAlpha(CanvasGroup group, float alpha)
        {
            if (group == null)
            {
                return;
            }
            group.alpha = alpha;
            group.interactable = false;
            group.blocksRaycasts = false;
        }
    }
}
