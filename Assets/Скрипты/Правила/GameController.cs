using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class GameController : MonoBehaviour
    {
        [Header("Ссылки")]
        [SerializeField] private GameSettings settings;
        [Tooltip("Объект «Диалоги»: все реплики, вопросы, история, тексты интерфейса и язык.")]
        [SerializeField] private DialogueHub dialogues;
        [SerializeField] private TableController table;
        [SerializeField] private DeckView deck;
        [SerializeField] private GirlController girl;
        [SerializeField] private GirlTellsView tellsView;
        [SerializeField] private GameUI ui;
        [SerializeField] private SceneLoader sceneLoader;

        [Header("Здоровье, раунды, доверие")]
        [SerializeField] private HealthBarView playerHealth;
        [SerializeField] private HealthBarView girlHealth;
        [SerializeField] private RoundIndicatorView roundIndicator;
        [SerializeField] private TrustIndicatorView trustIndicator;
        [SerializeField] private RoundSummaryView roundSummary;

        [Header("Вопросы")]
        [SerializeField] private PlayerQuestionPanel playerQuestionPanel;
        [SerializeField] private GirlQuestionPanel girlQuestionPanel;

        [Header("Сценарий")]
        [Tooltip("«Интерфейс/Разговор»: вступление, реплики между ходами, вопросы и ответы, финал.")]
        [SerializeField] private DialogueBox dialogueBox;

        [Header("Конец матча")]
        [SerializeField] private MatchEndScreen defeatScreen;
        [Tooltip("«Интерфейс/Эпилог»: после финала, когда ты выиграл матч.")]
        [SerializeField] private EpilogueScreen epilogue;

        [Header("Настройки")]
        [SerializeField] private PlayerId firstPlayer = PlayerId.Human;
        [SerializeField] private float bannerDuration = 1f;
        [SerializeField] private float girlThinkTime = 1f;
        [SerializeField] private RevealTimings revealTimings = new RevealTimings { RevealInterval = 0.25f, RevealPause = 0.6f, DamagePause = 0.5f, ResultPause = 1.2f };
        [SerializeField] private float questionResultPause = 1.5f;
        [SerializeField] private float roundEndPause = 1.5f;
        [SerializeField] private float roundStartPause = 0.4f;
        [SerializeField] private float dealInterval = 0.12f;

        private readonly TurnSignalTracker tracker = new TurnSignalTracker();
        private GameRules rules;
        private GirlBrain brain;
        private TellSchedule tellSchedule;
        private QuestionFlow questions;
        private PlayerTurnInput input;
        private GameHud hud;
        private MatchEndFlow endFlow;
        private RevealFlow reveal;
        private ScenarioFlow scenario;
        private TutorialFlow tutorial;
        private TurnFlow turns;
        private MatchFlow match;
        private MatchLog log;
        private IRandom random;

        public event Action<GameRules> OnMatchStarted;
        public event Action OnIntroStarted;
        public event Action<int> OnRoundStarting;
        public event Action<PlayerId?> OnRoundFinished;
        public event Action<PlayerId> OnMatchFinished;
        public event Action<HealthChange, int> OnHealthShown;
        public event Action<RoundResult> OnRevealResolved;
        public event Action<TrustChange> OnTrustShown;
        public event Action<PlayerId> OnQuestionStarted;
        public event Action<bool> OnAnswerShown;
        public event Action OnStoryStarted;

        public TurnPhase Phase => turns != null ? turns.Phase : TurnPhase.Dealing;

        public GameRules Rules => rules;

        public GameSettings Settings => settings;

        public DialogueHub Dialogues => dialogues;

        public GirlBrain Brain => brain;

        public PlayerSignals LastPlayerSignals => tracker.Last;

        private RuleToggles Toggles => rules != null ? rules.Toggles : RuleToggles.All;

        private GirlCharacter Character => dialogues.Character;

        private int StrongMomentCards => settings.Effects != null ? settings.Effects.StrongMomentCards : 3;

        private void Awake()
        {
            input = new PlayerTurnInput(table, ui, tracker);
            input.Bind(() => rules);
            hud = new GameHud(playerHealth, girlHealth, roundIndicator, trustIndicator, dialogues);
            endFlow = new MatchEndFlow(dialogues, girl, roundSummary, defeatScreen, dialogues.UiText);
            endFlow.StoryStarted += () => OnStoryStarted?.Invoke();
            turns = new TurnFlow(table, deck, girl, tellsView, ui, input, tracker, dialogues, bannerDuration, girlThinkTime, revealTimings);
            match = new MatchFlow(table, deck, girl, ui, hud, tracker, turns, dialogues, endFlow, epilogue, new MatchTimings { BannerDuration = bannerDuration, RoundStartPause = roundStartPause, RoundEndPause = roundEndPause, DealInterval = dealInterval });
            match.IntroStarted += () => OnIntroStarted?.Invoke();
            match.RoundStarting += round => OnRoundStarting?.Invoke(round);
            match.RoundFinished += winner => OnRoundFinished?.Invoke(winner);
            match.MatchFinished += winner => OnMatchFinished?.Invoke(winner);
        }

        private void OnEnable()
        {
            Subscribe(true);
        }

        private void OnDisable()
        {
            Subscribe(false);
            UnsubscribeRules();
        }

        private void Start()
        {
            StartNewGame();
        }

        public void StartNewGame()
        {
            StopAllCoroutines();
            UnsubscribeRules();
            rules = null;
            if (!ValidateSetup())
            {
                return;
            }
            PrepareScene();
            GameConfig config = settings.CreateConfig(Character.CreateTrustConfig());
            CreateMatch(config);
            ui.ConfigureKindButtons(config.Contains, table.GetName);
            ui.SetSelectionCount(0, config.MaxCardsPerPlay);
            OnMatchStarted?.Invoke(rules);
            StartCoroutine(match.Play());
        }

        private void Subscribe(bool isSubscribing)
        {
            input?.Subscribe(isSubscribing);
            SubscribePanels(isSubscribing);
            SubscribeEndScreens(isSubscribing);
            if (dialogues != null)
            {
                dialogues.LanguageChanged -= RefreshTexts;
                if (isSubscribing)
                {
                    dialogues.LanguageChanged += RefreshTexts;
                }
            }
        }

        private void SubscribePanels(bool isSubscribing)
        {
            if (ui != null)
            {
                ui.OnVerdictChosen -= HandleVerdictChosen;
                if (isSubscribing)
                {
                    ui.OnVerdictChosen += HandleVerdictChosen;
                }
            }
            if (playerQuestionPanel != null)
            {
                playerQuestionPanel.OnChosen -= HandleOptionChosen;
                if (isSubscribing)
                {
                    playerQuestionPanel.OnChosen += HandleOptionChosen;
                }
            }
            if (girlQuestionPanel != null)
            {
                girlQuestionPanel.OnChosen -= HandleOptionChosen;
                if (isSubscribing)
                {
                    girlQuestionPanel.OnChosen += HandleOptionChosen;
                }
            }
        }

        private void SubscribeEndScreens(bool isSubscribing)
        {
            if (defeatScreen != null)
            {
                defeatScreen.OnRestartRequested -= StartNewGame;
                defeatScreen.OnMenuRequested -= HandleMenuRequested;
                if (isSubscribing)
                {
                    defeatScreen.OnRestartRequested += StartNewGame;
                    defeatScreen.OnMenuRequested += HandleMenuRequested;
                }
            }
            if (epilogue != null)
            {
                epilogue.OnRestartRequested -= StartNewGame;
                epilogue.OnMenuRequested -= HandleMenuRequested;
                if (isSubscribing)
                {
                    epilogue.OnRestartRequested += StartNewGame;
                    epilogue.OnMenuRequested += HandleMenuRequested;
                }
            }
        }

        private bool ValidateSetup()
        {
            List<string> missing = new List<string>();
            if (settings == null)
            {
                missing.Add($"{name} -> GameController -> Settings");
            }
            else
            {
                settings.CollectProblems(missing);
            }
            dialogues.CollectProblems(missing);
            table.CollectMissingReferences(missing, settings != null ? settings.MaxCardsPerPlay : 1);
            if (missing.Count == 0)
            {
                return true;
            }
            Debug.LogError("Game was not started, the scene or data assets are incomplete (see the scene setup document):\n- " + string.Join("\n- ", missing), this);
            return false;
        }

        private void PrepareScene()
        {
            girl.Initialize(Character, settings.Effects, dialogues);
            ui.Initialize(dialogues);
            HideOverlays();
            girl.ResetState();
            table.ClearAll();
            table.Initialize(settings, dialogues);
        }

        private void CreateMatch(GameConfig config)
        {
            random = new SystemRandom(Environment.TickCount);
            rules = new GameRules(config, random, firstPlayer);
            brain = new GirlBrain(Character.CreateBrainSettings(settings.Difficulty, Toggles.SignalReading));
            tellSchedule = settings.Tells != null ? settings.Tells.CreateSchedule() : new TellSchedule(null);
            scenario = new ScenarioFlow(dialogues, dialogueBox, girl, rules, random);
            tutorial = new TutorialFlow(dialogues, dialogueBox, girl, new TutorialProgress(new PlayerPrefsOptionsStorage()), rules);
            questions = new QuestionFlow(dialogues, girl, scenario, playerQuestionPanel, girlQuestionPanel, rules, random, settings.QuestionChoices, questionResultPause, tutorial);
            questions.QuestionStarted += asker =>
            {
                match.MarkQuestionAsked();
                OnQuestionStarted?.Invoke(asker);
            };
            questions.AnswerShown += correct => OnAnswerShown?.Invoke(correct);
            log = Toggles.MatchLog ? MatchLog.Open() : null;
            hud.Configure(rules, settings.Effects);
            reveal = new RevealFlow(rules, brain, table, girl, hud, questions, log, dialogues.UiText, revealTimings, StrongMomentCards, Character.NotableTrustChange);
            reveal.HealthShown += (change, cards) => OnHealthShown?.Invoke(change, cards);
            reveal.RevealResolved += result => OnRevealResolved?.Invoke(result);
            reveal.TrustShown += change => OnTrustShown?.Invoke(change);
            turns.Configure(rules, brain, tellSchedule, random, reveal, tutorial);
            match.Configure(rules, reveal, scenario, tutorial, new PlayerStory(dialogues.Story.Count, new PlayerPrefsProgressStorage()));
        }

        private void HideOverlays()
        {
            ui.HideAll();
            playerQuestionPanel.Hide();
            girlQuestionPanel.Hide();
            roundSummary.Hide();
            defeatScreen.Hide();
            epilogue.Hide();
            dialogueBox.Hide();
        }

        private void RefreshTexts()
        {
            if (rules == null)
            {
                return;
            }
            ui.RefreshTexts();
            hud.RefreshTexts();
            table.RefreshTexts();
            playerQuestionPanel.RefreshTexts();
            girlQuestionPanel.RefreshTexts();
            roundSummary.RefreshTexts();
            defeatScreen.RefreshTexts();
            dialogueBox.RefreshTexts();
            epilogue.RefreshTexts();
        }

        private void UnsubscribeRules()
        {
            turns?.Detach();
            if (reveal != null)
            {
                reveal.Detach();
                reveal = null;
            }
        }

        private void HandleMenuRequested()
        {
            if (sceneLoader != null)
            {
                sceneLoader.LoadMenu();
            }
        }

        private void HandleVerdictChosen(Verdict verdict)
        {
            turns?.ChooseVerdict(verdict);
        }

        private void HandleOptionChosen(int index)
        {
            questions?.Choose(index);
        }
    }
}
