using System;
using LieGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class HealthBarView : MonoBehaviour
    {
        [Header("Ссылки")]
        [SerializeField] private RectTransform fill;
        [SerializeField] private Image fillImage;
        [Tooltip("Белая «призрачная» полоска за основной, догоняет с задержкой.")]
        [SerializeField] private RectTransform ghostFill;
        [SerializeField] private Image flashImage;
        [SerializeField] private TMP_Text valueLabel;
        [SerializeField] private RectTransform popupAnchor;
        [Tooltip("Что дрожит и пульсирует (обычно сама полоска).")]
        [SerializeField] private RectTransform shakeRoot;

        [Header("Вид")]
        [SerializeField, Min(0.01f)] private float smoothSpeed = 1.5f;
        [SerializeField, Min(0.01f)] private float flashDuration = 0.35f;
        [SerializeField] private Color flashColor = Color.white;
        [SerializeField] private Color healthyColor = Color.white;
        [SerializeField] private Color warningColor = Color.white;
        [SerializeField] private Color dangerColor = Color.white;
        [SerializeField, Range(0f, 1f)] private float warningThreshold = 0.5f;
        [SerializeField, Range(0f, 30f)] private float shakeDistance = 8f;
        [SerializeField, Range(0f, 1f)] private float shakeDuration = 0.3f;
        [SerializeField, Range(0f, 0.3f)] private float lowHealthPulse = 0.06f;

        private const float DefaultGhostSpeed = 0.8f;
        private const float DefaultGhostDelay = 0.4f;
        private const float MinShakeDuration = 0.01f;
        private const float LowHealthPulseSpeed = 6f;
        private const float DefaultLowHealthThreshold = 0.25f;

        private EffectsSettings effects;
        private Func<string> valueFormat;
        private float shown;
        private float ghost;
        private float ghostWait;
        private int target;
        private int max = 1;
        private float flashLeft;
        private float shakeLeft;
        private Vector2 shakeBase;

        public RectTransform PopupAnchor => popupAnchor != null ? popupAnchor : (RectTransform)transform;

        public int Value => target;

        public float Fraction => (float)target / max;

        public bool IsLow => effects != null && Fraction <= effects.LowHealthThreshold && target > 0;

        private void Awake()
        {
            if (shakeRoot == null)
            {
                shakeRoot = (RectTransform)transform;
            }
            shakeBase = shakeRoot.anchoredPosition;
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            if (!Mathf.Approximately(shown, target))
            {
                shown = Mathf.MoveTowards(shown, target, smoothSpeed * max * delta);
            }
            if (ghost < shown)
            {
                ghost = shown;
            }
            else if (ghost > shown)
            {
                if (ghostWait > 0f)
                {
                    ghostWait -= delta;
                }
                else
                {
                    float speed = effects != null ? effects.GhostSpeed : DefaultGhostSpeed;
                    ghost = Mathf.MoveTowards(ghost, shown, speed * max * delta);
                }
            }
            if (flashImage != null)
            {
                flashLeft = Mathf.Max(0f, flashLeft - delta);
                Color color = flashColor;
                float flashScale = effects != null ? Mathf.Min(1f, effects.FlashScale) : 1f;
                color.a *= flashLeft / flashDuration * flashScale;
                flashImage.color = color;
            }
            UpdateShake(delta);
            Apply();
        }

        public void Initialize(EffectsSettings effectsSettings, Func<string> format)
        {
            effects = effectsSettings;
            valueFormat = format;
            Apply();
        }

        public void SetImmediate(int value, int maxValue)
        {
            max = Mathf.Max(1, maxValue);
            target = Mathf.Clamp(value, 0, max);
            shown = target;
            ghost = target;
            flashLeft = 0f;
            shakeLeft = 0f;
            Apply();
        }

        public void SetValue(int value)
        {
            int clamped = Mathf.Clamp(value, 0, max);
            if (clamped < target)
            {
                flashLeft = flashDuration;
                ghostWait = effects != null ? effects.GhostDelay : DefaultGhostDelay;
                if (effects == null || effects.IsEnabled)
                {
                    shakeLeft = shakeDuration;
                }
            }
            target = clamped;
        }

        private void UpdateShake(float delta)
        {
            if (shakeRoot == null)
            {
                return;
            }
            Vector2 offset = Vector2.zero;
            if (shakeLeft > 0f)
            {
                shakeLeft = Mathf.Max(0f, shakeLeft - delta);
                float strength = shakeDistance * (shakeLeft / Mathf.Max(MinShakeDuration, shakeDuration)) * (effects != null ? Mathf.Min(1f, effects.ShakeScale) : 1f);
                offset = new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f)) * strength;
            }
            shakeRoot.anchoredPosition = shakeBase + offset;
            float pulse = IsLow && effects.IsEnabled ? 1f + lowHealthPulse * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * LowHealthPulseSpeed)) : 1f;
            shakeRoot.localScale = new Vector3(pulse, pulse, 1f);
        }

        private void Apply()
        {
            float fraction = Mathf.Clamp01(shown / max);
            SetWidth(fill, fraction);
            SetWidth(ghostFill, Mathf.Clamp01(ghost / max));
            if (fillImage != null)
            {
                float danger = effects != null ? effects.LowHealthThreshold : DefaultLowHealthThreshold;
                fillImage.color = fraction <= danger ? dangerColor : fraction <= warningThreshold ? warningColor : healthyColor;
            }
            if (valueLabel != null)
            {
                valueLabel.text = TextBank.Format(valueFormat != null ? valueFormat() : "{0} / {1}", Mathf.RoundToInt(shown), max);
            }
        }

        private static void SetWidth(RectTransform rect, float fraction)
        {
            if (rect == null)
            {
                return;
            }
            rect.anchorMin = new Vector2(0f, rect.anchorMin.y);
            rect.anchorMax = new Vector2(fraction, rect.anchorMax.y);
            rect.offsetMin = new Vector2(0f, rect.offsetMin.y);
            rect.offsetMax = new Vector2(0f, rect.offsetMax.y);
        }
    }
}
