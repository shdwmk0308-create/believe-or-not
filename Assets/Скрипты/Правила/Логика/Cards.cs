using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public enum CardKind
    {
        Fox = 0,
        Hare = 1,
        Owl = 2,
        Cat = 3,
        Bear = 4,
        Chameleon = 5,
        Puma = 6
    }

    public enum PlayerId
    {
        Human,
        Girl
    }

    public static class PlayerIdExtensions
    {
        public static PlayerId Other(this PlayerId player)
        {
            return player == PlayerId.Human ? PlayerId.Girl : PlayerId.Human;
        }
    }

    public enum Verdict
    {
        Believe,
        Disbelieve
    }

    public enum MoveError
    {
        None,
        GameOver,
        NotYourTurn,
        WrongPhase,
        CardNotInHand,
        InvalidClaim,
        TooFewCards,
        TooManyCards,
        RoundOver,
        NoQuestion
    }

    public enum RulesPhase
    {
        Dealing,
        AwaitingPlay,
        AwaitingVerdict,
        RoundOver,
        GameOver
    }

    public static class CardKinds
    {
        public static bool IsClaimTrue(CardKind actual, CardKind claimed)
        {
            return actual == CardKind.Chameleon || actual == claimed;
        }

        public static bool IsClaimTrue(IReadOnlyList<CardKind> cards, CardKind claimed)
        {
            if (cards == null || cards.Count == 0)
            {
                return false;
            }
            for (int i = 0; i < cards.Count; i++)
            {
                if (!IsClaimTrue(cards[i], claimed))
                {
                    return false;
                }
            }
            return true;
        }

        public static bool IsAnimal(CardKind kind)
        {
            return kind != CardKind.Chameleon;
        }

        public static List<CardKind> FullSets(IReadOnlyList<CardKind> hand, int setSize)
        {
            List<CardKind> sets = new List<CardKind>();
            for (int i = 0; i < hand.Count; i++)
            {
                CardKind kind = hand[i];
                if (IsAnimal(kind) && !sets.Contains(kind) && Count(hand, kind) >= setSize)
                {
                    sets.Add(kind);
                }
            }
            return sets;
        }

        public static int Count(IReadOnlyList<CardKind> cards, CardKind kind)
        {
            int count = 0;
            if (cards == null)
            {
                return count;
            }
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] == kind)
                {
                    count++;
                }
            }
            return count;
        }
    }

    public readonly struct Claim
    {
        public Claim(CardKind kind, int count)
        {
            Kind = kind;
            Count = count;
        }

        public CardKind Kind { get; }
        public int Count { get; }
    }

    public readonly struct CardDraw
    {
        public CardDraw(PlayerId player, CardKind kind, int deckRemaining)
        {
            Player = player;
            Kind = kind;
            DeckRemaining = deckRemaining;
        }

        public PlayerId Player { get; }
        public CardKind Kind { get; }
        public int DeckRemaining { get; }
    }

    public sealed class PublicRound
    {
        private readonly List<CardKind> revealedCards;

        public PublicRound(PlayerId claimant, Claim claim, Verdict verdict, IEnumerable<CardKind> revealedCards)
        {
            Claimant = claimant;
            Claim = claim;
            Verdict = verdict;
            WasRevealed = verdict == Verdict.Disbelieve && revealedCards != null;
            this.revealedCards = WasRevealed ? new List<CardKind>(revealedCards) : new List<CardKind>();
            ClaimWasTrue = WasRevealed ? CardKinds.IsClaimTrue(this.revealedCards, claim.Kind) : (bool?)null;
        }

        public PlayerId Claimant { get; }
        public Claim Claim { get; }
        public Verdict Verdict { get; }
        public bool WasRevealed { get; }
        public IReadOnlyList<CardKind> RevealedCards => revealedCards;
        public bool? ClaimWasTrue { get; }
    }

    public sealed class RoundResult
    {
        private readonly List<CardKind> cards;

        public RoundResult(PlayerId claimant, IEnumerable<CardKind> cards, CardKind claimedKind, Verdict verdict)
        {
            Claimant = claimant;
            this.cards = new List<CardKind>(cards ?? throw new ArgumentNullException(nameof(cards)));
            ClaimedKind = claimedKind;
            Verdict = verdict;
            WasRevealed = verdict == Verdict.Disbelieve;
            ClaimWasTrue = WasRevealed ? CardKinds.IsClaimTrue(this.cards, claimedKind) : (bool?)null;
        }

        public PlayerId Claimant { get; }
        public PlayerId Guesser => Claimant.Other();
        public IReadOnlyList<CardKind> Cards => cards;
        public CardKind ClaimedKind { get; }
        public int Count => cards.Count;
        public Claim Claim => new Claim(ClaimedKind, cards.Count);
        public Verdict Verdict { get; }
        public bool WasRevealed { get; }
        public bool? ClaimWasTrue { get; }
        public bool EarnsQuestion => WasRevealed && ClaimWasTrue == false;
        public bool HasEndedRound { get; internal set; }

        public PublicRound ToPublic()
        {
            return new PublicRound(Claimant, Claim, Verdict, WasRevealed ? cards : null);
        }
    }
}
