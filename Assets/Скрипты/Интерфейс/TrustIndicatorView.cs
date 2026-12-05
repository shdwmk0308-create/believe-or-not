using LieGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class TrustIndicatorView : MonoBehaviour
    {
        [Tooltip("Заливка полоски доверия: ширина меняется от 0 до 100.")]
        [SerializeField] private RectTransform fill;
        [SerializeField] private Image fillImage;
        [Tooltip("Значок доверия: вздрагивает при изменении.")]
        [SerializeField] private RectTransform icon;
        [Tooltip("Откуда всплывают «+12» / «−15».")]
        [SerializeField] private RectTransform popupAnchor;
        [Tooltip("Скорость плавного изменения, доля шкалы в секунду.")]
        [SerializeField, Range(0.05f, 3f)] private float smoothSpeed = 0.6f;
        [SerializeField] private Color lowColor = Color.white;
        [SerializeField] private Color neutralColor = Color.white;
        [SerializeField] private Color highColor = Color.white;
        [Tooltip("Насколько увеличивается значок при изменении доверия.")]
        [SerializeField, Range(0f, 1f)] private float pulseScale = 0.35f;

        private const float PulseDecay = 2.5f;

        private float shown = TrustMeter.Neutral;
        private int target = TrustMeter.Neutral;
        private float pulse;
        private Vector3 iconScale = Vector3.one;

        public RectTransform PopupAnchor => popupAnchor != null ? popupAnchor : (RectTransform)transform;

        public int Value => target;

        private void Awake()
        {
            if (icon != null)
            {
                iconScale = icon.localScale;
            }
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            shown = Mathf.MoveTowards(shown, target, smoothSpeed * TrustMeter.Max * delta);
            pulse = Mathf.MoveTowards(pulse, 0f, delta * PulseDecay);
            Apply();
        }

        public void SetImmediate(int value)
        {
            target = Mathf.Clamp(value, TrustMeter.Min, TrustMeter.Max);
            shown = target;
            pulse = 0f;
            Apply();
        }

        public void SetValue(int value)
        {
            int clamped = Mathf.Clamp(value, TrustMeter.Min, TrustMeter.Max);
            if (clamped != target)
            {
                pulse = 1f;
            }
            target = clamped;
        }

        private void Apply()
        {
            float fraction = Mathf.Clamp01(shown / TrustMeter.Max);
            if (fill != null)
            {
                fill.anchorMin = new Vector2(0f, fill.anchorMin.y);
                fill.anchorMax = new Vector2(fraction, fill.anchorMax.y);
                fill.offsetMin = new Vector2(0f, fill.offsetMin.y);
                fill.offsetMax = new Vector2(0f, fill.offsetMax.y);
            }
            if (fillImage != null)
            {
                fillImage.color = fraction < 0.5f ? Color.Lerp(lowColor, neutralColor, fraction * 2f) : Color.Lerp(neutralColor, highColor, (fraction - 0.5f) * 2f);
            }
            if (icon != null)
            {
                float scale = 1f + pulseScale * Mathf.Sin(pulse * Mathf.PI);
                icon.localScale = iconScale * scale;
            }
        }
    }
}
