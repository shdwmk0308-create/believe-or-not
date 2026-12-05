using System;
using System.Collections;
using System.Collections.Generic;
using LieGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class GirlQuestionPanel : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Button[] buttons;
        [SerializeField] private TMP_Text[] labels;
        [SerializeField] private ButtonFeedback[] feedbacks;
        [SerializeField] private TMP_Text commentLabel;
        [SerializeField] private TMP_Text resultLabel;
        [Tooltip("Частицы у верного ответа.")]
        [SerializeField] private UiSparkles correctSparkles;
        [SerializeField] private Color correctColor = Color.white;
        [SerializeField] private Color wrongColor = Color.white;
        [Tooltip("Выбранный вариант в вопросе без верного ответа.")]
        [SerializeField] private Color chosenColor = new Color(0.78f, 0.72f, 0.9f, 1f);
        [SerializeField] private Color healTextColor = Color.white;
        [SerializeField] private Color damageTextColor = Color.white;
        [SerializeField, Range(0f, 0.5f)] private float cascadeStep = 0.08f;
        [SerializeField, Range(0.05f, 1f)] private float appearDuration = 0.3f;
        [SerializeField, Range(0f, 40f)] private float wrongShake = 14f;

        private const int CorrectSparkleCount = 16;
        private const float CorrectPunchDuration = 0.35f;
        private const float CorrectPunchScale = 0.5f;
        private const float WrongShakeDuration = 0.4f;
        private const float WrongShakeFrequency = 60f;
        private const float WrongShakeFloor = 0.2f;

        private Color[] normalColors = Array.Empty<Color>();
        private Coroutine cascadeRoutine;
        private Coroutine resultRoutine;
        private IReadOnlyList<Func<string>> optionTexts;
        private Func<string> commentText;
        private Func<string> resultText;

        public event Action<int> OnChosen;

        public int ButtonCount => buttons != null ? buttons.Length : 0;

        private void Awake()
        {
            normalColors = new Color[ButtonCount];
            for (int i = 0; i < ButtonCount; i++)
            {
                int index = i;
                if (buttons[i] != null)
                {
                    normalColors[i] = buttons[i].targetGraphic != null ? buttons[i].targetGraphic.color : Color.white;
                    buttons[i].onClick.AddListener(() => OnChosen?.Invoke(index));
                }
            }
            Hide();
        }

        public void Show(IReadOnlyList<Func<string>> options)
        {
            optionTexts = options;
            commentText = null;
            resultText = null;
            for (int i = 0; i < ButtonCount; i++)
            {
                bool isAvailable = options != null && i < options.Count && options[i] != null;
                if (buttons[i] != null)
                {
                    buttons[i].gameObject.SetActive(isAvailable);
                    buttons[i].interactable = true;
                    if (i < normalColors.Length)
                    {
                        SetButtonColor(i, normalColors[i]);
                    }
                }
                if (labels != null && i < labels.Length && labels[i] != null)
                {
                    labels[i].text = isAvailable ? options[i]() : string.Empty;
                }
            }
            SetText(commentLabel, string.Empty);
            SetText(resultLabel, string.Empty);
            GameUI.SetVisible(group, true);
            Tween.Restart(this, ref cascadeRoutine, Cascade());
        }

        public void ShowResult(int chosen, int correct, Func<string> comment, Func<string> result)
        {
            commentText = comment;
            resultText = result;
            for (int i = 0; i < ButtonCount; i++)
            {
                if (buttons[i] != null)
                {
                    buttons[i].interactable = false;
                }
            }
            SetButtonColor(correct, correctColor);
            bool isRight = chosen == correct;
            if (!isRight)
            {
                SetButtonColor(chosen, wrongColor);
            }
            SetText(commentLabel, comment != null ? comment() : string.Empty);
            if (resultLabel != null)
            {
                resultLabel.text = result != null ? result() : string.Empty;
                resultLabel.color = isRight ? healTextColor : damageTextColor;
            }
            Tween.Restart(this, ref resultRoutine, ResultRoutine(isRight ? correct : chosen, isRight));
        }

        public void ShowChoice(int chosen, Func<string> comment)
        {
            commentText = comment;
            resultText = null;
            for (int i = 0; i < ButtonCount; i++)
            {
                if (buttons[i] != null)
                {
                    buttons[i].interactable = false;
                }
            }
            SetButtonColor(chosen, chosenColor);
            SetText(commentLabel, comment != null ? comment() : string.Empty);
            SetText(resultLabel, string.Empty);
        }

        public void RefreshTexts()
        {
            if (optionTexts != null && labels != null)
            {
                for (int i = 0; i < labels.Length && i < optionTexts.Count; i++)
                {
                    if (labels[i] != null && optionTexts[i] != null)
                    {
                        labels[i].text = optionTexts[i]();
                    }
                }
            }
            if (commentText != null)
            {
                SetText(commentLabel, commentText());
            }
            if (resultText != null && resultLabel != null)
            {
                resultLabel.text = resultText();
            }
        }

        public void Hide()
        {
            GameUI.SetVisible(group, false);
            if (correctSparkles != null)
            {
                correctSparkles.Clear();
            }
        }

        private IEnumerator ResultRoutine(int index, bool isRight)
        {
            if (index < 0 || index >= ButtonCount || buttons[index] == null)
            {
                resultRoutine = null;
                yield break;
            }
            RectTransform rect = (RectTransform)buttons[index].transform;
            if (isRight)
            {
                if (correctSparkles != null)
                {
                    correctSparkles.Burst(CorrectSparkleCount);
                }
                ButtonFeedback feedback = feedbacks != null && index < feedbacks.Length ? feedbacks[index] : null;
                if (feedback != null)
                {
                    yield return Tween.Punch(CorrectPunchDuration, value => feedback.Appear = 1f + value * CorrectPunchScale);
                    feedback.Appear = 1f;
                }
            }
            else
            {
                Vector3 basePosition = rect.localPosition;
                yield return Tween.Punch(WrongShakeDuration, value => rect.localPosition = basePosition + new Vector3(Mathf.Sin(Time.unscaledTime * WrongShakeFrequency) * wrongShake * (value + WrongShakeFloor), 0f, 0f));
                rect.localPosition = basePosition;
            }
            resultRoutine = null;
        }

        private IEnumerator Cascade()
        {
            if (feedbacks == null)
            {
                cascadeRoutine = null;
                yield break;
            }
            for (int i = 0; i < feedbacks.Length; i++)
            {
                if (feedbacks[i] != null)
                {
                    feedbacks[i].Appear = 0f;
                }
            }
            for (int i = 0; i < feedbacks.Length; i++)
            {
                ButtonFeedback feedback = feedbacks[i];
                if (feedback != null)
                {
                    StartCoroutine(Tween.Run(0f, 1f, appearDuration, EaseType.OutBack, value => feedback.Appear = value));
                }
                yield return Tween.Delay(cascadeStep);
            }
            cascadeRoutine = null;
        }

        private void SetButtonColor(int index, Color color)
        {
            if (index < 0 || index >= ButtonCount || buttons[index] == null || buttons[index].targetGraphic == null)
            {
                return;
            }
            buttons[index].targetGraphic.color = color;
        }

        private static void SetText(TMP_Text label, string text)
        {
            if (label != null)
            {
                label.text = text ?? string.Empty;
            }
        }
    }
}
