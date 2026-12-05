using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public readonly struct PlayDecision
    {
        private readonly CardKind[] cards;

        public PlayDecision(IReadOnlyList<CardKind> cards, CardKind claim)
        {
            this.cards = new CardKind[cards != null ? cards.Count : 0];
            for (int i = 0; i < this.cards.Length; i++)
            {
                this.cards[i] = cards[i];
            }
            Claim = claim;
        }

        public IReadOnlyList<CardKind> Cards => cards ?? Array.Empty<CardKind>();
        public CardKind Claim { get; }
        public int Count => Cards.Count;
        public bool IsLie => !CardKinds.IsClaimTrue(Cards, Claim);
    }

    public sealed class GirlPlayChooser
    {
        private readonly GirlBrainSettings settings;
        private readonly List<CardKind> animals = new List<CardKind>();
        private readonly List<CardKind> pool = new List<CardKind>();
        private readonly List<CardKind> candidates = new List<CardKind>();

        public GirlPlayChooser(GirlBrainSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public PlayDecision Choose(PublicState state, double lieChance, IRandom random)
        {
            IReadOnlyList<CardKind> hand = state.OwnHand;
            if (hand.Count == 0)
            {
                throw new ArgumentException("Hand is empty", nameof(state));
            }
            if (state.Kinds.Count == 0)
            {
                throw new ArgumentException("No card kinds", nameof(state));
            }
            animals.Clear();
            int chameleons = 0;
            for (int i = 0; i < hand.Count; i++)
            {
                if (hand[i] == CardKind.Chameleon)
                {
                    chameleons++;
                }
                else
                {
                    animals.Add(hand[i]);
                }
            }
            int count = PickCount(Math.Min(hand.Count, Math.Max(1, state.MaxCardsPerPlay)), random);
            bool shouldLie = animals.Count > 0 && Roll(lieChance, random);
            if (!shouldLie && TryTruthful(count, chameleons, state.Kinds, random, out PlayDecision truthful))
            {
                return truthful;
            }
            if (animals.Count > 0)
            {
                return Lie(count, chameleons, state.Kinds, random);
            }
            TryTruthful(count, chameleons, state.Kinds, random, out PlayDecision onlyChameleons);
            return onlyChameleons;
        }

        internal static bool Roll(double chance, IRandom random)
        {
            if (chance <= 0d)
            {
                return false;
            }
            if (chance >= 1d)
            {
                return true;
            }
            return random.NextDouble() < chance;
        }

        private bool TryTruthful(int count, int chameleons, IReadOnlyList<CardKind> kinds, IRandom random, out PlayDecision decision)
        {
            candidates.Clear();
            for (int i = 0; i < kinds.Count; i++)
            {
                int own = CardKinds.Count(animals, kinds[i]);
                if (own > 0 && own + chameleons >= count)
                {
                    candidates.Add(kinds[i]);
                }
            }
            CardKind claim;
            if (candidates.Count > 0)
            {
                claim = PickWeighted(candidates, random);
            }
            else if (chameleons >= count)
            {
                claim = kinds[random.Next(kinds.Count)];
            }
            else
            {
                decision = default;
                return false;
            }
            int real = Math.Min(count, CardKinds.Count(animals, claim));
            List<CardKind> cards = new List<CardKind>(count);
            for (int i = 0; i < real; i++)
            {
                cards.Add(claim);
            }
            while (cards.Count < count)
            {
                cards.Add(CardKind.Chameleon);
            }
            decision = new PlayDecision(cards, claim);
            return true;
        }

        private PlayDecision Lie(int count, int chameleons, IReadOnlyList<CardKind> kinds, IRandom random)
        {
            CardKind liar = PickWeighted(animals, random);
            CardKind claim = PickKindExcept(kinds, liar, random);
            List<CardKind> cards = new List<CardKind> { liar };
            pool.Clear();
            pool.AddRange(animals);
            pool.Remove(liar);
            while (cards.Count < count && pool.Count > 0)
            {
                int index = random.Next(pool.Count);
                cards.Add(pool[index]);
                pool.RemoveAt(index);
            }
            for (int i = 0; i < chameleons && cards.Count < count; i++)
            {
                cards.Add(CardKind.Chameleon);
            }
            return new PlayDecision(cards, claim);
        }

        private int PickCount(int max, IRandom random)
        {
            IReadOnlyList<double> weights = settings.CardCountWeights;
            int limit = Math.Min(max, weights.Count);
            double total = 0d;
            for (int i = 0; i < limit; i++)
            {
                total += weights[i];
            }
            if (total <= 0d)
            {
                return 1;
            }
            double roll = random.NextDouble() * total;
            for (int i = 0; i < limit; i++)
            {
                if (weights[i] <= 0d)
                {
                    continue;
                }
                roll -= weights[i];
                if (roll < 0d)
                {
                    return i + 1;
                }
            }
            for (int i = limit - 1; i >= 0; i--)
            {
                if (weights[i] > 0d)
                {
                    return i + 1;
                }
            }
            return 1;
        }

        private static CardKind PickKindExcept(IReadOnlyList<CardKind> kinds, CardKind excluded, IRandom random)
        {
            int count = 0;
            for (int i = 0; i < kinds.Count; i++)
            {
                if (kinds[i] != excluded)
                {
                    count++;
                }
            }
            if (count == 0)
            {
                return excluded;
            }
            int target = random.Next(count);
            for (int i = 0; i < kinds.Count; i++)
            {
                if (kinds[i] == excluded)
                {
                    continue;
                }
                if (target == 0)
                {
                    return kinds[i];
                }
                target--;
            }
            return excluded;
        }

        private CardKind PickWeighted(List<CardKind> source, IRandom random)
        {
            double total = 0d;
            for (int i = 0; i < source.Count; i++)
            {
                total += settings.GetCardWeight(source[i]);
            }
            if (total <= 0d)
            {
                return source[random.Next(source.Count)];
            }
            double roll = random.NextDouble() * total;
            for (int i = 0; i < source.Count; i++)
            {
                double weight = settings.GetCardWeight(source[i]);
                if (weight <= 0d)
                {
                    continue;
                }
                roll -= weight;
                if (roll < 0d)
                {
                    return source[i];
                }
            }
            for (int i = source.Count - 1; i >= 0; i--)
            {
                if (settings.GetCardWeight(source[i]) > 0d)
                {
                    return source[i];
                }
            }
            return source[source.Count - 1];
        }
    }
}
