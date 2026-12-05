using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class DialogueHub : MonoBehaviour
    {
        [Tooltip("«ЯзыкИгры»: текущий язык, общий для обеих сцен.")]
        [SerializeField] private GameLanguage language;
        [Tooltip("«ПерсонажДевушки»: реплики по ситуациям.")]
        [SerializeField] private GirlCharacter character;
        [Tooltip("«БанкВопросовИгрока»: вопросы игрока и её ответы.")]
        [SerializeField] private PlayerQuestionBank playerQuestions;
        [Tooltip("«БанкВопросовДевушки»: её вопросы, варианты, комментарии, доверие.")]
        [SerializeField] private GirlQuestionBank girlQuestions;
        [Tooltip("«ИсторияИгрока»: эпилог по абзацам, он же воспоминания в меню.")]
        [SerializeField] private StoryFragments story;
        [Tooltip("«Сценарий»: вступление, реплики между ходами, поздние реплики, финал.")]
        [SerializeField] private Scenario scenario;
        [Tooltip("«ТекстыИнтерфейса»: все подписи интерфейса.")]
        [SerializeField] private UiTexts texts;

        private GameLanguage subscribed;

        public event Action LanguageChanged;

        public GameLanguage LanguageAsset => language;
        public GirlCharacter Character => character;
        public PlayerQuestionBank PlayerQuestions => playerQuestions;
        public GirlQuestionBank GirlQuestions => girlQuestions;
        public StoryFragments Story => story;
        public Scenario Scenario => scenario;
        public UiTexts Texts => texts;
        public Language CurrentLanguage => language != null ? language.Current : Language.Russian;

        private void OnEnable()
        {
            if (language != null)
            {
                subscribed = language;
                subscribed.OnLanguageChanged += HandleLanguageChanged;
            }
        }

        private void OnDisable()
        {
            if (subscribed != null)
            {
                subscribed.OnLanguageChanged -= HandleLanguageChanged;
                subscribed = null;
            }
        }

        public string Ui(string id)
        {
            return texts != null ? texts.Get(id, CurrentLanguage) : string.Empty;
        }

        public string UiFormat(string id, params object[] args)
        {
            return TextBank.Format(Ui(id), args);
        }

        public Func<string> UiText(string id, params object[] args)
        {
            return () => UiFormat(id, TextBank.ResolveArgs(args));
        }

        public string Text(LocalizedText text, UnityEngine.Object owner, string entry)
        {
            return text.Get(CurrentLanguage, owner, entry);
        }

        public void CollectProblems(List<string> problems)
        {
            if (character != null && character.HasEmptySituations)
            {
                problems.Add($"'{character.name}' has situations without lines: fill it from JSON");
            }
            if (playerQuestions != null && playerQuestions.Count == 0)
            {
                problems.Add($"'{playerQuestions.name}' is empty: fill it from JSON");
            }
            if (girlQuestions != null && girlQuestions.Count == 0)
            {
                problems.Add($"'{girlQuestions.name}' is empty: fill it from JSON");
            }
            if (story != null && story.Count == 0)
            {
                problems.Add($"'{story.name}' is empty: fill it from JSON");
            }
            if (scenario == null)
            {
                problems.Add($"{name} -> DialogueHub -> Scenario is not assigned");
            }
            if (texts != null && texts.Count == 0)
            {
                problems.Add($"'{texts.name}' is empty: fill it from JSON");
            }
        }

        private void HandleLanguageChanged(Language value)
        {
            LanguageChanged?.Invoke();
        }
    }
}
