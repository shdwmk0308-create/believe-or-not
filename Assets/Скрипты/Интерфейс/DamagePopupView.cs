using System;
using System.Collections;
using LieGame.Core;
using TMPro;
using UnityEngine;

namespace LieGame.Game
{
    public enum PopupStyle
    {
        Damage,
        Critical,
        Heal,
        TrustUp,
        TrustDown
    }

    public sealed class DamagePopupView : MonoBehaviour
    {
        [SerializeField] private RectTransform rect;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Vector2 offset = new Vector2(0f, 40f);
        [SerializeField] private float rise = 80f;
        [SerializeField, Min(0.05f)] private float duration = 1f;
        [SerializeField] private Color damageColor = Color.white;
        [SerializeField] private Color criticalColor = Color.white;
        [SerializeField] private Color healColor = Color.white;
        [Tooltip("Цвет всплывающего роста доверия.")]
        [SerializeField] private Color trustUpColor = Color.white;
        [Tooltip("Цвет всплывающего падения доверия.")]
        [SerializeField] private Color trustDownColor = Color.white;
        [SerializeField, Range(1f, 3f)] private float criticalScale = 1.6f;

        private const float HorizontalJitter = 30f;
        private const float PopShare = 0.2f;
        private const float PopStartScale = 0.3f;
        private const float FadeStart = 0.65f;
        private const float FadeLength = 0.35f;

        public void Show(RectTransform anchor, string text, PopupStyle style, Action<DamagePopupView> onFinished)
        {
            if (label != null)
            {
                label.text = text;
                label.color = ColorOf(style);
            }
            if (group != null)
            {
                group.interactable = false;
                group.blocksRaycasts = false;
            }
            StartCoroutine(Animate(anchor, style == PopupStyle.Critical ? criticalScale : 1f, onFinished));
        }

        private Color ColorOf(PopupStyle style)
        {
            switch (style)
            {
                case PopupStyle.Critical: return criticalColor;
                case PopupStyle.Heal: return healColor;
                case PopupStyle.TrustUp: return trustUpColor;
                case PopupStyle.TrustDown: return trustDownColor;
                default: return damageColor;
            }
        }

        private IEnumerator Animate(RectTransform anchor, float peakScale, Action<DamagePopupView> onFinished)
        {
            rect.SetAsLastSibling();
            Vector2 jitter = new Vector2(UnityEngine.Random.Range(-HorizontalJitter, HorizontalJitter), 0f);
            float time = 0f;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / duration);
                if (anchor != null)
                {
                    float y = anchor.rect.yMax + offset.y + rise * Easing.Evaluate(EaseType.OutCubic, t);
                    rect.position = anchor.TransformPoint(new Vector3(anchor.rect.center.x + offset.x + jitter.x, y, 0f));
                }
                float pop = t < PopShare ? Easing.Evaluate(EaseType.OutBack, t / PopShare) : 1f;
                rect.localScale = Vector3.one * Mathf.LerpUnclamped(PopStartScale, peakScale, pop);
                if (group != null)
                {
                    group.alpha = t < FadeStart ? 1f : 1f - (t - FadeStart) / FadeLength;
                }
                yield return null;
            }
            onFinished?.Invoke(this);
        }
    }
}
