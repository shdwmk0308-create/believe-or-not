using System;
using LieGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class LanguagePanel : MonoBehaviour
    {
        [SerializeField] private MenuPanel panel;
        [Tooltip("«ЯзыкИгры»: общий язык обеих сцен.")]
        [SerializeField] private GameLanguage language;
        [SerializeField] private Button russianButton;
        [SerializeField] private Button englishButton;
        [Tooltip("Подсветка кнопки текущего языка.")]
        [SerializeField] private ButtonFeedback russianFeedback;
        [SerializeField] private ButtonFeedback englishFeedback;

        public event Action Closed;

        public Button RussianButton => russianButton;
        public Button EnglishButton => englishButton;
        public bool IsOpen => panel != null && panel.IsOpen;

        private void Awake()
        {
            if (russianButton != null)
            {
                russianButton.onClick.AddListener(() => Choose(Language.Russian));
            }
            if (englishButton != null)
            {
                englishButton.onClick.AddListener(() => Choose(Language.English));
            }
            if (panel != null)
            {
                panel.BackRequested += Back;
            }
        }

        private void OnEnable()
        {
            if (language != null)
            {
                language.OnLanguageChanged += HandleLanguageChanged;
            }
        }

        private void OnDisable()
        {
            if (language != null)
            {
                language.OnLanguageChanged -= HandleLanguageChanged;
            }
        }

        public void Open()
        {
            if (panel == null)
            {
                return;
            }
            panel.Open();
            Highlight();
            MenuPanel.Select(language != null && language.Current == Language.English ? englishButton : russianButton);
        }

        public void Close()
        {
            if (panel != null)
            {
                panel.Close();
            }
        }

        public void Choose(Language value)
        {
            if (language != null)
            {
                language.Choose(value);
            }
            Highlight();
            Close();
            Closed?.Invoke();
        }

        public void Back()
        {
            if (language != null && !language.IsChosen)
            {
                language.Choose(language.Current);
            }
            Close();
            Closed?.Invoke();
        }

        private void HandleLanguageChanged(Language value)
        {
            Highlight();
        }

        private void Highlight()
        {
            Language current = language != null ? language.Current : Language.Russian;
            if (russianFeedback != null)
            {
                russianFeedback.SetHighlighted(current == Language.Russian);
            }
            if (englishFeedback != null)
            {
                englishFeedback.SetHighlighted(current == Language.English);
            }
        }
    }
}
