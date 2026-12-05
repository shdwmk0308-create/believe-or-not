using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class ButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        [SerializeField] private Button button;
        [Tooltip("Для приглушения недоступной кнопки.")]
        [SerializeField] private CanvasGroup group;
        [SerializeField, Range(1f, 1.3f)] private float hoverScale = 1.06f;
        [SerializeField, Range(0f, 0.5f)] private float punchScale = 0.12f;
        [SerializeField, Range(0f, 1f)] private float disabledAlpha = 0.45f;
        [SerializeField] private Color hoverTint = Color.white;

        private const float HoverSpeed = 8f;
        private const float AppearStartScale = 0.6f;
        private const float PunchDuration = 0.25f;

        private Vector3 baseScale = Vector3.one;
        private Color baseColor = Color.white;
        private bool isHovered;
        private float punch;
        private float hoverWeight;
        private Coroutine punchRoutine;

        public static event Action Hovered;
        public static event Action Clicked;

        public float Appear { get; set; } = 1f;

        private void Awake()
        {
            if (button == null)
            {
                button = GetComponent<Button>();
            }
            baseScale = transform.localScale;
            if (button != null && button.targetGraphic != null)
            {
                baseColor = button.targetGraphic.color;
            }
        }

        private void OnDisable()
        {
            isHovered = false;
            hoverWeight = 0f;
            punch = 0f;
            transform.localScale = baseScale;
        }

        private void Update()
        {
            bool isInteractable = button == null || button.IsInteractable();
            hoverWeight = Mathf.MoveTowards(hoverWeight, isHovered && isInteractable ? 1f : 0f, Time.unscaledDeltaTime * HoverSpeed);
            float scale = Mathf.Lerp(1f, hoverScale, hoverWeight) + punch * punchScale;
            transform.localScale = baseScale * scale * Mathf.LerpUnclamped(AppearStartScale, 1f, Appear);
            if (group != null)
            {
                group.alpha = (isInteractable ? 1f : disabledAlpha) * Mathf.Clamp01(Appear);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            if (button == null || button.IsInteractable())
            {
                Hovered?.Invoke();
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (eventData is PointerEventData)
            {
                return;
            }
            OnPointerEnter(null);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            isHovered = false;
        }

        public void OnSubmit(BaseEventData eventData)
        {
            OnPointerClick(null);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (button != null && !button.IsInteractable())
            {
                return;
            }
            Clicked?.Invoke();
            Tween.Restart(this, ref punchRoutine, PunchRoutine());
        }

        public void SetHighlighted(bool value)
        {
            if (button != null && button.targetGraphic != null)
            {
                button.targetGraphic.color = value ? hoverTint : baseColor;
            }
        }

        private IEnumerator PunchRoutine()
        {
            yield return Tween.Punch(PunchDuration, value => punch = value);
            punchRoutine = null;
        }
    }
}
