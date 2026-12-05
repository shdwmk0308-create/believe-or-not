using System.Collections;
using LieGame.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LieGame.Game
{
    public sealed class SceneLoader : MonoBehaviour
    {
        [Tooltip("Чёрная шторка на весь экран: затемнение при переходе между сценами.")]
        [SerializeField] private CanvasGroup fade;
        [SerializeField, Range(0.05f, 3f)] private float fadeDuration = 0.6f;
        [Tooltip("Индекс сцены «ГлавноеМеню» в Build Settings.")]
        [SerializeField, Min(0)] private int menuSceneIndex;
        [Tooltip("Индекс сцены «Игра» в Build Settings.")]
        [SerializeField, Min(0)] private int gameSceneIndex = 1;
        [Tooltip("Плавно убрать шторку при запуске сцены.")]
        [SerializeField] private bool fadeInOnStart = true;

        private const float LoadedProgress = 0.9f;

        public bool IsLoading { get; private set; }

        private void Start()
        {
            if (fade == null)
            {
                return;
            }
            fade.interactable = false;
            fade.blocksRaycasts = false;
            if (fadeInOnStart)
            {
                fade.alpha = 1f;
                StartCoroutine(Tween.Run(1f, 0f, fadeDuration, EaseType.OutQuad, value => fade.alpha = value));
            }
            else
            {
                fade.alpha = 0f;
            }
        }

        public void LoadMenu()
        {
            Load(menuSceneIndex);
        }

        public void LoadGame()
        {
            Load(gameSceneIndex);
        }

        public void Load(int buildIndex)
        {
            if (IsLoading)
            {
                return;
            }
            StartCoroutine(LoadRoutine(buildIndex));
        }

        private IEnumerator LoadRoutine(int buildIndex)
        {
            IsLoading = true;
            AsyncOperation operation = SceneManager.LoadSceneAsync(buildIndex);
            operation.allowSceneActivation = false;
            if (fade != null)
            {
                fade.blocksRaycasts = true;
                yield return Tween.Run(fade.alpha, 1f, fadeDuration, EaseType.InQuad, value => fade.alpha = value);
            }
            while (operation.progress < LoadedProgress)
            {
                yield return null;
            }
            Time.timeScale = 1f;
            operation.allowSceneActivation = true;
        }
    }
}
