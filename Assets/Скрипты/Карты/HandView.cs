using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace LieGame.Game
{
    public sealed class HandView : MonoBehaviour
    {
        [Header("Режим")]
        [FormerlySerializedAs("faceUp")]
        [SerializeField] private bool playerOwned = true;
        [SerializeField] private bool interactive = true;

        [Header("Веер")]
        [SerializeField] private float spacing = 1.2f;
        [SerializeField] private float maxWidth = 9f;
        [SerializeField] private float anglePerCard = 5f;
        [SerializeField] private float arcDrop = 0.06f;
        [SerializeField] private float hoverRaise = 0.35f;
        [SerializeField] private int baseSortingOrder = 10;
        [SerializeField] private float followSpeed = 12f;
        [Tooltip("Насколько поднимается порядок отрисовки наведённой карты.")]
        [SerializeField] private int focusSortingBoost = 50;

        [Header("Выложенные на стол")]
        [Tooltip("Скорость, с которой выложенная карта встаёт на своё место стола.")]
        [SerializeField] private float stagedFollowSpeed = 14f;
        [Tooltip("Порядок отрисовки выложенных карт.")]
        [SerializeField] private int stagedSortingOrder = 150;

        private readonly List<CardView> cards = new List<CardView>();
        private readonly HandSelection selection = new HandSelection();
        private readonly List<CardView> fan = new List<CardView>();
        private readonly List<CardView> layout = new List<CardView>();
        private float[] fanX = new float[0];
        private IReadOnlyList<Transform> stagingSlots;
        private CardView dragged;
        private int dragGap = -1;

        public event Action<int> OnSelectionChanged
        {
            add => selection.Changed += value;
            remove => selection.Changed -= value;
        }

        public bool IsPlayerOwned => playerOwned;
        public bool IsInteractive => interactive;
        public IReadOnlyList<CardView> Cards => cards;
        public IReadOnlyList<CardView> SelectedCards => selection.Cards;
        public int SelectedCount => selection.Count;

        public int MaxSelected
        {
            get => selection.Max;
            set => selection.Max = value;
        }

        private void Update()
        {
            RebuildFan();
            float step = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
            for (int i = 0; i < layout.Count; i++)
            {
                CardView card = layout[i];
                if (card == dragged || card.IsMoving)
                {
                    continue;
                }
                GetSlotLocal(layout, i, out Vector3 position, out Quaternion rotation);
                card.TargetRaise = card.IsHovered ? hoverRaise : 0f;
                card.transform.localPosition = Vector3.Lerp(card.transform.localPosition, position, step);
                card.transform.localRotation = Quaternion.Slerp(card.transform.localRotation, rotation, step);
                card.SortingOrder = baseSortingOrder + i + (card.IsHovered ? focusSortingBoost : 0);
            }
            float stagedStep = 1f - Mathf.Exp(-stagedFollowSpeed * Time.deltaTime);
            for (int i = 0; i < selection.Count; i++)
            {
                CardView card = selection.Cards[i];
                if (card == null || card == dragged || card.IsMoving || !TryGetStagingSlot(i, out Transform slot))
                {
                    continue;
                }
                card.TargetRaise = 0f;
                card.transform.position = Vector3.Lerp(card.transform.position, slot.position, stagedStep);
                card.transform.rotation = Quaternion.Slerp(card.transform.rotation, slot.rotation, stagedStep);
                card.SortingOrder = stagedSortingOrder + i;
            }
        }

        public void SetStagingSlots(IReadOnlyList<Transform> slots)
        {
            stagingSlots = slots;
        }

        public bool Contains(CardView card)
        {
            return card != null && cards.Contains(card);
        }

        public bool IsSelected(CardView card)
        {
            return selection.Contains(card);
        }

        public void Add(CardView card)
        {
            if (card == null || cards.Contains(card))
            {
                return;
            }
            cards.Add(card);
        }

        public void BeginDrag(CardView card)
        {
            if (Contains(card))
            {
                dragged = card;
            }
        }

        public void EndDrag()
        {
            dragged = null;
            dragGap = -1;
        }

        public bool TrySelect(CardView card, int index)
        {
            return Contains(card) && selection.TryAdd(card, index);
        }

        public bool Deselect(CardView card)
        {
            return selection.Remove(card);
        }

        public void MoveSelected(CardView card, int index)
        {
            selection.Move(card, index);
        }

        public void ClearSelection()
        {
            selection.Clear();
        }

        public List<CardView> TakeSelected()
        {
            List<CardView> taken = new List<CardView>(selection.Cards);
            for (int i = 0; i < taken.Count; i++)
            {
                Remove(taken[i]);
            }
            return taken;
        }

        public CardView TakeByKind(CardKind kind)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null && cards[i].Data != null && cards[i].Kind == kind)
                {
                    CardView card = cards[i];
                    Remove(card);
                    return card;
                }
            }
            return null;
        }

        public void SetInteractable(bool value)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null)
                {
                    cards[i].Interactable = value;
                }
            }
        }

        public void Clear()
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null)
                {
                    Destroy(cards[i].gameObject);
                }
            }
            cards.Clear();
            fan.Clear();
            layout.Clear();
            dragged = null;
            dragGap = -1;
            selection.Forget();
        }

        public void GetTargetWorld(CardView card, out Vector3 position, out Quaternion rotation)
        {
            int staged = selection.IndexOf(card);
            if (staged >= 0 && TryGetStagingSlot(staged, out Transform slot))
            {
                position = slot.position;
                rotation = slot.rotation;
                return;
            }
            RebuildFan();
            int index = layout.IndexOf(card);
            if (index < 0)
            {
                position = transform.position;
                rotation = transform.rotation;
                return;
            }
            GetSlotLocal(layout, index, out Vector3 localPosition, out Quaternion localRotation);
            position = transform.TransformPoint(localPosition);
            rotation = transform.rotation * localRotation;
        }

        public void SetDragGap(int index)
        {
            dragGap = dragged != null ? index : -1;
        }

        public int GetInsertIndex(float worldX)
        {
            if (dragged == null)
            {
                return -1;
            }
            RebuildFan();
            int count = fan.Count;
            if (fanX.Length < count)
            {
                fanX = new float[count];
            }
            for (int i = 0; i < count; i++)
            {
                GetSlotLocal(fan, i, out Vector3 local, out Quaternion _);
                fanX[i] = transform.TransformPoint(local).x;
            }
            return CardDrop.InsertIndex(worldX, fanX, count);
        }

        public void MoveInFan(CardView card, int fanIndex)
        {
            if (fanIndex < 0 || card == null || !cards.Contains(card) || selection.Contains(card))
            {
                return;
            }
            CardDrop.MoveAmong(cards, card, fanIndex, other => other != null && !selection.Contains(other));
        }

        private bool Remove(CardView card)
        {
            if (card == null || !cards.Remove(card))
            {
                return false;
            }
            if (dragged == card)
            {
                dragged = null;
                dragGap = -1;
            }
            card.TargetRaise = 0f;
            selection.Remove(card);
            return true;
        }

        private bool TryGetStagingSlot(int index, out Transform slot)
        {
            slot = null;
            if (stagingSlots == null || index < 0 || index >= stagingSlots.Count)
            {
                return false;
            }
            slot = stagingSlots[index];
            return slot != null;
        }

        private void RebuildFan()
        {
            fan.Clear();
            for (int i = 0; i < cards.Count; i++)
            {
                CardView card = cards[i];
                if (card != null && card != dragged && !selection.Contains(card))
                {
                    fan.Add(card);
                }
            }
            layout.Clear();
            layout.AddRange(fan);
            if (dragged != null && dragGap >= 0)
            {
                layout.Insert(Mathf.Min(dragGap, layout.Count), dragged);
            }
        }

        private void GetSlotLocal(List<CardView> list, int index, out Vector3 position, out Quaternion rotation)
        {
            int count = list.Count;
            float step = spacing;
            if (count > 1 && maxWidth > 0f)
            {
                step = Mathf.Min(spacing, maxWidth / (count - 1));
            }
            float x = index * step - (count - 1) * step * 0.5f;
            float offset = index - (count - 1) * 0.5f;
            position = new Vector3(x, -offset * offset * arcDrop, 0f);
            rotation = Quaternion.Euler(0f, 0f, -offset * anglePerCard);
        }
    }
}
