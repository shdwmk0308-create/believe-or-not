using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public sealed class PublicState
    {
        private readonly List<CardKind> ownHand;
        private readonly Dictionary<CardKind, int> revealed;
        private readonly Dictionary<CardKind, int> ownConcealedDiscards;
        private readonly List<PublicRound> opponentRevealedRounds;
        private readonly List<CardKind> kinds;

        public PublicState(
            PlayerId viewer,
            IEnumerable<CardKind> ownHand,
            int deckCount,
            int discardCount,
            IEnumerable<KeyValuePair<CardKind, int>> revealedCounts,
            IEnumerable<PublicRound> opponentRevealedRounds,
            IEnumerable<CardKind> kinds,
            int copiesPerKind,
            int maxCardsPerPlay,
            int turnNumber,
            Claim? pendingClaim,
            IEnumerable<CardKind> ownConcealedDiscards = null,
            int matchRound = 1,
            int trust = TrustMeter.Neutral,
            int chameleonCopies = 0)
        {
            Viewer = viewer;
            this.ownHand = new List<CardKind>(ownHand ?? throw new ArgumentNullException(nameof(ownHand)));
            DeckCount = deckCount;
            DiscardCount = discardCount;
            revealed = CopyCounts(revealedCounts);
            this.ownConcealedDiscards = CountKinds(ownConcealedDiscards);
            this.opponentRevealedRounds = RevealedOnly(opponentRevealedRounds);
            this.kinds = new List<CardKind>(kinds ?? throw new ArgumentNullException(nameof(kinds)));
            CopiesPerKind = copiesPerKind;
            ChameleonCopies = Math.Max(0, chameleonCopies);
            MaxCardsPerPlay = maxCardsPerPlay;
            TurnNumber = turnNumber;
            PendingClaim = pendingClaim;
            MatchRound = Math.Max(1, matchRound);
            Trust = Math.Min(TrustMeter.Max, Math.Max(TrustMeter.Min, trust));
        }

        public PlayerId Viewer { get; }

        public IReadOnlyList<CardKind> OwnHand => ownHand;

        public int DeckCount { get; }

        public int DiscardCount { get; }

        public IReadOnlyDictionary<CardKind, int> RevealedCounts => revealed;

        public IReadOnlyList<PublicRound> OpponentRevealedRounds => opponentRevealedRounds;

        public IReadOnlyList<CardKind> Kinds => kinds;

        public int CopiesPerKind { get; }

        public int ChameleonCopies { get; }

        public int MaxCardsPerPlay { get; }

        public int TurnNumber { get; }

        public Claim? PendingClaim { get; }

        public int MatchRound { get; }

        public int Trust { get; }

        public int UnknownChameleons => UnknownCopies(CardKind.Chameleon);

        public int CountInHand(CardKind kind)
        {
            return CardKinds.Count(ownHand, kind);
        }

        public int GetRevealedCount(CardKind kind)
        {
            return revealed.TryGetValue(kind, out int count) ? count : 0;
        }

        public int GetOwnConcealedCount(CardKind kind)
        {
            return ownConcealedDiscards.TryGetValue(kind, out int count) ? count : 0;
        }

        public int UnknownCopies(CardKind kind)
        {
            return UnknownCopiesOf(kind, kind == CardKind.Chameleon ? ChameleonCopies : CopiesPerKind);
        }

        public int UnknownTrueCards(CardKind claimed)
        {
            return UnknownCopies(claimed) + UnknownChameleons;
        }

        private int UnknownCopiesOf(CardKind kind, int copies)
        {
            return Math.Max(0, copies - CountInHand(kind) - GetRevealedCount(kind) - GetOwnConcealedCount(kind));
        }

        private static Dictionary<CardKind, int> CopyCounts(IEnumerable<KeyValuePair<CardKind, int>> counts)
        {
            Dictionary<CardKind, int> copy = new Dictionary<CardKind, int>();
            if (counts != null)
            {
                foreach (KeyValuePair<CardKind, int> pair in counts)
                {
                    copy[pair.Key] = pair.Value;
                }
            }
            return copy;
        }

        private static Dictionary<CardKind, int> CountKinds(IEnumerable<CardKind> cards)
        {
            Dictionary<CardKind, int> counts = new Dictionary<CardKind, int>();
            if (cards != null)
            {
                foreach (CardKind kind in cards)
                {
                    counts.TryGetValue(kind, out int count);
                    counts[kind] = count + 1;
                }
            }
            return counts;
        }

        private static List<PublicRound> RevealedOnly(IEnumerable<PublicRound> rounds)
        {
            List<PublicRound> result = new List<PublicRound>();
            if (rounds != null)
            {
                foreach (PublicRound round in rounds)
                {
                    if (round != null && round.WasRevealed)
                    {
                        result.Add(round);
                    }
                }
            }
            return result;
        }
    }
}
