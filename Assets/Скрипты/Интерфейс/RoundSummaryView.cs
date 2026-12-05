using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class RoundSummaryView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text title;
        [Tooltip("Строки итога, сверху вниз. Пустые скрываются.")]
        [SerializeField] private TMP_Text[] lines = Array.Empty<TMP_Text>();
        [SerializeField] private Button continueButton;

        private readonly List<Func<string>> texts = new List<Func<string>>();
        private Func<string> titleText;
        private bool isContinueClicked;

        public int LineCount => lines != null ? lines.Length : 0;

        private void Awake()
        {
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(() => isContinueClicked = true);
            }
        }

        public IEnumerator Show(Func<string> heading, IReadOnlyList<Func<string>> content)
        {
            titleText = heading;
            texts.Clear();
            if (content != null)
            {
                texts.AddRange(content);
            }
            RefreshTexts();
            isContinueClicked = false;
            GameUI.SetVisible(group, true);
            if (continueButton != null)
            {
                MenuPanel.Select(continueButton);
            }
            while (!isContinueClicked)
            {
                yield return null;
            }
            Hide();
        }

        public void Hide()
        {
            GameUI.SetVisible(group, false);
        }

        public void RefreshTexts()
        {
            if (title != null)
            {
                title.text = titleText != null ? titleText() : string.Empty;
            }
            for (int i = 0; i < LineCount; i++)
            {
                if (lines[i] == null)
                {
                    continue;
                }
                bool isUsed = i < texts.Count;
                lines[i].gameObject.SetActive(isUsed);
                lines[i].text = isUsed ? texts[i]() : string.Empty;
            }
        }
    }
}
