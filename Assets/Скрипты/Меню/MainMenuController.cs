using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Ссылки")]
        [SerializeField] private DialogueHub dialogues;
        [Tooltip("«НастройкиИгры»: эффекты и звук.")]
        [SerializeField] private GameSettings settings;
        [SerializeField] private SceneLoader sceneLoader;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private LampFlicker lamp;

        [Header("Главные кнопки")]
        [SerializeField] private MenuPanel mainButtons;
        [SerializeField] private Button playButton;
        [SerializeField] private Button memoriesButton;
        [SerializeField] private Button languageButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button exitButton;

        [Header("Панели")]
        [SerializeField] private LanguagePanel languagePanel;
        [SerializeField] private SettingsPanel settingsPanel;
        [SerializeField] private MemoriesPanel memoriesPanel;

        private Button returnFocus;

        public Button PlayButton => playButton;
        public LanguagePanel LanguageMenu => languagePanel;
        public bool IsLoading => sceneLoader != null && sceneLoader.IsLoading;

        private void Awake()
        {
            Time.timeScale = 1f;
            playButton.onClick.AddListener(Play);
            memoriesButton.onClick.AddListener(() => OpenPanel(memoriesButton, memoriesPanel.Open));
            languageButton.onClick.AddListener(() => OpenPanel(languageButton, languagePanel.Open));
            settingsButton.onClick.AddListener(() => OpenPanel(settingsButton, settingsPanel.Open));
            exitButton.onClick.AddListener(Exit);
#if UNITY_WEBGL && !UNITY_EDITOR
            exitButton.gameObject.SetActive(false);
#endif
            languagePanel.Closed += ReturnToMain;
            settingsPanel.Closed += ReturnToMain;
            memoriesPanel.Closed += ReturnToMain;
        }

        private void OnEnable()
        {
            ButtonFeedback.Hovered += HandleHovered;
            ButtonFeedback.Clicked += HandleClicked;
        }

        private void OnDisable()
        {
            ButtonFeedback.Hovered -= HandleHovered;
            ButtonFeedback.Clicked -= HandleClicked;
        }

        private void Start()
        {
            List<string> problems = new List<string>();
            if (dialogues != null)
            {
                dialogues.CollectProblems(problems);
            }
            if (problems.Count > 0)
            {
                Debug.LogError("Main menu data is incomplete:\n- " + string.Join("\n- ", problems), this);
            }
            EffectsSettings effects = settings != null ? settings.Effects : null;
            if (audioManager != null && settings != null)
            {
                audioManager.Initialize(settings.Sounds, effects);
                audioManager.StartMusic(settings.Sounds != null ? settings.Sounds.MenuMusic : null);
            }
            if (lamp != null)
            {
                lamp.Initialize(effects);
            }
            languagePanel.Close();
            settingsPanel.Close();
            memoriesPanel.Close();
            GameLanguage language = dialogues != null ? dialogues.LanguageAsset : null;
            if (language != null && !language.IsChosen)
            {
                mainButtons.Close();
                returnFocus = playButton;
                languagePanel.Open();
            }
            else
            {
                mainButtons.Open();
            }
        }

        private void Update()
        {
            if (!MenuPanel.BackPressed() || IsLoading)
            {
                return;
            }
            if (languagePanel.IsOpen)
            {
                languagePanel.Back();
            }
            else if (settingsPanel.IsOpen)
            {
                settingsPanel.Back();
            }
            else if (memoriesPanel.IsOpen)
            {
                memoriesPanel.Back();
            }
        }

        public void Play()
        {
            if (IsLoading)
            {
                return;
            }
            mainButtons.Close();
            sceneLoader.LoadGame();
        }

        private void OpenPanel(Button origin, System.Action open)
        {
            returnFocus = origin;
            mainButtons.Close();
            Play(SoundEvent.MenuOpen);
            open();
        }

        private void ReturnToMain()
        {
            mainButtons.Open();
            if (returnFocus != null)
            {
                MenuPanel.Select(returnFocus);
            }
        }

        private void Exit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void HandleHovered()
        {
            Play(SoundEvent.ButtonHover);
        }

        private void HandleClicked()
        {
            Play(SoundEvent.ButtonClick);
        }

        private void Play(SoundEvent soundEvent)
        {
            if (audioManager != null)
            {
                audioManager.Play(soundEvent);
            }
        }
    }
}
