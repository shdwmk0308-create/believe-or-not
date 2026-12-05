using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public sealed class GameConfig
    {
        private readonly List<CardKind> kinds = new List<CardKind>();

        public GameConfig(IEnumerable<CardKind> kinds, int copiesPerKind, int handSize, int maxCardsPerPlay, MatchConfig match, int chameleonCopies = 0)
        {
            if (maxCardsPerPlay < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCardsPerPlay));
            }
            if (kinds == null)
            {
                throw new ArgumentNullException(nameof(kinds));
            }
            if (copiesPerKind < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(copiesPerKind));
            }
            if (chameleonCopies < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(chameleonCopies));
            }
            if (handSize < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(handSize));
            }
            foreach (CardKind kind in kinds)
            {
                if (!CardKinds.IsAnimal(kind))
                {
                    throw new ArgumentException($"{kind} cannot be in the deck", nameof(kinds));
                }
                if (this.kinds.Contains(kind))
                {
                    throw new ArgumentException($"Kind {kind} is duplicated", nameof(kinds));
                }
                this.kinds.Add(kind);
            }
            Match = match ?? throw new ArgumentNullException(nameof(match));
            CopiesPerKind = copiesPerKind;
            ChameleonCopies = chameleonCopies;
            HandSize = handSize;
            MaxCardsPerPlay = maxCardsPerPlay;
        }

        public IReadOnlyList<CardKind> Kinds => kinds;
        public MatchConfig Match { get; }
        public int CopiesPerKind { get; }
        public int ChameleonCopies { get; }
        public int HandSize { get; }
        public int MaxCardsPerPlay { get; }
        public int DeckSize => kinds.Count * CopiesPerKind + ChameleonCopies;

        public bool Contains(CardKind kind)
        {
            return kinds.Contains(kind);
        }

        public List<CardKind> BuildDeck()
        {
            List<CardKind> deck = new List<CardKind>(DeckSize);
            for (int i = 0; i < kinds.Count; i++)
            {
                for (int copy = 0; copy < CopiesPerKind; copy++)
                {
                    deck.Add(kinds[i]);
                }
            }
            for (int copy = 0; copy < ChameleonCopies; copy++)
            {
                deck.Add(CardKind.Chameleon);
            }
            return deck;
        }
    }

    public sealed class RuleToggles
    {
        public static RuleToggles All => new RuleToggles();

        public bool Health { get; set; } = true;
        public bool Trust { get; set; } = true;
        public bool GirlTells { get; set; } = true;
        public bool SignalReading { get; set; } = true;
        public bool PlayerQuestions { get; set; } = true;
        public bool GirlQuestions { get; set; } = true;
        public bool MatchLog { get; set; }

        public bool QuestionsFor(PlayerId asker)
        {
            return asker == PlayerId.Human ? PlayerQuestions : GirlQuestions;
        }
    }
}
