using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    [Serializable]
    public sealed class RoundDifficulty
    {
        [Tooltip("Насколько сильно она учитывает подсчёт карт (свои, вскрытые, свои закрытые в сбросе и Хамелеонов): 0 — не считает, 1 — в полную силу.")]
        [SerializeField, Range(0f, 1f)] private float cardCountingWeight = 1f;
        [Tooltip("Насколько сильно она учитывает, как часто игрок врал во вскрытых ходах.")]
        [SerializeField, Range(0f, 1f)] private float playerProfileWeight = 1f;
        [Tooltip("Не больше стольких одинаковых решений подряд (0 — без ограничения).")]
        [SerializeField, Range(0, 10)] private int maxSameDecisionStreak = 3;
        [Tooltip("Шанс её собственного вранья на своём ходу.")]
        [SerializeField, Range(0f, 1f)] private float lieChance = 0.4f;
        [Tooltip("Каждая карта сверх первой умножает её шанс «верю» на это число: меньше — сильнее недоверие к большим заявлениям.")]
        [SerializeField, Range(0f, 1f)] private float multiCardDistrustMultiplier = 0.8f;

        [Header("Чтение сигналов игрока (0 — не смотрит)")]
        [Tooltip("Сколько карт игрок выкладывает.")]
        [SerializeField, Range(0f, 1f)] private float cardCountSignal;
        [Tooltip("Сколько игрок думает от начала хода до «Выложить».")]
        [SerializeField, Range(0f, 1f)] private float decisionTimeSignal;
        [Tooltip("Сколько раз игрок менял выбор карт.")]
        [SerializeField, Range(0f, 1f)] private float selectionChangesSignal;
        [Tooltip("Называет ли игрок вид, который недавно уже называли.")]
        [SerializeField, Range(0f, 1f)] private float repeatedKindSignal;

        public RoundDifficulty()
        {
        }

        public RoundDifficulty(float cardCountingWeight, float playerProfileWeight, int maxSameDecisionStreak, float lieChance, float multiCardDistrustMultiplier, float cardCountSignal, float decisionTimeSignal, float selectionChangesSignal, float repeatedKindSignal)
        {
            this.cardCountingWeight = cardCountingWeight;
            this.playerProfileWeight = playerProfileWeight;
            this.maxSameDecisionStreak = maxSameDecisionStreak;
            this.lieChance = lieChance;
            this.multiCardDistrustMultiplier = multiCardDistrustMultiplier;
            this.cardCountSignal = cardCountSignal;
            this.decisionTimeSignal = decisionTimeSignal;
            this.selectionChangesSignal = selectionChangesSignal;
            this.repeatedKindSignal = repeatedKindSignal;
        }

        public float CardCountingWeight => cardCountingWeight;
        public float PlayerProfileWeight => playerProfileWeight;
        public int MaxSameDecisionStreak => maxSameDecisionStreak;
        public float LieChance => lieChance;
        public float MultiCardDistrustMultiplier => multiCardDistrustMultiplier;
        public float CardCountSignal => cardCountSignal;
        public float DecisionTimeSignal => decisionTimeSignal;
        public float SelectionChangesSignal => selectionChangesSignal;
        public float RepeatedKindSignal => repeatedKindSignal;

        public DifficultyProfile ToProfile()
        {
            return new DifficultyProfile(cardCountingWeight, playerProfileWeight, maxSameDecisionStreak, lieChance, multiCardDistrustMultiplier, new SignalWeights(cardCountSignal, decisionTimeSignal, selectionChangesSignal, repeatedKindSignal));
        }
    }

    [CreateAssetMenu(fileName = "СложностьДевушки", menuName = "Верю-Не верю/Сложность девушки")]
    public sealed class GirlDifficulty : ScriptableObject
    {
        [Tooltip("Профиль на каждый раунд матча: элемент 0 — раунд 1 и т. д. Переигровка ничьей берёт профиль своего номера раунда, раунды сверх списка — последний профиль.")]
        [SerializeField] private RoundDifficulty[] rounds = CreateDefaults();

        public IReadOnlyList<RoundDifficulty> Rounds => rounds ?? Array.Empty<RoundDifficulty>();

        public static RoundDifficulty[] CreateDefaults()
        {
            return new[]
            {
                new RoundDifficulty(0.4f, 0.3f, 3, 0.35f, 0.85f, 1f, 0f, 0f, 0f),
                new RoundDifficulty(0.7f, 0.6f, 4, 0.4f, 0.8f, 1f, 1f, 0f, 0f),
                new RoundDifficulty(1f, 1f, 5, 0.45f, 0.75f, 1f, 1f, 1f, 1f)
            };
        }

        public DifficultyTable CreateTable()
        {
            List<DifficultyProfile> profiles = new List<DifficultyProfile>();
            IReadOnlyList<RoundDifficulty> list = Rounds;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null)
                {
                    profiles.Add(list[i].ToProfile());
                }
            }
            return new DifficultyTable(profiles);
        }
    }
}
