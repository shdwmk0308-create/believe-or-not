using System;
using System.Collections;
using System.Collections.Generic;
using LieGame.Core;
using TMPro;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class TableCards
    {
        private readonly List<CardView> cards = new List<CardView>();
        private readonly MonoBehaviour host;
        private readonly Transform[] slots;
        private readonly DiscardPileView discardPile;
        private readonly TMP_Text caption;
        private readonly TableTimings timings;
        private Func<string> captionText;

        public event Action<CardView, CardZone> Landed;
        public event Action<CardView, bool> Revealed;
        public event Action<CardView> Discarded;

        public TableCards(MonoBehaviour host, Transform[] slots, DiscardPileView discardPile, TMP_Text caption, TableTimings timings)
        {
            this.host = host;
            this.slots = slots;
            this.discardPile = discardPile;
            this.caption = caption;
            this.timings = timings;
        }

        public IReadOnlyList<CardView> Cards => cards;
        public int SlotCount => slots != null ? slots.Length : 0;

        public void Clear()
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null)
                {
                    UnityEngine.Object.Destroy(cards[i].gameObject);
                }
            }
            cards.Clear();
            if (discardPile != null)
            {
                discardPile.Clear();
            }
            SetCaption(null);
        }

        public void RefreshCaption()
        {
            SetCaption(captionText);
        }

        public IEnumerator Place(IReadOnlyList<CardView> placed, Func<string> text)
        {
            SetCaption(null);
            Coroutine last = null;
            for (int i = 0; i < placed.Count && i < SlotCount; i++)
            {
                CardView card = placed[i];
                cards.Add(card);
                card.Interactable = false;
                card.Selected = false;
                card.transform.SetParent(host.transform, true);
                card.SortingOrder = timings.TableSortingOrder + i;
                card.ApplyZone(CardZone.Table, card.IsPlayerOwned);
                last = host.StartCoroutine(FlyAndLand(card, slots[i]));
                if (i < placed.Count - 1 && timings.PlaceInterval > 0f)
                {
                    yield return new WaitForSeconds(timings.PlaceInterval);
                }
            }
            if (last != null)
            {
                yield return last;
            }
            yield return WaitIdle();
            SetCaption(text);
        }

        public IEnumerator Reveal(CardKind claimed, float interval, bool showsMatch)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                CardView card = cards[i];
                Coroutine flip = card.Reveal();
                if (flip != null)
                {
                    yield return flip;
                }
                if (showsMatch)
                {
                    bool matched = CardKinds.IsClaimTrue(card.Kind, claimed);
                    card.ShowMatch(matched);
                    Revealed?.Invoke(card, matched);
                }
                if (i < cards.Count - 1 && interval > 0f)
                {
                    yield return new WaitForSeconds(interval);
                }
            }
        }

        public IEnumerator Conceal(float interval)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].Conceal();
                if (i < cards.Count - 1 && interval > 0f)
                {
                    yield return new WaitForSeconds(interval);
                }
            }
            yield return WaitIdle();
        }

        public IEnumerator Discard()
        {
            SetCaption(null);
            yield return WaitIdle();
            List<CardView> leaving = new List<CardView>(cards);
            List<Coroutine> flights = new List<Coroutine>();
            for (int i = 0; i < leaving.Count; i++)
            {
                flights.Add(host.StartCoroutine(DiscardOne(leaving[i])));
                if (i < leaving.Count - 1 && timings.DiscardInterval > 0f)
                {
                    yield return new WaitForSeconds(timings.DiscardInterval);
                }
            }
            for (int i = 0; i < flights.Count; i++)
            {
                yield return flights[i];
            }
            cards.Clear();
        }

        private IEnumerator FlyAndLand(CardView card, Transform slot)
        {
            yield return card.MoveTo(slot.position, slot.rotation, slot.localScale, timings.FlyDuration);
            if (card != null)
            {
                Landed?.Invoke(card, CardZone.Table);
            }
        }

        private IEnumerator DiscardOne(CardView card)
        {
            if (card == null)
            {
                yield break;
            }
            card.ApplyZone(CardZone.Discard, card.IsPlayerOwned);
            card.SortingOrder = timings.FlightSortingOrder;
            Vector3 position = discardPile != null ? discardPile.NextPosition : host.transform.position;
            Quaternion rotation = discardPile != null ? discardPile.NextRotation : host.transform.rotation;
            yield return card.MoveTo(position, rotation, Vector3.one, timings.DiscardDuration);
            if (discardPile != null)
            {
                discardPile.Add(1);
            }
            Discarded?.Invoke(card);
            UnityEngine.Object.Destroy(card.gameObject);
        }

        private IEnumerator WaitIdle()
        {
            while (IsAnyCardBusy())
            {
                yield return null;
            }
        }

        private bool IsAnyCardBusy()
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null && (cards[i].IsFlipping || cards[i].IsMoving))
                {
                    return true;
                }
            }
            return false;
        }

        private void SetCaption(Func<string> text)
        {
            captionText = text;
            if (caption != null)
            {
                caption.text = text != null ? text() : string.Empty;
            }
        }
    }

    public struct TableTimings
    {
        public float FlyDuration;
        public float PlaceInterval;
        public float DiscardDuration;
        public float DiscardInterval;
        public int TableSortingOrder;
        public int FlightSortingOrder;
    }
}
