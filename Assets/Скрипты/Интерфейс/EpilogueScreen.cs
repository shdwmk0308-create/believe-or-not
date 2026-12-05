using System;
using System.Collections;
using System.Collections.Generic;
using LieGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class EpilogueScreen : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text textLabel;
        [SerializeField] private CanvasGroup continueHint;
        [Tooltip("Прозрачная кнопка на весь экран: следующий абзац.")]
        [SerializeField] private Button clickCatcher;
        [SerializeField] private CanvasGroup buttonsGroup;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;
        [Tooltip("Сколько секунд экран темнеет.")]
        [SerializeField, Min(0f)] private float fadeDuration = 2f;
        [SerializeField, Min(0f)] private float pauseBeforeText = 0.8f;
        [Tooltip("Пауза перед последним абзацем.")]
        [SerializeField, Min(0f)] private float pauseBeforeLast = 1.4f;
        [SerializeField, Min(0f)] private float pauseBeforeButtons = 1.5f;
        [SerializeField, Min(1f)] private float charactersPerSecond = 26f;
        [SerializeField] private string paragraphSeparator = "\n\n";
        [SerializeField, Min(0.1f)] private float hintBlinkSpeed = 1.6f;

        private readonly List<Func<string>> paragraphs = new List<Func<string>>();
        private Coroutine fadeRoutine;
        private int shownCount;
        private bool isNextRequested;
        private bool isWaiting;
        private bool isTyping;

        public event Action OnRestartRequested;
        public event Action OnMenuRequested;

        private void Awake()
        {
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(() => OnRestartRequested?.Invoke());
            }
            if (menuButton != null)
            {
                menuButton.onClick.AddListener(() => OnMenuRequested?.Invoke());
            }
            Hide();
        }

        private void Update()
        {
            if ((isWaiting || isTyping) && Time.timeScale > 0f && (NextPressed() || PointerClicks.PressedOn(transform)))
            {
                RequestNext();
            }
            if (continueHint != null)
            {
                continueHint.alpha = isWaiting ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * hintBlinkSpeed * Mathf.PI) : 0f;
            }
        }

        public IEnumerator Play(IReadOnlyList<Func<string>> pages)
        {
            paragraphs.Clear();
            if (pages != null)
            {
                paragraphs.AddRange(pages);
            }
            shownCount = 0;
            SetButtonsVisible(false);
            SetCatcher(true);
            if (textLabel != null)
            {
                textLabel.text = string.Empty;
            }
            yield return FadeIn();
            yield return Wait(pauseBeforeText);
            yield return TypeParagraphs();
            yield return Wait(pauseBeforeButtons);
            SetCatcher(false);
            SetButtonsVisible(true);
            if (menuButton != null)
            {
                MenuPanel.Select(menuButton);
            }
        }

        public void RefreshTexts()
        {
            if (textLabel == null || shownCount == 0)
            {
                return;
            }
            textLabel.text = Compose(shownCount);
            if (!isTyping)
            {
                textLabel.maxVisibleCharacters = int.MaxValue;
            }
        }

        public void Hide()
        {
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
                fadeRoutine = null;
            }
            paragraphs.Clear();
            shownCount = 0;
            isWaiting = false;
            isTyping = false;
            if (textLabel != null)
            {
                textLabel.text = string.Empty;
            }
            SetButtonsVisible(false);
            SetCatcher(false);
            GameUI.SetVisible(group, false);
        }

        private IEnumerator FadeIn()
        {
            if (group == null)
            {
                yield break;
            }
            group.alpha = 0f;
            group.interactable = true;
            group.blocksRaycasts = true;
            bool isFaded = false;
            Tween.Restart(this, ref fadeRoutine, Tween.Run(0f, 1f, fadeDuration, EaseType.InOutQuad, value => group.alpha = value, () => isFaded = true));
            while (!isFaded && fadeRoutine != null)
            {
                yield return null;
            }
            group.alpha = 1f;
        }

        private IEnumerator TypeParagraphs()
        {
            for (int i = 0; i < paragraphs.Count; i++)
            {
                if (i > 0 && i == paragraphs.Count - 1)
                {
                    yield return Wait(pauseBeforeLast);
                }
                yield return TypeParagraph(i);
                if (i < paragraphs.Count - 1)
                {
                    yield return WaitForNext();
                }
            }
        }

        private void RequestNext()
        {
            isNextRequested = true;
        }

        private IEnumerator TypeParagraph(int index)
        {
            if (textLabel == null)
            {
                yield break;
            }
            isTyping = true;
            isNextRequested = false;
            textLabel.text = Compose(index);
            textLabel.ForceMeshUpdate();
            int start = index == 0 ? 0 : textLabel.textInfo.characterCount;
            shownCount = index + 1;
            textLabel.text = Compose(shownCount);
            textLabel.maxVisibleCharacters = start;
            textLabel.ForceMeshUpdate();
            int total = textLabel.textInfo.characterCount;
            float shown = start;
            while (shown < total && !isNextRequested)
            {
                shown += charactersPerSecond * Time.deltaTime;
                textLabel.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
                yield return null;
            }
            textLabel.maxVisibleCharacters = int.MaxValue;
            isNextRequested = false;
            isTyping = false;
        }

        private IEnumerator WaitForNext()
        {
            isNextRequested = false;
            isWaiting = true;
            while (!isNextRequested)
            {
                yield return null;
            }
            isWaiting = false;
            isNextRequested = false;
        }

        private static IEnumerator Wait(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private string Compose(int count)
        {
            List<string> parts = new List<string>(count);
            for (int i = 0; i < count && i < paragraphs.Count; i++)
            {
                parts.Add(paragraphs[i] != null ? paragraphs[i]() : string.Empty);
            }
            return string.Join(paragraphSeparator, parts);
        }

        private void SetButtonsVisible(bool isVisible)
        {
            GameUI.SetVisible(buttonsGroup, isVisible);
        }

        private void SetCatcher(bool isActive)
        {
            if (clickCatcher != null)
            {
                clickCatcher.gameObject.SetActive(isActive);
            }
        }

        private static bool NextPressed()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            bool isKeyPressed = keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);
            return isKeyPressed || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
        }
    }
}
