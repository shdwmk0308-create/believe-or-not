using System;
using System.Collections.Generic;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class HandSelection
    {
        private readonly List<CardView> cards = new List<CardView>();
        private int max = 1;

        public event Action<int> Changed;

        public IReadOnlyList<CardView> Cards => cards;
        public int Count => cards.Count;

        public int Max
        {
            get => max;
            set => max = Mathf.Max(1, value);
        }

        public bool Contains(CardView card)
        {
            return card != null && cards.Contains(card);
        }

        public int IndexOf(CardView card)
        {
            return cards.IndexOf(card);
        }

        public bool TryAdd(CardView card, int index)
        {
            if (cards.Contains(card) || cards.Count >= max)
            {
                return false;
            }
            cards.Insert(Mathf.Clamp(index, 0, cards.Count), card);
            card.Selected = true;
            Changed?.Invoke(cards.Count);
            return true;
        }

        public bool Remove(CardView card)
        {
            if (card == null || !cards.Remove(card))
            {
                return false;
            }
            card.Selected = false;
            Changed?.Invoke(cards.Count);
            return true;
        }

        public void Move(CardView card, int index)
        {
            if (card == null || !cards.Remove(card))
            {
                return;
            }
            cards.Insert(Mathf.Clamp(index, 0, cards.Count), card);
        }

        public void Clear()
        {
            if (cards.Count == 0)
            {
                return;
            }
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null)
                {
                    cards[i].Selected = false;
                }
            }
            cards.Clear();
            Changed?.Invoke(0);
        }

        public void Forget()
        {
            cards.Clear();
            Changed?.Invoke(0);
        }
    }
}
