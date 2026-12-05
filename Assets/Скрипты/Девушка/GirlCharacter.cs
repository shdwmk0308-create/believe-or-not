using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    [CreateAssetMenu(fileName = "ПерсонажДевушки", menuName = "Верю-Не верю/Персонаж девушки")]
    public sealed class GirlCharacter : ScriptableObject
    {
        [SerializeField] private ExpressionSprites[] expressions;

        [Header("Лицо по ходу игры")]
        [Tooltip("Этапы лица. Когда игрок выиграл в матче не меньше раундов, чем «From Player Wins», этот спрайт заменяет спрайты выражений. Новый матч начинается с обычного лица.")]
        [SerializeField] private FaceStage[] faceStages;

        [Header("Исходник реплик")]
        [Tooltip("«Реплики_Девушки.json»: ключи совпадают с именами списков ниже, каждая реплика {\"ru\":\"...\",\"en\":\"...\",\"isPlaceholder\":true}. Пункт меню «Заполнить из JSON» перезаписывает все реплики, выражения лица не трогает.")]
        [SerializeField] private TextAsset sourceJson;

        [Header("Начало и вердикты")]
        [Tooltip("Первая фраза в начале матча.")]
        [SerializeField] private LineSet gameStart = new LineSet(GirlExpression.Smile);
        [Tooltip("Она говорит «верю» на твоё заявление.")]
        [SerializeField] private LineSet believes = new LineSet(GirlExpression.Neutral);
        [Tooltip("Она говорит «не верю» на твоё заявление.")]
        [SerializeField] private LineSet disbelieves = new LineSet(GirlExpression.Sly);

        [Header("Она заметила твой сигнал (вместо «не верю»)")]
        [Tooltip("Решение «не верю» в основном из-за числа карт, которое ты выкладываешь.")]
        [SerializeField] private LineSet noticedCardCount = new LineSet(GirlExpression.Sly);
        [Tooltip("Решение «не верю» в основном из-за того, как долго ты думал.")]
        [SerializeField] private LineSet noticedDecisionTime = new LineSet(GirlExpression.Sly);
        [Tooltip("Решение «не верю» в основном из-за того, что ты перебирал карты.")]
        [SerializeField] private LineSet noticedSelectionChanges = new LineSet(GirlExpression.Sly);
        [Tooltip("Решение «не верю» в основном из-за того, что ты снова назвал недавний вид.")]
        [SerializeField] private LineSet noticedRepeatedKind = new LineSet(GirlExpression.Sly);

        [Header("Вскрытие")]
        [Tooltip("Её поймали на лжи.")]
        [SerializeField] private LineSet caughtLying = new LineSet(GirlExpression.Surprised);
        [Tooltip("Она угадала, что ты врёшь.")]
        [SerializeField] private LineSet guessedRight = new LineSet(GirlExpression.Smile);
        [Tooltip("Она ошиблась с «не верю» — ты говорил правду.")]
        [SerializeField] private LineSet guessedWrong = new LineSet(GirlExpression.Surprised);

        [Header("Крупные ставки")]
        [Tooltip("Её поймали на лжи с большим числом карт (от порога «Сильный момент» в «НастройкиЭффектов»).")]
        [SerializeField] private LineSet tookDamage = new LineSet(GirlExpression.Sad);
        [Tooltip("Она поймала тебя с большим числом карт или ты зря её обвинил.")]
        [SerializeField] private LineSet dealtDamage = new LineSet(GirlExpression.Sly);

        [Header("Раунды и матч")]
        [Tooltip("Она выиграла раунд.")]
        [SerializeField] private LineSet roundWon = new LineSet(GirlExpression.Smile);
        [Tooltip("Она проиграла раунд.")]
        [SerializeField] private LineSet roundLost = new LineSet(GirlExpression.Sad);
        [Tooltip("Она выиграла матч (перед экраном поражения игрока).")]
        [SerializeField] private LineSet matchWon = new LineSet(GirlExpression.Sly);
        [Tooltip("Она проиграла матч. Звучит, только если в «Сценарий» нет финала.")]
        [SerializeField] private LineSet matchLost = new LineSet(GirlExpression.Surprised);
        [Tooltip("Начало второго раунда.")]
        [SerializeField] private LineSet roundTwoStart = new LineSet(GirlExpression.Sly);
        [Tooltip("Начало третьего (и следующих) раундов.")]
        [SerializeField] private LineSet roundThreeStart = new LineSet(GirlExpression.Sly);

        [Header("Заявления")]
        [Tooltip("Реакция на твоё заявление из 3 карт.")]
        [SerializeField] private LineSet claimThreeCards = new LineSet(GirlExpression.Surprised);
        [Tooltip("Реакция на твоё заявление из 4 карт.")]
        [SerializeField] private LineSet claimFourCards = new LineSet(GirlExpression.Surprised);
        [Tooltip("Её собственное заявление. {0} — текст вида «2 × Лиса».")]
        [SerializeField] private LineSet girlClaim = new LineSet(GirlExpression.Neutral);

        [Header("Вопросы")]
        [Tooltip("Реакция на твой верный ответ.")]
        [SerializeField] private LineSet correctAnswer = new LineSet(GirlExpression.Smile);
        [Tooltip("Реакция на твой неверный ответ.")]
        [SerializeField] private LineSet wrongAnswer = new LineSet(GirlExpression.Sad);

        [Header("Доверие")]
        [Tooltip("Доверие заметно выросло.")]
        [SerializeField] private LineSet trustUp = new LineSet(GirlExpression.Smile);
        [Tooltip("Доверие заметно упало.")]
        [SerializeField] private LineSet trustDown = new LineSet(GirlExpression.Sad);

        [Header("Решение «верю / не верю»")]
        [Tooltip("Базовый шанс «верю» без поправок.")]
        [SerializeField, Range(0f, 1f)] private float believeChance = 0.5f;
        [Tooltip("Шанс «верю», если правда возможна только при Хамелеонах в составе и для этого нужны все ещё не виденные Хамелеоны (при полном весе подсчёта карт).")]
        [SerializeField, Range(0f, 1f)] private float emptyKindBelieveChance = 0.1f;
        [Tooltip("Сдвиг по счёту карт: + когда все копии вида и Хамелеоны ещё не видны, − у нуля. Умножается на вес подсчёта карт из «СложностьДевушки».")]
        [SerializeField, Range(0f, 1f)] private float kindCountMaxShift = 0.2f;
        [Tooltip("Сколько последних вскрытых заявлений игрока она помнит.")]
        [SerializeField, Min(0)] private int profileWindow = 6;
        [Tooltip("Предел сдвига по истории вранья игрока. Умножается на вес профиля из «СложностьДевушки».")]
        [SerializeField, Range(0f, 1f)] private float profileMaxShift = 0.15f;
        [Tooltip("Осторожность после того, как её поймали на лжи или она ошиблась.")]
        [SerializeField, Range(0f, 1f)] private float cautionShift = 0.15f;
        [Tooltip("Уверенность после удачной догадки.")]
        [SerializeField, Range(0f, 1f)] private float confidenceShift = 0.1f;
        [Tooltip("Сколько её решений длится настроение.")]
        [SerializeField, Min(0)] private int moodDuration = 2;
        [Tooltip("Шанс «верю», если заявлено больше карт, чем может быть с учётом Хамелеонов (при полном весе подсчёта карт).")]
        [SerializeField, Range(0f, 1f)] private float impossibleBelieveChance = 0.05f;

        [Header("Чтение сигналов игрока")]
        [Tooltip("Наибольший сдвиг шанса «верю» от одного сигнала при весе 1 и чёткой закономерности.")]
        [SerializeField, Range(0f, 1f)] private float signalMaxShift = 0.3f;
        [Tooltip("Если главный фактор решения — сигнал и он сдвинул шанс сильнее этого числа, она говорит реплику из группы «Она заметила».")]
        [SerializeField, Range(0f, 1f)] private float notableSignalShift = 0.12f;

        [Header("Доверие: изменения и влияние")]
        [Tooltip("Доверие в начале матча (0–100).")]
        [SerializeField, Range(0, 100)] private int startTrust = TrustMeter.Neutral;
        [Tooltip("Она поймала игрока на лжи.")]
        [SerializeField, Range(-50, 50)] private int caughtLyingTrust = -8;
        [Tooltip("Она сказала «Не верю», а игрок говорил правду.")]
        [SerializeField, Range(-50, 50)] private int wrongDisbeliefTrust = 6;
        [Tooltip("На сколько доверие каждый ход возвращается к стартовому.")]
        [SerializeField, Range(0, 20)] private int trustDriftPerTurn = 2;
        [Tooltip("Наибольший сдвиг шанса «верю» от доверия: (доверие − 50) / 50 × это число.")]
        [SerializeField, Range(0f, 1f)] private float maxTrustShift = 0.25f;
        [Tooltip("Насколько должно измениться доверие, чтобы она это прокомментировала.")]
        [SerializeField, Range(1, 100)] private int notableTrustChange = 12;

        [Header("Выкладывание карт")]
        [Tooltip("Веса выкладывания 1, 2, 3, 4 карт. Шанс соврать — в «СложностьДевушки». Хамелеонов она добавляет, только когда без них правда невозможна.")]
        [SerializeField] private float[] cardCountWeights = { 0.4f, 0.3f, 0.2f, 0.1f };
        [SerializeField] private CardWeight[] cardWeights;

        public const int MinLinesPerSituation = 3;
        public static readonly GirlSituation[] Situations = (GirlSituation[])Enum.GetValues(typeof(GirlSituation));

        public int NotableTrustChange => Mathf.Max(1, notableTrustChange);

        public TextAsset SourceJson => sourceJson;

        public bool HasEmptySituations
        {
            get
            {
                for (int i = 0; i < Situations.Length; i++)
                {
                    if (GetLines(Situations[i]).Lines.Count == 0)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        private void OnValidate()
        {
            AssetProblems.Report(this, CollectProblems());
        }

        public static string Key(GirlSituation situation)
        {
            string text = situation.ToString();
            return char.ToLowerInvariant(text[0]) + text.Substring(1);
        }

        public LineSet GetLines(GirlSituation situation)
        {
            return GirlLineFields.Get(this, situation);
        }

        public string GetLine(GirlSituation situation, int index, Language language)
        {
            IReadOnlyList<LocalizedText> lines = GetLines(situation).Lines;
            if (index < 0 || index >= lines.Count)
            {
                return string.Empty;
            }
            return lines[index].Get(language, this, Key(situation) + " " + index);
        }

        public GirlBrainSettings CreateBrainSettings(GirlDifficulty difficulty, bool isReadingSignals = true)
        {
            GirlBrainSettings settings = new GirlBrainSettings
            {
                BelieveChance = believeChance,
                EmptyKindBelieveChance = emptyKindBelieveChance,
                ImpossibleBelieveChance = impossibleBelieveChance,
                KindCountMaxShift = kindCountMaxShift,
                ProfileWindow = profileWindow,
                ProfileMaxShift = profileMaxShift,
                CautionShift = cautionShift,
                ConfidenceShift = confidenceShift,
                MoodDuration = moodDuration,
                MaxTrustShift = maxTrustShift,
                SignalMaxShift = signalMaxShift,
                NotableSignalShift = notableSignalShift,
                IsReadingSignals = isReadingSignals,
                Difficulty = difficulty != null ? difficulty.CreateTable() : new DifficultyTable()
            };
            if (cardCountWeights != null)
            {
                double[] weights = new double[cardCountWeights.Length];
                for (int i = 0; i < weights.Length; i++)
                {
                    weights[i] = cardCountWeights[i];
                }
                settings.CardCountWeights = weights;
            }
            if (cardWeights != null)
            {
                for (int i = 0; i < cardWeights.Length; i++)
                {
                    settings.SetCardWeight(cardWeights[i].Kind, cardWeights[i].Weight);
                }
            }
            return settings;
        }

        public TrustConfig CreateTrustConfig()
        {
            return new TrustConfig(startTrust, caughtLyingTrust, wrongDisbeliefTrust, trustDriftPerTurn);
        }

        public bool TryGetStageSprites(int playerWins, out Sprite eyesOpen, out Sprite eyesClosed)
        {
            eyesOpen = null;
            eyesClosed = null;
            if (faceStages == null || faceStages.Length == 0)
            {
                return false;
            }
            List<int> thresholds = new List<int>(faceStages.Length);
            for (int i = 0; i < faceStages.Length; i++)
            {
                thresholds.Add(faceStages[i].EyesOpen != null ? faceStages[i].FromPlayerWins : int.MaxValue);
            }
            int stage = FaceStages.Pick(thresholds, playerWins);
            if (stage < 0)
            {
                return false;
            }
            eyesOpen = faceStages[stage].EyesOpen;
            eyesClosed = faceStages[stage].EyesClosed;
            return true;
        }

        public bool TryGetSprites(GirlExpression expression, out Sprite eyesOpen, out Sprite eyesClosed)
        {
            if (expressions != null)
            {
                for (int i = 0; i < expressions.Length; i++)
                {
                    if (expressions[i].Expression == expression)
                    {
                        eyesOpen = expressions[i].EyesOpen;
                        eyesClosed = expressions[i].EyesClosed;
                        return true;
                    }
                }
            }
            eyesOpen = null;
            eyesClosed = null;
            return false;
        }

        public string ToJson()
        {
            return GirlLineFields.ToJson(this);
        }

        public void FillFromJson(string json, bool shouldFillOnlyEmpty = false)
        {
            if (GirlLineFields.FillFromJson(this, json, shouldFillOnlyEmpty))
            {
                AssetProblems.MarkDirty(this);
            }
        }

        [ContextMenu("Заполнить из JSON")]
        public void FillFromSource()
        {
            if (sourceJson == null)
            {
                Debug.LogError($"'{name}': source JSON is not assigned", this);
                return;
            }
            FillFromJson(sourceJson.text);
        }

        public List<TextIssue> CollectIssues()
        {
            return GirlLineFields.CollectIssues(this);
        }

        public List<string> CollectProblems()
        {
            return LocalizedChecks.ToStrings(CollectIssues());
        }
    }
}
