using System;
using System.Collections;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class TurnFlow
    {
        private readonly Queue<CardDraw> pendingDraws = new Queue<CardDraw>();
        private readonly TableController table;
        private readonly DeckView deck;
        private readonly GirlController girl;
        private readonly GirlTellsView tellsView;
        private readonly GameUI ui;
        private readonly PlayerTurnInput input;
        private readonly TurnSignalTracker tracker;
        private readonly DialogueHub dialogues;
        private readonly float bannerDuration;
        private readonly float girlThinkTime;
        private readonly RevealTimings revealTimings;
        private GameRules rules;
        private GirlBrain brain;
        private TellSchedule tellSchedule;
        private IRandom random;
        private RevealFlow reveal;
        private TutorialFlow tutorial;
        private Verdict? chosenVerdict;
        private bool isWaitingForVerdict;

        public TurnFlow(TableController table, DeckView deck, GirlController girl, GirlTellsView tellsView, GameUI ui, PlayerTurnInput input, TurnSignalTracker tracker, DialogueHub dialogues, float bannerDuration, float girlThinkTime, RevealTimings revealTimings)
        {
            this.table = table;
            this.deck = deck;
            this.girl = girl;
            this.tellsView = tellsView;
            this.ui = ui;
            this.input = input;
            this.tracker = tracker;
            this.dialogues = dialogues;
            this.bannerDuration = bannerDuration;
            this.girlThinkTime = girlThinkTime;
            this.revealTimings = revealTimings;
        }

        public TurnPhase Phase { get; set; }

        private RuleToggles Toggles => rules.Toggles;

        public void Configure(GameRules rules, GirlBrain brain, TellSchedule tellSchedule, IRandom random, RevealFlow reveal, TutorialFlow tutorial)
        {
            Detach();
            this.rules = rules;
            this.brain = brain;
            this.tellSchedule = tellSchedule;
            this.random = random;
            this.reveal = reveal;
            this.tutorial = tutorial;
            chosenVerdict = null;
            isWaitingForVerdict = false;
            rules.OnCardReceived += pendingDraws.Enqueue;
        }

        public void Detach()
        {
            if (rules != null)
            {
                rules.OnCardReceived -= pendingDraws.Enqueue;
                rules = null;
            }
            pendingDraws.Clear();
        }

        public void ClearPendingDraws()
        {
            pendingDraws.Clear();
        }

        public void ChooseVerdict(Verdict verdict)
        {
            if (isWaitingForVerdict)
            {
                chosenVerdict = verdict;
            }
        }

        public IEnumerator PlayPendingDraws(float interval)
        {
            Coroutine last = null;
            while (pendingDraws.Count > 0)
            {
                CardDraw draw = pendingDraws.Dequeue();
                deck.SetCount(draw.DeckRemaining);
                last = table.DrawCard(draw.Player, draw.Kind, deck.SpawnPosition, deck.SpawnRotation);
                if (pendingDraws.Count > 0 && interval > 0f)
                {
                    yield return new WaitForSeconds(interval);
                }
            }
            if (last != null)
            {
                yield return last;
            }
            deck.SetCount(rules.DeckCount);
        }

        public IEnumerator PlayerTurn()
        {
            ui.ShowBanner(dialogues.UiText(UiTextIds.PlayerTurn), bannerDuration);
            yield return tutorial.Show(TutorialStep.YourTurn);
            Phase = TurnPhase.CardSelection;
            input.BeginTurn();
            while (!input.ChosenKind.HasValue)
            {
                Phase = input.IsSelecting ? TurnPhase.CardSelection : TurnPhase.Claim;
                if (input.IsDiscardRequested)
                {
                    input.IsDiscardRequested = false;
                    yield return DiscardSet(PlayerId.Human);
                    if (rules.IsRoundOver || rules.ActivePlayer != PlayerId.Human)
                    {
                        yield break;
                    }
                    input.BeginTurn();
                }
                yield return null;
            }
            CardKind claimKind = input.ChosenKind.Value;
            input.EndTurn();
            List<CardView> cards = table.TakeSelectedPlayerCards();
            rules.PlayCards(PlayerId.Human, TableController.KindsOf(cards), claimKind);
            Claim claim = rules.PendingClaim.Value;
            reveal.LastClaimCount = claim.Count;
            PlayerSignals signals = tracker.Finish(claim.Count, claimKind);
            tracker.RememberClaim(claimKind);
            yield return table.PlaceOnTable(cards, ClaimText(claim));
            yield return GirlAnswersClaim(claim, signals);
        }

        public IEnumerator GirlTurn()
        {
            Phase = TurnPhase.CardSelection;
            ui.ShowBanner(dialogues.UiText(UiTextIds.GirlTurn), bannerDuration);
            yield return new WaitForSeconds(girlThinkTime);
            while (rules.ActivePlayer == PlayerId.Girl && rules.Phase == RulesPhase.AwaitingPlay && rules.GetDiscardableSets(PlayerId.Girl).Count > 0)
            {
                yield return DiscardSet(PlayerId.Girl);
            }
            if (rules.IsRoundOver || rules.ActivePlayer != PlayerId.Girl)
            {
                yield break;
            }
            PlayDecision decision = brain.ChoosePlay(rules.GetPublicState(PlayerId.Girl), random);
            List<CardView> cards = table.TakeCards(PlayerId.Girl, decision.Cards);
            rules.PlayCards(PlayerId.Girl, decision.Cards, decision.Claim);
            Claim claim = rules.PendingClaim.Value;
            reveal.LastClaimCount = claim.Count;
            tracker.RememberClaim(decision.Claim);
            List<TellDefinition> tells = Toggles.GirlTells ? tellSchedule.Roll(rules.Match.RoundNumber, decision.IsLie, random) : new List<TellDefinition>();
            Func<string> claimText = ClaimText(claim);
            yield return AnnounceGirlClaim(cards, claimText, tells);
            yield return WaitForPlayerVerdict(claimText);
            yield return ResolveClaim(chosenVerdict.Value, null, null, tells, decision.IsLie);
        }

        private IEnumerator GirlAnswersClaim(Claim claim, PlayerSignals signals)
        {
            Phase = TurnPhase.Decision;
            yield return SayManyCardsLine(claim.Count);
            yield return new WaitForSeconds(girlThinkTime);
            Verdict verdict = brain.DecideBelieve(rules.GetPublicState(PlayerId.Girl), claim, Toggles.SignalReading ? signals : null, random);
            GirlDecision decision = brain.LastDecision;
            GirlSituation said = decision.NoticedSignal.HasValue ? GirlSituations.Noticed(decision.NoticedSignal.Value) : verdict == Verdict.Believe ? GirlSituation.Believes : GirlSituation.Disbelieves;
            yield return girl.Say(said);
            yield return ResolveClaim(verdict, signals, decision, null, false);
        }

        private IEnumerator AnnounceGirlClaim(List<CardView> cards, Func<string> claimText, List<TellDefinition> tells)
        {
            Phase = TurnPhase.Claim;
            yield return table.PlaceOnTable(cards, claimText);
            if (GirlTellsView.Has(tells, TellKind.PauseBeforeLine))
            {
                yield return new WaitForSeconds(tellsView.PauseBeforeLine);
            }
            girl.SpeechSpeed = GirlTellsView.Has(tells, TellKind.FastLine) ? tellsView.FastLineSpeed : 1f;
            yield return girl.Say(GirlSituation.GirlClaim, claimText);
            girl.SpeechSpeed = 1f;
            yield return tellsView.PerformAfterLine(tells);
        }

        private IEnumerator WaitForPlayerVerdict(Func<string> claimText)
        {
            yield return tutorial.Show(TutorialStep.Verdict);
            Phase = TurnPhase.Decision;
            chosenVerdict = null;
            isWaitingForVerdict = true;
            ui.ShowVerdict(claimText);
            while (!chosenVerdict.HasValue)
            {
                yield return null;
            }
            isWaitingForVerdict = false;
            ui.SetVerdictVisible(false);
        }

        private IEnumerator ResolveClaim(Verdict verdict, PlayerSignals signals, GirlDecision decision, List<TellDefinition> tells, bool didGirlLie)
        {
            Phase = TurnPhase.Reveal;
            yield return reveal.Resolve(verdict, signals, decision, tells, didGirlLie);
            Phase = TurnPhase.NextTurn;
            yield return table.DiscardTable();
            yield return PlayPendingDraws(0f);
        }

        private IEnumerator DiscardSet(PlayerId player)
        {
            List<CardKind> sets = rules.GetDiscardableSets(player);
            if (sets.Count == 0)
            {
                yield break;
            }
            CardKind kind = sets[0];
            Phase = TurnPhase.NextTurn;
            if (player == PlayerId.Human)
            {
                input.EndTurn();
                table.ClearPlayerSelection();
            }
            List<CardKind> kinds = new List<CardKind>();
            for (int i = 0; i < GameRules.SetSize; i++)
            {
                kinds.Add(kind);
            }
            List<CardView> cards = table.TakeCards(player, kinds);
            rules.DiscardSet(player, kind);
            yield return table.PlaceOnTable(cards, dialogues.UiText(UiTextIds.DiscardSetCaption, ClaimText(new Claim(kind, GameRules.SetSize))));
            yield return table.RevealTable(kind, revealTimings.RevealInterval, false);
            yield return new WaitForSeconds(revealTimings.RevealPause);
            yield return table.ConcealTable(revealTimings.RevealInterval);
            yield return table.DiscardTable();
            yield return PlayPendingDraws(0f);
        }

        private Coroutine SayManyCardsLine(int count)
        {
            if (count >= 4)
            {
                return girl.Say(GirlSituation.ClaimFourCards);
            }
            return count == 3 ? girl.Say(GirlSituation.ClaimThreeCards) : null;
        }

        private Func<string> ClaimText(Claim claim)
        {
            int count = claim.Count;
            CardKind kind = claim.Kind;
            return () => TextBank.Format(dialogues.Ui(UiTextIds.ClaimFormat), count, table.GetName(kind));
        }
    }

    public enum TurnPhase
    {
        Dealing,
        CardSelection,
        Claim,
        Decision,
        Reveal,
        NextTurn,
        RoundEnd,
        MatchEnd
    }
}
