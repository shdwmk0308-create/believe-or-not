using System;
using System.Collections;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public struct MatchTimings
    {
        public float BannerDuration;
        public float RoundStartPause;
        public float RoundEndPause;
        public float DealInterval;
    }

    public sealed class MatchFlow
    {
        private readonly TableController table;
        private readonly DeckView deck;
        private readonly GirlController girl;
        private readonly GameUI ui;
        private readonly GameHud hud;
        private readonly TurnSignalTracker tracker;
        private readonly TurnFlow turns;
        private readonly DialogueHub dialogues;
        private readonly MatchEndFlow endFlow;
        private readonly EpilogueScreen epilogue;
        private readonly MatchTimings timings;
        private GameRules rules;
        private RevealFlow reveal;
        private ScenarioFlow scenario;
        private TutorialFlow tutorial;
        private PlayerStory story;
        private int announcedRound;
        private bool wasIntroPlayed;
        private bool wasQuestionThisTurn;

        public event Action IntroStarted;
        public event Action<int> RoundStarting;
        public event Action<PlayerId?> RoundFinished;
        public event Action<PlayerId> MatchFinished;

        public MatchFlow(TableController table, DeckView deck, GirlController girl, GameUI ui, GameHud hud, TurnSignalTracker tracker, TurnFlow turns, DialogueHub dialogues, MatchEndFlow endFlow, EpilogueScreen epilogue, MatchTimings timings)
        {
            this.table = table;
            this.deck = deck;
            this.girl = girl;
            this.ui = ui;
            this.hud = hud;
            this.tracker = tracker;
            this.turns = turns;
            this.dialogues = dialogues;
            this.endFlow = endFlow;
            this.epilogue = epilogue;
            this.timings = timings;
        }

        public void Configure(GameRules rules, RevealFlow reveal, ScenarioFlow scenario, TutorialFlow tutorial, PlayerStory story)
        {
            this.rules = rules;
            this.reveal = reveal;
            this.scenario = scenario;
            this.tutorial = tutorial;
            this.story = story;
            announcedRound = 0;
        }

        public void MarkQuestionAsked()
        {
            wasQuestionThisTurn = true;
        }

        public IEnumerator Play()
        {
            bool isFirstRound = true;
            bool isIntroNow = false;
            if (!wasIntroPlayed && scenario.HasIntro)
            {
                wasIntroPlayed = true;
                isIntroNow = true;
                hud.ResetHealth();
                hud.RefreshRounds();
                IntroStarted?.Invoke();
                yield return scenario.PlayIntro();
            }
            while (true)
            {
                yield return PlayRound(isFirstRound, isIntroNow);
                isFirstRound = false;
                if (rules.IsGameOver)
                {
                    break;
                }
                rules.StartNextRound();
            }
            turns.Phase = TurnPhase.MatchEnd;
            ui.HideAll();
            MatchFinished?.Invoke(rules.Match.MatchWinner.Value);
            yield return endFlow.Play(rules.Match, story, scenario, epilogue);
        }

        private IEnumerator PlayRound(bool isFirstRound, bool isIntroJustPlayed)
        {
            yield return StartRound();
            yield return GreetRound(isFirstRound, isIntroJustPlayed);
            while (!rules.IsRoundOver)
            {
                wasQuestionThisTurn = false;
                yield return rules.ActivePlayer == PlayerId.Human ? turns.PlayerTurn() : turns.GirlTurn();
                if (!rules.IsRoundOver)
                {
                    yield return scenario.AfterTurn(wasQuestionThisTurn);
                }
            }
            yield return FinishRound();
        }

        private IEnumerator StartRound()
        {
            turns.Phase = TurnPhase.Dealing;
            turns.ClearPendingDraws();
            reveal.StartRound();
            tracker.ResetRound();
            table.ClearAll();
            ui.HideAll();
            deck.Init(rules.Config.DeckSize, rules.DeckCount);
            hud.ResetHealth();
            hud.RefreshRounds();
            int round = rules.Match.RoundNumber;
            RoundStarting?.Invoke(round);
            yield return new WaitForSeconds(timings.RoundStartPause);
            yield return ui.ShowBanner(dialogues.UiText(UiTextIds.RoundStart, round), timings.BannerDuration);
            rules.Deal();
            yield return turns.PlayPendingDraws(timings.DealInterval);
            yield return tutorial.Show(TutorialStep.Goal);
        }

        private IEnumerator GreetRound(bool isFirstRound, bool isIntroJustPlayed)
        {
            int round = rules.Match.RoundNumber;
            if (isFirstRound && !isIntroJustPlayed)
            {
                yield return girl.Say(GirlSituation.GameStart);
            }
            else if (round > 1 && round != announcedRound)
            {
                yield return girl.Say(round == 2 ? GirlSituation.RoundTwoStart : GirlSituation.RoundThreeStart);
            }
            announcedRound = round;
        }

        private IEnumerator FinishRound()
        {
            turns.Phase = TurnPhase.RoundEnd;
            ui.HideAll();
            hud.RefreshRounds();
            PlayerId? winner = rules.Match.LastRoundWinner;
            girl.SetPlayerWins(rules.Match.GetWins(PlayerId.Human));
            RoundFinished?.Invoke(winner);
            string id = !winner.HasValue ? UiTextIds.RoundDraw : winner.Value == PlayerId.Human ? UiTextIds.PlayerRoundWin : UiTextIds.GirlRoundWin;
            ui.ShowBanner(dialogues.UiText(id), timings.BannerDuration);
            if (winner.HasValue)
            {
                yield return girl.Say(winner.Value == PlayerId.Human ? GirlSituation.RoundLost : GirlSituation.RoundWon);
            }
            yield return new WaitForSeconds(timings.RoundEndPause);
            yield return endFlow.ShowSummary(reveal.Stats);
        }
    }
}
