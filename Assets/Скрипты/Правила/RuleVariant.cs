using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    [CreateAssetMenu(fileName = "ВариантПравил", menuName = "Верю-Не верю/Вариант правил")]
    public sealed class RuleVariant : ScriptableObject
    {
        [Header("Системы")]
        [Tooltip("Полоски здоровья и урон. Выключено: раунд выигрывает тот, кто меньше ошибся (поймали на лжи, зря обвинил, неверно ответил).")]
        [SerializeField] private bool health = true;
        [Tooltip("Шкала доверия и её влияние на шанс «верю».")]
        [SerializeField] private bool trust = true;
        [Tooltip("Её признаки, когда она врёт («ПризнакиДевушки»).")]
        [SerializeField] private bool girlTells = true;
        [Tooltip("Она читает твои сигналы: время решения, перебор карт, число карт, повтор вида.")]
        [SerializeField] private bool signalReading = true;
        [Tooltip("Ты задаёшь ей вопрос, когда поймал её на лжи.")]
        [SerializeField] private bool playerQuestions = true;
        [Tooltip("Она задаёт тебе вопрос, когда поймала тебя на лжи.")]
        [SerializeField] private bool girlQuestions = true;

        [Header("Инструменты")]
        [Tooltip("Писать журнал партии (строка JSON на каждый ход) в папку MatchLogs рядом с сохранениями игры.")]
        [SerializeField] private bool matchLog = true;

        public RuleToggles CreateToggles()
        {
            return new RuleToggles
            {
                Health = health,
                Trust = trust,
                GirlTells = girlTells,
                SignalReading = signalReading,
                PlayerQuestions = playerQuestions,
                GirlQuestions = girlQuestions,
                MatchLog = matchLog
            };
        }
    }
}
