using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    [CreateAssetMenu(fileName = "НастройкиИгры", menuName = "Верю-Не верю/Настройки игры")]
    public sealed class GameSettings : ScriptableObject
    {
        [SerializeField] private CardData[] animals;
        [SerializeField, Min(0)] private int copiesPerKind = 4;
        [SerializeField, Min(0)] private int handSize = 5;
        [SerializeField, Min(1)] private int maxCardsPerPlay = 4;
        [Tooltip("Хамелеон — обычная карта колоды, её нельзя назвать в заявлении, в составе выложенных карт она подходит под любой названный вид.")]
        [SerializeField] private CardData chameleon;
        [Tooltip("Сколько Хамелеонов в колоде.")]
        [SerializeField, Min(0)] private int chameleonCopies = 4;

        [Header("Здоровье и урон")]
        [SerializeField, Min(1)] private int startHealth = 100;
        [SerializeField, Min(0)] private int damagePerCard = 10;
        [SerializeField, Min(0f)] private float wrongAccusationMultiplier = 0.5f;

        [Header("Раунды")]
        [SerializeField, Min(1)] private int maxRounds = 3;
        [SerializeField, Min(1)] private int roundsToWin = 2;

        [Header("Вопросы")]
        [SerializeField, Min(0)] private int correctAnswerHeal = 10;
        [SerializeField, Min(0)] private int wrongAnswerDamage = 5;
        [SerializeField, Min(1)] private int questionChoices = 3;

        [Header("Сложность")]
        [Tooltip("«СложностьДевушки»: как она считает карты и читает сигналы игрока по раундам.")]
        [SerializeField] private GirlDifficulty difficulty;
        [Tooltip("«ПризнакиДевушки»: её поведение, когда она врёт.")]
        [SerializeField] private GirlTells tells;

        [Header("Плейтест")]
        [Tooltip("«ВариантПравил»: какие системы включены.")]
        [SerializeField] private RuleVariant rules;

        [Header("Эффекты и звук")]
        [Tooltip("«НастройкиЭффектов».")]
        [SerializeField] private EffectsSettings effects;
        [Tooltip("«БиблиотекаЗвуков».")]
        [SerializeField] private SoundLibrary sounds;

        public IReadOnlyList<CardData> Animals => animals ?? Array.Empty<CardData>();

        public GirlDifficulty Difficulty => difficulty;

        public GirlTells Tells => tells;

        public RuleVariant Rules => rules;

        public int ChameleonCopies => Mathf.Max(0, chameleonCopies);

        public EffectsSettings Effects => effects;

        public SoundLibrary Sounds => sounds;

        public int QuestionChoices => Mathf.Max(1, questionChoices);

        public int CopiesPerKind => copiesPerKind;

        public int HandSize => handSize;

        public int MaxCardsPerPlay => Mathf.Max(1, maxCardsPerPlay);

        public CardData Chameleon => chameleon;

        public MatchConfig CreateMatchConfig(TrustConfig trust = null)
        {
            return new MatchConfig(Mathf.Max(1, startHealth), Mathf.Max(0, damagePerCard), Mathf.Max(0f, wrongAccusationMultiplier), Mathf.Max(1, maxRounds), Mathf.Max(1, roundsToWin), Mathf.Max(0, correctAnswerHeal), Mathf.Max(0, wrongAnswerDamage), trust, rules != null ? rules.CreateToggles() : RuleToggles.All);
        }

        public void CollectProblems(List<string> problems)
        {
            CollectCardProblems(problems);
            RequireAsset(problems, difficulty, "Difficulty");
            RequireAsset(problems, tells, "Tells");
            RequireAsset(problems, rules, "Rules");
            RequireAsset(problems, effects, "Effects");
            RequireAsset(problems, sounds, "Sounds");
        }

        public GameConfig CreateConfig(TrustConfig trust = null)
        {
            List<CardKind> kinds = new List<CardKind>();
            IReadOnlyList<CardData> list = Animals;
            for (int i = 0; i < list.Count; i++)
            {
                CardData data = list[i];
                if (data == null)
                {
                    continue;
                }
                if (!CardKinds.IsAnimal(data.Kind))
                {
                    Debug.LogError($"'{data.name}' is not an animal and is skipped", this);
                    continue;
                }
                if (kinds.Contains(data.Kind))
                {
                    Debug.LogError($"Kind {data.Kind} is listed twice", this);
                    continue;
                }
                kinds.Add(data.Kind);
            }
            return new GameConfig(kinds, copiesPerKind, handSize, MaxCardsPerPlay, CreateMatchConfig(trust), ChameleonCopies);
        }

        public CardData GetData(CardKind kind)
        {
            if (chameleon != null && chameleon.Kind == kind)
            {
                return chameleon;
            }
            IReadOnlyList<CardData> list = Animals;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].Kind == kind)
                {
                    return list[i];
                }
            }
            return null;
        }

        public string GetName(CardKind kind, Language language)
        {
            CardData data = GetData(kind);
            return data != null ? data.GetName(language) : kind.ToString();
        }

        private void CollectCardProblems(List<string> problems)
        {
            int valid = 0;
            IReadOnlyList<CardData> list = Animals;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == null)
                {
                    problems.Add($"'{name}' -> Animals: element {i} is empty");
                }
                else if (CardKinds.IsAnimal(list[i].Kind))
                {
                    valid++;
                }
            }
            if (valid == 0)
            {
                problems.Add($"'{name}' -> Animals: no animal cards");
            }
            if (chameleon == null)
            {
                problems.Add($"'{name}' -> Chameleon: not assigned");
            }
            if (chameleon != null && chameleon.Kind != CardKind.Chameleon)
            {
                problems.Add($"'{name}' -> Chameleon: '{chameleon.name}' has Kind {chameleon.Kind}, expected Chameleon");
            }
        }

        private void RequireAsset(List<string> problems, UnityEngine.Object asset, string field)
        {
            if (asset == null)
            {
                problems.Add($"'{name}' -> {field} is not assigned");
            }
        }
    }
}
