using System;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class ConfirmDialog : MonoBehaviour
    {
        [SerializeField] private MenuPanel panel;
        [SerializeField] private Button yesButton;
        [Tooltip("Кнопка «Нет»: выделяется первой, чтобы случайное нажатие ничего не сломало.")]
        [SerializeField] private Button noButton;

        private Action onYes;

        public event Action Closed;

        public bool IsOpen => panel != null && panel.IsOpen;

        private void Awake()
        {
            if (yesButton != null)
            {
                yesButton.onClick.AddListener(Confirm);
            }
            if (noButton != null)
            {
                noButton.onClick.AddListener(Cancel);
            }
            if (panel != null)
            {
                panel.BackRequested += Cancel;
            }
        }

        public void Open(Action confirmed)
        {
            onYes = confirmed;
            if (panel != null)
            {
                panel.Open();
            }
        }

        public void Cancel()
        {
            onYes = null;
            if (panel != null)
            {
                panel.Close();
            }
            Closed?.Invoke();
        }

        private void Confirm()
        {
            Action action = onYes;
            onYes = null;
            if (panel != null)
            {
                panel.Close();
            }
            action?.Invoke();
        }
    }
}
