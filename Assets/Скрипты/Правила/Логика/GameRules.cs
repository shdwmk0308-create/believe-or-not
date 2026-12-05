using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public sealed class GameRules
    {
        public const int SetSize = 4;

        private readonly GameConfig config;
        private readonly IRandom random;
        private readonly MatchState match;
        private readonly CardPiles piles;
        private readonly List<CardKind> pendingCards = new List<CardKind>();
        private readonly List<TrustChange> trustChanges = new List<TrustChange>();
        private PlayerId activePlayer;
        private PlayerId roundFirstPlayer;
        private RulesPhase phase;
        private CardKind pendingClaim;
        private int turnNumber;
        private PlayerId? pendingQuestion;

        public event Action<CardDraw> OnCardReceived;
        public event Action<PlayerId, Claim> OnCardsPlaced;
        public event Action<PlayerId, Verdict> OnDecisionMade;
        public event Action<HealthChange> OnHealthChanged;
        public event Action<TrustChange> OnTrustChanged;
        public event Action<PlayerId?> OnRoundEnded;

        public GameRules(GameConfig config, IRandom random, PlayerId firstPlayer)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            match = new MatchState(config.Match);
            piles = new CardPiles(new CardKind[0], new CardKind[0], new CardKind[0]);
            roundFirstPlayer = firstPlayer;
            PrepareRound();
        }

        public GameRules(GameConfig config, PlayerId firstPlayer, IEnumerable<CardKind> drawPile, IEnumerable<CardKind> humanHand, IEnumerable<CardKind> girlHand, IRandom random = null)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.random = random;
            match = new MatchState(config.Match);
            piles = new CardPiles(drawPile ?? throw new ArgumentNullException(nameof(drawPile)), humanHand ?? throw new ArgumentNullException(nameof(humanHand)), girlHand ?? throw new ArgumentNullException(nameof(girlHand)));
            roundFirstPlayer = firstPlayer;
            activePlayer = firstPlayer;
            match.StartRound();
            BeginPlay();
        }

        public GameConfig Config => config;

        public MatchConfig MatchConfig => config.Match;

        public RuleToggles Toggles => config.Match.Toggles;

        public MatchState Match => match;

        public PlayerId ActivePlayer => activePlayer;

        public PlayerId Responder => activePlayer.Other();

        public RulesPhase Phase => phase;

        public bool IsGameOver => phase == RulesPhase.GameOver;

        public bool IsRoundOver => phase == RulesPhase.RoundOver || phase == RulesPhase.GameOver;

        public int DeckCount => piles.DeckCount;

        public int DiscardCount => piles.DiscardCount;

        public int TurnNumber => turnNumber;

        public PlayerId? PendingQuestion => pendingQuestion;

        public IReadOnlyDictionary<CardKind, int> RevealedCounts => piles.RevealedCounts;

        public Claim? PendingClaim => phase == RulesPhase.AwaitingVerdict ? new Claim(pendingClaim, pendingCards.Count) : (Claim?)null;

        public IReadOnlyList<CardKind> GetHand(PlayerId player)
        {
            return piles.Hand(player);
        }

        public int GetHealth(PlayerId player)
        {
            return match.GetHealth(player);
        }

        public int GetRevealedCount(CardKind kind)
        {
            return piles.GetRevealedCount(kind);
        }

        public PublicState GetPublicState(PlayerId viewer)
        {
            return new PublicState(viewer, piles.Hand(viewer), piles.DeckCount, piles.DiscardCount, piles.RevealedCounts, piles.RevealedRounds(viewer.Other()), config.Kinds, config.CopiesPerKind, config.MaxCardsPerPlay, turnNumber, PendingClaim, piles.Concealed(viewer), match.RoundNumber, match.Trust.Value, config.ChameleonCopies);
        }

        public void Deal()
        {
            if (phase != RulesPhase.Dealing)
            {
                throw new InvalidOperationException("Cards are already dealt");
            }
            for (int i = 0; i < config.HandSize; i++)
            {
                DrawCard(activePlayer);
                DrawCard(activePlayer.Other());
            }
            BeginPlay();
        }

        public void StartNextRound()
        {
            if (phase != RulesPhase.RoundOver)
            {
                throw new InvalidOperationException("Next round can start only after the current round ends");
            }
            roundFirstPlayer = roundFirstPlayer.Other();
            PrepareRound();
        }

        public MoveError ValidatePlay(PlayerId player, IReadOnlyList<CardKind> cards, CardKind claimed)
        {
            return MoveValidator.Play(this, player, cards, claimed);
        }

        public void PlayCards(PlayerId player, IReadOnlyList<CardKind> cards, CardKind claimed)
        {
            Require(ValidatePlay(player, cards, claimed), "Play");
            pendingCards.Clear();
            pendingCards.AddRange(cards);
            piles.TakeFromHand(player, cards);
            pendingClaim = claimed;
            phase = RulesPhase.AwaitingVerdict;
            OnCardsPlaced?.Invoke(player, new Claim(claimed, pendingCards.Count));
        }

        public MoveError ValidateVerdict(PlayerId responder)
        {
            return MoveValidator.Verdict(this, responder);
        }

        public RoundResult Respond(PlayerId responder, Verdict verdict)
        {
            Require(ValidateVerdict(responder), "Verdict");
            OnDecisionMade?.Invoke(responder, verdict);
            RoundResult result = new RoundResult(activePlayer, pendingCards, pendingClaim, verdict);
            pendingCards.Clear();
            piles.Discard(result);
            UpdateTrust(result);
            turnNumber++;
            if (result.WasRevealed)
            {
                ApplyRevealDamage(result);
                if (match.AnyoneDefeated)
                {
                    result.HasEndedRound = true;
                    FinishRound();
                    return result;
                }
            }
            RefillHand(activePlayer);
            AdvanceTurn();
            if (IsRoundOver)
            {
                result.HasEndedRound = true;
                return result;
            }
            if (result.EarnsQuestion && Toggles.QuestionsFor(responder))
            {
                pendingQuestion = responder;
            }
            return result;
        }

        public MoveError ValidateGirlAnswer()
        {
            return MoveValidator.GirlAnswer(this);
        }

        public HealthChange AnswerGirlQuestion(bool isCorrect, int trustDelta = 0)
        {
            Require(ValidateGirlAnswer(), "Answer");
            pendingQuestion = null;
            if (trustDelta != 0 && Toggles.Trust)
            {
                TrustChange answered = match.Trust.Apply(trustDelta, isCorrect ? TrustChangeReason.CorrectAnswer : TrustChangeReason.WrongAnswer);
                OnTrustChanged?.Invoke(answered);
            }
            HealthChange change = isCorrect
                ? match.Heal(PlayerId.Human, config.Match.CorrectAnswerHeal, HealthChangeReason.CorrectAnswer)
                : match.Damage(PlayerId.Human, config.Match.WrongAnswerDamage, HealthChangeReason.WrongAnswer);
            OnHealthChanged?.Invoke(change);
            if (match.AnyoneDefeated)
            {
                FinishRound();
            }
            return change;
        }

        public void CompleteQuestion()
        {
            pendingQuestion = null;
        }

        public List<CardKind> GetDiscardableSets(PlayerId player)
        {
            return CardKinds.FullSets(piles.Hand(player), SetSize);
        }

        public MoveError ValidateDiscardSet(PlayerId player, CardKind kind)
        {
            return MoveValidator.DiscardSet(this, player, kind);
        }

        public void DiscardSet(PlayerId player, CardKind kind)
        {
            Require(ValidateDiscardSet(player, kind), "Set discard");
            piles.DiscardSet(player, kind, SetSize);
            RefillHand(player);
            if (piles.Hand(player).Count == 0)
            {
                AdvanceTurn();
            }
        }

        private static void Require(MoveError error, string action)
        {
            if (error != MoveError.None)
            {
                throw new InvalidOperationException($"{action} rejected: {error}");
            }
        }

        private void PrepareRound()
        {
            piles.Reset(config.BuildDeck(), random);
            pendingCards.Clear();
            turnNumber = 0;
            pendingQuestion = null;
            activePlayer = roundFirstPlayer;
            match.StartRound();
            phase = RulesPhase.Dealing;
            foreach (PlayerId player in new[] { PlayerId.Human, PlayerId.Girl })
            {
                int health = match.GetHealth(player);
                OnHealthChanged?.Invoke(new HealthChange(player, health, health, HealthChangeReason.RoundStart));
            }
        }

        private void UpdateTrust(RoundResult result)
        {
            if (!Toggles.Trust)
            {
                return;
            }
            trustChanges.Clear();
            match.Trust.AfterTurn(result, trustChanges);
            for (int i = 0; i < trustChanges.Count; i++)
            {
                OnTrustChanged?.Invoke(trustChanges[i]);
            }
        }

        private void ApplyRevealDamage(RoundResult result)
        {
            HealthChange change = result.ClaimWasTrue == false
                ? match.Damage(result.Claimant, config.Match.LieDamage(result.Count), HealthChangeReason.CaughtLying)
                : match.Damage(result.Guesser, config.Match.WrongAccusationDamage(result.Count), HealthChangeReason.WrongAccusation);
            OnHealthChanged?.Invoke(change);
        }

        private void BeginPlay()
        {
            turnNumber = 1;
            phase = RulesPhase.AwaitingPlay;
            if (piles.Hand(activePlayer).Count == 0)
            {
                activePlayer = activePlayer.Other();
            }
            if (piles.Hand(activePlayer).Count == 0)
            {
                RefillHand(activePlayer);
            }
            if (piles.IsOutOfCards)
            {
                FinishRound();
            }
        }

        private void FinishRound()
        {
            pendingQuestion = null;
            pendingCards.Clear();
            PlayerId? winner = match.EndRound();
            phase = match.IsMatchOver ? RulesPhase.GameOver : RulesPhase.RoundOver;
            OnRoundEnded?.Invoke(winner);
        }

        private void RefillHand(PlayerId player)
        {
            while (piles.Hand(player).Count < config.HandSize)
            {
                if (!DrawCard(player))
                {
                    return;
                }
            }
        }

        private bool DrawCard(PlayerId player)
        {
            if (!piles.TryDraw(player, out CardDraw draw))
            {
                return false;
            }
            OnCardReceived?.Invoke(draw);
            return true;
        }

        private void AdvanceTurn()
        {
            if (piles.IsOutOfCards)
            {
                FinishRound();
                return;
            }
            PlayerId next = activePlayer.Other();
            if (piles.Hand(next).Count == 0)
            {
                next = activePlayer;
            }
            if (piles.Hand(next).Count == 0)
            {
                RefillHand(next);
            }
            activePlayer = next;
            phase = RulesPhase.AwaitingPlay;
        }
    }
}
