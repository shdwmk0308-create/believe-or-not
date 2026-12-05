using System;
using System.Collections;
using LieGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LieGame.Game
{
    public enum DialogueWait
    {
        Click,
        Auto,
        Stay
    }

    public sealed class DialogueBox : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [Tooltip("Плашка с именем говорящего. Скрывается, если имени нет.")]
        [SerializeField] private CanvasGroup namePlate;
        [SerializeField] private TMP_Text speakerLabel;
        [SerializeField] private TMP_Text textLabel;
        [Tooltip("Значок «дальше», мигает, когда разговор ждёт нажатия.")]
        [SerializeField] private CanvasGroup continueHint;
        [Tooltip("Прозрачная кнопка на весь экран: ловит нажатие, пока разговор ждёт.")]
        [SerializeField] private Button clickCatcher;
        [SerializeField, Min(1f)] private float charactersPerSecond = 40f;
        [SerializeField, Range(0f, 0.5f)] private float punctuationPause = 0.12f;
        [Tooltip("Сколько реплика без ожидания нажатия держится после печати.")]
        [SerializeField, Min(0f)] private float autoHold = 1.4f;
        [Tooltip("Добавка к удержанию на каждый символ.")]
        [SerializeField, Min(0f)] private float autoHoldPerCharacter = 0.035f;
        [SerializeField, Range(0.05f, 1f)] private float fadeDuration = 0.18f;
        [SerializeField, Min(1)] private int blipEvery = 2;
        [SerializeField, Min(0.1f)] private float hintBlinkSpeed = 2.2f;

        private const float VisibleAlpha = 0.01f;
        private const float HintMinAlpha = 0.55f;
        private const float HintPulseAlpha = 0.45f;

        private Func<string> speaker;
        private Func<string> text;
        private Coroutine fadeRoutine;
        private bool isAdvanceRequested;
        private bool isRestartRequested;
        private bool isTyping;
        private bool isWaitingForClick;
        private bool isAcceptingInput;

        public event Action TalkStarted;
        public event Action TalkFinished;
        public event Action Blip;

        public bool IsOpen => group != null && group.alpha > VisibleAlpha;

        private bool IsInterrupted => isAdvanceRequested || isRestartRequested;

        private void Awake()
        {
            HideImmediate();
        }

        private void Update()
        {
            if (isAcceptingInput && Time.timeScale > 0f && (AdvancePressed() || PointerClicks.PressedOn(transform)))
            {
                RequestAdvance();
            }
            if (continueHint != null)
            {
                continueHint.alpha = isWaitingForClick && !isTyping ? HintMinAlpha + HintPulseAlpha * Mathf.Sin(Time.unscaledTime * hintBlinkSpeed * Mathf.PI) : 0f;
            }
        }

        public void RequestAdvance()
        {
            if (isAcceptingInput)
            {
                isAdvanceRequested = true;
            }
        }

        public IEnumerator Say(Func<string> speakerName, Func<string> line, DialogueWait wait)
        {
            speaker = speakerName;
            text = line;
            isAdvanceRequested = false;
            isWaitingForClick = false;
            SetAcceptsInput(wait != DialogueWait.Stay);
            Show();
            RefreshSpeaker();
            TalkStarted?.Invoke();
            yield return Type();
            TalkFinished?.Invoke();
            if (wait == DialogueWait.Stay)
            {
                SetAcceptsInput(false);
                yield break;
            }
            isAdvanceRequested = false;
            isWaitingForClick = wait == DialogueWait.Click;
            float hold = autoHold + autoHoldPerCharacter * (textLabel != null ? textLabel.textInfo.characterCount : 0);
            float elapsed = 0f;
            while (!isAdvanceRequested && (isWaitingForClick || elapsed < hold))
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            isWaitingForClick = false;
            isAdvanceRequested = false;
            SetAcceptsInput(false);
        }

        public void Hide()
        {
            isWaitingForClick = false;
            SetAcceptsInput(false);
            if (!isActiveAndEnabled || group == null || group.alpha <= 0f)
            {
                HideImmediate();
                return;
            }
            Tween.Restart(this, ref fadeRoutine, Tween.Run(group.alpha, 0f, fadeDuration, EaseType.OutQuad, value => group.alpha = value, () =>
            {
                fadeRoutine = null;
                HideImmediate();
            }));
        }

        public void RefreshTexts()
        {
            if (!IsOpen)
            {
                return;
            }
            RefreshSpeaker();
            if (isTyping)
            {
                isRestartRequested = true;
                return;
            }
            if (textLabel != null && text != null)
            {
                textLabel.text = text();
                textLabel.maxVisibleCharacters = int.MaxValue;
            }
        }

        private void HideImmediate()
        {
            speaker = null;
            text = null;
            isTyping = false;
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
                fadeRoutine = null;
            }
            if (group != null)
            {
                group.alpha = 0f;
                group.interactable = false;
                group.blocksRaycasts = false;
            }
            if (textLabel != null)
            {
                textLabel.text = string.Empty;
            }
            if (continueHint != null)
            {
                continueHint.alpha = 0f;
            }
            SetAcceptsInput(false);
        }

        private void Show()
        {
            if (group == null)
            {
                return;
            }
            group.interactable = true;
            group.blocksRaycasts = true;
            if (group.alpha >= 1f && fadeRoutine == null)
            {
                return;
            }
            Tween.Restart(this, ref fadeRoutine, Tween.Run(group.alpha, 1f, fadeDuration, EaseType.OutQuad, value => group.alpha = value, () => fadeRoutine = null));
        }

        private void RefreshSpeaker()
        {
            string value = speaker != null ? speaker() : string.Empty;
            if (speakerLabel != null)
            {
                speakerLabel.text = value;
            }
            if (namePlate != null)
            {
                namePlate.alpha = string.IsNullOrEmpty(value) ? 0f : 1f;
            }
        }

        private IEnumerator Type()
        {
            isTyping = true;
            bool isDone = false;
            while (!isDone)
            {
                isRestartRequested = false;
                if (textLabel == null)
                {
                    break;
                }
                yield return TypeOnce();
                if (isRestartRequested)
                {
                    continue;
                }
                textLabel.maxVisibleCharacters = int.MaxValue;
                isDone = true;
            }
            isAdvanceRequested = false;
            isTyping = false;
        }

        private IEnumerator TypeOnce()
        {
            textLabel.text = text != null ? text() : string.Empty;
            textLabel.maxVisibleCharacters = 0;
            textLabel.ForceMeshUpdate();
            int total = textLabel.textInfo.characterCount;
            float shown = 0f;
            int visible = 0;
            while (visible < total && !IsInterrupted)
            {
                shown += charactersPerSecond * Time.deltaTime;
                bool isPaused = ShowCharacters(ref visible, Mathf.Min(total, Mathf.FloorToInt(shown)), total);
                textLabel.maxVisibleCharacters = visible;
                if (isPaused)
                {
                    yield return WaitPunctuationPause();
                    shown = visible;
                    continue;
                }
                yield return null;
            }
        }

        private bool ShowCharacters(ref int visible, int target, int total)
        {
            bool isPaused = false;
            while (visible < target && !isPaused)
            {
                char character = textLabel.textInfo.characterInfo[visible].character;
                visible++;
                if (!char.IsWhiteSpace(character) && visible % blipEvery == 0)
                {
                    Blip?.Invoke();
                }
                isPaused = TextBank.IsPausePunctuation(character) && visible < total && punctuationPause > 0f;
            }
            return isPaused;
        }

        private IEnumerator WaitPunctuationPause()
        {
            float waited = 0f;
            while (waited < punctuationPause && !IsInterrupted)
            {
                waited += Time.deltaTime;
                yield return null;
            }
        }

        private void SetAcceptsInput(bool value)
        {
            isAcceptingInput = value;
            if (clickCatcher != null)
            {
                clickCatcher.gameObject.SetActive(value);
            }
        }

        private static bool AdvancePressed()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            bool isKeyPressed = keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);
            return isKeyPressed || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
        }
    }
}
