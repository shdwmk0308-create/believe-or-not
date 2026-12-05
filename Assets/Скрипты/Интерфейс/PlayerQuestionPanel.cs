using System;
using System.Collections;
using System.Collections.Generic;
using LieGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class PlayerQuestionPanel : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Button[] buttons;
        [SerializeField] private TMP_Text[] labels;
        [Tooltip("ButtonFeedback на кнопках — для каскадного появления и подсветки выбранного.")]
        [SerializeField] private ButtonFeedback[] feedbacks;
        [SerializeField, Range(0f, 0.5f)] private float cascadeStep = 0.08f;
        [SerializeField, Range(0.05f, 1f)] private float appearDuration = 0.3f;

        private Coroutine cascadeRoutine;
        private IReadOnlyList<Func<string>> texts;

        public event Action<int> OnChosen;

        public int ButtonCount => buttons != null ? buttons.Length : 0;

        private void Awake()
        {
            for (int i = 0; i < ButtonCount; i++)
            {
                int index = i;
                if (buttons[i] != null)
                {
                    buttons[i].onClick.AddListener(() => Choose(index));
                }
            }
            Hide();
        }

        public void Show(IReadOnlyList<Func<string>> questions)
        {
            texts = questions;
            for (int i = 0; i < ButtonCount; i++)
            {
                bool isAvailable = questions != null && i < questions.Count && questions[i] != null;
                if (buttons[i] != null)
                {
                    buttons[i].gameObject.SetActive(isAvailable);
                    buttons[i].interactable = true;
                }
                if (labels != null && i < labels.Length && labels[i] != null)
                {
                    labels[i].text = isAvailable ? questions[i]() : string.Empty;
                }
                SetHighlight(i, false);
            }
            GameUI.SetVisible(group, true);
            Tween.Restart(this, ref cascadeRoutine, Cascade());
        }

        public void RefreshTexts()
        {
            if (texts == null || labels == null)
            {
                return;
            }
            for (int i = 0; i < labels.Length && i < texts.Count; i++)
            {
                if (labels[i] != null && texts[i] != null)
                {
                    labels[i].text = texts[i]();
                }
            }
        }

        public void Hide()
        {
            GameUI.SetVisible(group, false);
        }

        private void Choose(int index)
        {
            for (int i = 0; i < ButtonCount; i++)
            {
                SetHighlight(i, i == index);
            }
            OnChosen?.Invoke(index);
        }

        private void SetHighlight(int index, bool value)
        {
            if (feedbacks != null && index < feedbacks.Length && feedbacks[index] != null)
            {
                feedbacks[index].SetHighlighted(value);
            }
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
    }
}
