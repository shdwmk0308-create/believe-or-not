using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class MatchEndScreen : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private Button restartButton;
        [Tooltip("Кнопка «В меню»: возврат в главное меню.")]
        [SerializeField] private Button menuButton;

        private Func<string> title;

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

        public void Show(Func<string> titleText, bool showRestart)
        {
            title = titleText;
            RefreshTexts();
            SetRestartVisible(showRestart);
            GameUI.SetVisible(group, true);
        }

        public void RefreshTexts()
        {
            if (titleLabel != null && title != null)
            {
                titleLabel.text = title();
            }
        }

        public void SetRestartVisible(bool isVisible)
        {
            if (restartButton != null)
            {
                restartButton.gameObject.SetActive(isVisible);
            }
            if (menuButton != null)
            {
                menuButton.gameObject.SetActive(isVisible);
            }
        }

        public void Hide()
        {
            title = null;
            GameUI.SetVisible(group, false);
        }
    }
}
