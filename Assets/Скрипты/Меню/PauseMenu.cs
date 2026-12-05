using System;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class PauseMenu : MonoBehaviour
    {
        [Header("Ссылки")]
        [Tooltip("Кнопка «Пауза» на экране.")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private HitStop hitStop;
        [SerializeField] private TableController table;
        [SerializeField] private SceneLoader sceneLoader;
        [SerializeField] private AudioManager audioManager;

        [Header("Панели")]
        [Tooltip("Затемнение под панелями паузы, блокирует нажатия по игре.")]
        [SerializeField] private CanvasGroup backdrop;
        [SerializeField] private MenuPanel pausePanel;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button languageButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private LanguagePanel languagePanel;
        [SerializeField] private SettingsPanel settingsPanel;
        [SerializeField] private ConfirmDialog confirmDialog;

        private Button returnFocus;


        public bool IsPaused { get; private set; }
        public Button PauseButton => pauseButton;
        public Button ContinueButton => continueButton;

        private void Awake()
        {
            pauseButton.onClick.AddListener(Pause);
            continueButton.onClick.AddListener(Resume);
            languageButton.onClick.AddListener(() => OpenSub(languageButton, languagePanel.Open));
            settingsButton.onClick.AddListener(() => OpenSub(settingsButton, settingsPanel.Open));
            menuButton.onClick.AddListener(() => OpenSub(menuButton, () => confirmDialog.Open(GoToMenu)));
            pausePanel.BackRequested += Resume;
            languagePanel.Closed += ReturnToPause;
            settingsPanel.Closed += ReturnToPause;
            confirmDialog.Closed += ReturnToPause;
        }

        private void Start()
        {
            pausePanel.Close();
            languagePanel.Close();
            settingsPanel.Close();
            confirmDialog.Cancel();
            SetBackdrop(false);
        }

        private void OnDisable()
        {
            if (IsPaused)
            {
                SetPaused(false);
            }
        }

        private void Update()
        {
            if (sceneLoader != null && sceneLoader.IsLoading)
            {
                return;
            }
            if (!IsPaused)
            {
                if (MenuPanel.PausePressed())
                {
                    Pause();
                }
                return;
            }
            if (!MenuPanel.BackPressed() && !MenuPanel.PausePressed())
            {
                return;
            }
            if (confirmDialog.IsOpen)
            {
                confirmDialog.Cancel();
            }
            else if (languagePanel.IsOpen)
            {
                languagePanel.Back();
            }
            else if (settingsPanel.IsOpen)
            {
                settingsPanel.Back();
            }
            else
            {
                Resume();
            }
        }

        public void Pause()
        {
            if (IsPaused)
            {
                return;
            }
            SetPaused(true);
            SetBackdrop(true);
            returnFocus = null;
            pausePanel.Open();
            if (audioManager != null)
            {
                audioManager.Play(SoundEvent.MenuOpen);
            }
        }

        public void Resume()
        {
            if (!IsPaused)
            {
                return;
            }
            pausePanel.Close();
            languagePanel.Close();
            settingsPanel.Close();
            SetBackdrop(false);
            SetPaused(false);
            MenuPanel.Select(null);
        }

        private void OpenSub(Button origin, Action open)
        {
            returnFocus = origin;
            pausePanel.Close();
            open();
        }

        private void ReturnToPause()
        {
            if (!IsPaused)
            {
                return;
            }
            pausePanel.Open();
            if (returnFocus != null)
            {
                MenuPanel.Select(returnFocus);
            }
        }

        private void GoToMenu()
        {
            pausePanel.Close();
            SetPaused(false);
            if (hitStop != null)
            {
                hitStop.Cancel();
            }
            Time.timeScale = 1f;
            if (sceneLoader != null)
            {
                sceneLoader.LoadMenu();
            }
        }

        private void SetPaused(bool value)
        {
            IsPaused = value;
            if (hitStop != null)
            {
                hitStop.Paused = value;
            }
            else
            {
                Time.timeScale = value ? 0f : 1f;
            }
            if (table != null)
            {
                table.IsInputBlocked = value;
            }
            if (pauseButton != null)
            {
                pauseButton.interactable = !value;
            }
        }

        private void SetBackdrop(bool isVisible)
        {
            if (backdrop == null)
            {
                return;
            }
            backdrop.alpha = isVisible ? 1f : 0f;
            backdrop.interactable = isVisible;
            backdrop.blocksRaycasts = isVisible;
        }
    }
}
