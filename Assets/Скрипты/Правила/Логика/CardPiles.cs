using System.Collections.Generic;

namespace LieGame.Core
{
    public sealed class CardPiles
    {
        private static readonly PlayerId[] Players = { PlayerId.Human, PlayerId.Girl };

        private readonly List<CardKind> deck = new List<CardKind>();
        private readonly Dictionary<PlayerId, List<CardKind>> hands = new Dictionary<PlayerId, List<CardKind>>();
        private readonly Dictionary<PlayerId, List<PublicRound>> revealedRounds = new Dictionary<PlayerId, List<PublicRound>>();
        private readonly Dictionary<PlayerId, List<CardKind>> concealed = new Dictionary<PlayerId, List<CardKind>>();
        private readonly Dictionary<CardKind, int> revealed = new Dictionary<CardKind, int>();

        public CardPiles(IEnumerable<CardKind> drawPile, IEnumerable<CardKind> humanHand, IEnumerable<CardKind> girlHand)
        {
            deck.AddRange(drawPile);
            hands[PlayerId.Human] = new List<CardKind>(humanHand);
            hands[PlayerId.Girl] = new List<CardKind>(girlHand);
            foreach (PlayerId player in Players)
            {
                revealedRounds[player] = new List<PublicRound>();
                concealed[player] = new List<CardKind>();
            }
        }

        public int DeckCount => deck.Count;
        public int DiscardCount { get; private set; }
        public IReadOnlyDictionary<CardKind, int> RevealedCounts => revealed;
        public bool IsOutOfCards => deck.Count == 0 && hands[PlayerId.Human].Count == 0 && hands[PlayerId.Girl].Count == 0;

        public List<CardKind> Hand(PlayerId player)
        {
            return hands[player];
        }

        public IReadOnlyList<PublicRound> RevealedRounds(PlayerId claimant)
        {
            return revealedRounds[claimant];
        }

        public IReadOnlyList<CardKind> Concealed(PlayerId owner)
        {
            return concealed[owner];
        }

        public int GetRevealedCount(CardKind kind)
        {
            return revealed.TryGetValue(kind, out int count) ? count : 0;
        }

        public void Reset(IEnumerable<CardKind> newDeck, IRandom random)
        {
            deck.Clear();
            deck.AddRange(newDeck);
            if (random != null)
            {
                Shuffle(deck, random);
            }
            foreach (PlayerId player in Players)
            {
                hands[player].Clear();
                revealedRounds[player].Clear();
                concealed[player].Clear();
            }
            revealed.Clear();
            DiscardCount = 0;
        }

        public bool TryDraw(PlayerId player, out CardDraw draw)
        {
            if (deck.Count == 0)
            {
                draw = default;
                return false;
            }
            CardKind kind = deck[0];
            deck.RemoveAt(0);
            hands[player].Add(kind);
            draw = new CardDraw(player, kind, deck.Count);
            return true;
        }

        public void TakeFromHand(PlayerId player, IReadOnlyList<CardKind> cards)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                hands[player].Remove(cards[i]);
            }
        }

        public void Discard(RoundResult result)
        {
            if (result.WasRevealed)
            {
                for (int i = 0; i < result.Cards.Count; i++)
                {
                    revealed[result.Cards[i]] = GetRevealedCount(result.Cards[i]) + 1;
                }
                revealedRounds[result.Claimant].Add(result.ToPublic());
            }
            else
            {
                concealed[result.Claimant].AddRange(result.Cards);
            }
            DiscardCount += result.Count;
        }

        public void DiscardSet(PlayerId player, CardKind kind, int size)
        {
            for (int i = 0; i < size; i++)
            {
                hands[player].Remove(kind);
            }
            revealed[kind] = GetRevealedCount(kind) + size;
            DiscardCount += size;
        }

        private static void Shuffle(List<CardKind> cards, IRandom random)
        {
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                CardKind temp = cards[i];
                cards[i] = cards[j];
                cards[j] = temp;
            }
        }
    }
}
