using System;
using System.Collections;
using LieGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class MenuPanel : MonoBehaviour
    {
        [Tooltip("Группа панели: прозрачность и блокировка нажатий.")]
        [SerializeField] private CanvasGroup group;
        [Tooltip("Что выделить при открытии (для клавиатуры и геймпада).")]
        [SerializeField] private Selectable firstSelected;
        [Tooltip("Кнопка «Назад». У главных кнопок меню её нет.")]
        [OptionalReference]
        [SerializeField] private Button backButton;
        [Tooltip("Что слегка увеличивается при появлении.")]
        [OptionalReference]
        [SerializeField] private RectTransform content;
        [SerializeField, Range(0.05f, 1f)] private float appearDuration = 0.25f;

        private const float OpenStartScale = 0.92f;

        private Coroutine appearRoutine;

        public event Action BackRequested;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(() => BackRequested?.Invoke());
            }
        }

        public void Open()
        {
            IsOpen = true;
            if (group != null)
            {
                group.interactable = true;
                group.blocksRaycasts = true;
            }
            gameObject.SetActive(true);
            if (isActiveAndEnabled)
            {
                Tween.Restart(this, ref appearRoutine, Appear());
            }
            else if (group != null)
            {
                group.alpha = 1f;
            }
            SelectFirst();
        }

        public void Close()
        {
            IsOpen = false;
            if (appearRoutine != null)
            {
                StopCoroutine(appearRoutine);
                appearRoutine = null;
            }
            if (group != null)
            {
                group.alpha = 0f;
                group.interactable = false;
                group.blocksRaycasts = false;
            }
            if (content != null)
            {
                content.localScale = Vector3.one;
            }
        }

        public void SelectFirst()
        {
            Select(firstSelected);
        }

        public static void Select(Selectable selectable)
        {
            if (EventSystem.current == null)
            {
                return;
            }
            EventSystem.current.SetSelectedGameObject(null);
            if (selectable != null && selectable.isActiveAndEnabled)
            {
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
            }
        }

        public static bool BackPressed()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            return (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);
        }

        public static bool PausePressed()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            return (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame)) || (gamepad != null && gamepad.startButton.wasPressedThisFrame);
        }

        private IEnumerator Appear()
        {
            yield return Tween.Run(0f, 1f, appearDuration, EaseType.OutBack, value =>
            {
                if (group != null)
                {
                    group.alpha = Mathf.Clamp01(value);
                }
                if (content != null)
                {
                    content.localScale = Vector3.one * Mathf.LerpUnclamped(OpenStartScale, 1f, value);
                }
            });
            appearRoutine = null;
        }
    }
}
