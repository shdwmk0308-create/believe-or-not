using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace LieGame.Game
{
    public sealed class PlayerCardDragger
    {
        private const float DefaultDragFollow = 30f;
        private const float DefaultDragSwayPerSpeed = 2.4f;
        private const float DefaultDragMaxSway = 18f;
        private const float DefaultDragSwaySharpness = 12f;
        private const float GrabOffsetSharpness = 6f;

        private readonly List<Collider2D> hits = new List<Collider2D>();
        private readonly HandView playerHand;
        private readonly Camera worldCamera;
        private readonly LayerMask cardLayers;
        private readonly TableDropZone dropZone;
        private readonly Transform[] tableSlots;
        private readonly int dragSortingOrder;
        private readonly float[] stagedX;
        private CardView hovered;
        private CardView dragged;
        private bool wasDraggedCardStaged;
        private Vector3 grabOffset;
        private DragMotion dragMotion;

        public event Action<CardView> PickedUp;
        public event Action<CardView, bool> SelectionToggled;

        public PlayerCardDragger(HandView playerHand, Camera worldCamera, LayerMask cardLayers, TableDropZone dropZone, Transform[] tableSlots, int dragSortingOrder)
        {
            this.playerHand = playerHand;
            this.worldCamera = worldCamera;
            this.cardLayers = cardLayers;
            this.dropZone = dropZone;
            this.tableSlots = tableSlots ?? Array.Empty<Transform>();
            this.dragSortingOrder = dragSortingOrder;
            stagedX = new float[this.tableSlots.Length];
        }

        public bool IsSelectionEnabled { get; set; }

        public EffectsSettings Effects { get; set; }

        public void Reset()
        {
            hovered = null;
            dragged = null;
            IsSelectionEnabled = false;
        }

        public void Cancel()
        {
            if (dragged != null)
            {
                FinishDrag();
            }
        }

        public void UpdatePointer()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || worldCamera == null)
            {
                return;
            }
            Vector2 screenPosition = pointer.position.ReadValue();
            Vector3 world = ScreenToWorld(screenPosition);
            if (dragged != null)
            {
                if (pointer.press.isPressed)
                {
                    UpdateDrag(world);
                }
                else
                {
                    EndDrag(world);
                }
                return;
            }
            bool isOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            CardView top = isOverUi ? null : GetTopCardAt(screenPosition);
            SetHoveredCard(top);
            if (hovered != null)
            {
                hovered.SetPointer(world);
            }
            if (top != null && pointer.press.wasPressedThisFrame && IsSelectionEnabled && playerHand.Contains(top))
            {
                BeginDrag(top, world);
            }
        }

        private void SetHoveredCard(CardView card)
        {
            if (card == hovered)
            {
                return;
            }
            if (hovered != null)
            {
                hovered.SetHovered(false);
            }
            hovered = card;
            if (hovered != null)
            {
                hovered.SetHovered(true);
            }
        }

        private void BeginDrag(CardView card, Vector3 world)
        {
            SetHoveredCard(null);
            dragged = card;
            wasDraggedCardStaged = playerHand.IsSelected(card);
            Vector3 position = card.transform.position;
            grabOffset = new Vector3(position.x - world.x, position.y - world.y, 0f);
            EffectsSettings effects = Effects;
            dragMotion = new DragMotion(
                effects != null ? effects.DragFollow : DefaultDragFollow,
                effects != null ? effects.DragSwayPerSpeed : DefaultDragSwayPerSpeed,
                effects != null ? effects.DragMaxSway : DefaultDragMaxSway,
                effects != null ? effects.DragSwaySharpness : DefaultDragSwaySharpness);
            dragMotion.Reset(position.x, position.y);
            playerHand.BeginDrag(card);
            card.TargetRaise = 0f;
            card.SetDragging(true);
            card.SortingOrder = dragSortingOrder;
            PickedUp?.Invoke(card);
            UpdateDrag(world);
        }

        private void UpdateDrag(Vector3 world)
        {
            if (dragged == null)
            {
                return;
            }
            grabOffset = Vector3.Lerp(grabOffset, Vector3.zero, 1f - Mathf.Exp(-GrabOffsetSharpness * Time.unscaledDeltaTime));
            dragMotion.Update(world.x + grabOffset.x, world.y + grabOffset.y, Time.unscaledDeltaTime);
            Transform card = dragged.transform;
            card.SetPositionAndRotation(new Vector3(dragMotion.X, dragMotion.Y, card.position.z), Quaternion.Euler(0f, 0f, dragMotion.Sway));
            dragged.SetDragVelocity(new Vector2(dragMotion.VelocityX, dragMotion.VelocityY));
            dragged.SortingOrder = dragSortingOrder;
            bool isOverZone = dropZone != null && dropZone.Contains(world);
            playerHand.SetDragGap(isOverZone ? -1 : playerHand.GetInsertIndex(world.x));
        }

        private void EndDrag(Vector3 world)
        {
            CardView card = dragged;
            if (card == null)
            {
                return;
            }
            bool isOverZone = dropZone != null && dropZone.Contains(world);
            int handIndex = isOverZone ? -1 : playerHand.GetInsertIndex(world.x);
            DropOutcome outcome = CardDrop.Resolve(wasDraggedCardStaged, isOverZone, playerHand.SelectedCount, playerHand.MaxSelected);
            FinishDrag();
            ApplyDrop(outcome, card, world.x, handIndex);
        }

        private void ApplyDrop(DropOutcome outcome, CardView card, float pointerX, int handIndex)
        {
            switch (outcome)
            {
                case DropOutcome.Stage:
                    if (playerHand.TrySelect(card, StagingIndex(card, pointerX)))
                    {
                        SelectionToggled?.Invoke(card, true);
                    }
                    else
                    {
                        card.Shake();
                    }
                    break;
                case DropOutcome.Keep:
                    playerHand.MoveSelected(card, StagingIndex(card, pointerX));
                    break;
                case DropOutcome.Unstage:
                    if (playerHand.Deselect(card))
                    {
                        SelectionToggled?.Invoke(card, false);
                    }
                    playerHand.MoveInFan(card, handIndex);
                    break;
                case DropOutcome.Return:
                    playerHand.MoveInFan(card, handIndex);
                    break;
                case DropOutcome.Reject:
                    card.Shake();
                    break;
            }
        }

        private void FinishDrag()
        {
            if (dragged != null)
            {
                dragged.SetDragging(false);
            }
            dragged = null;
            playerHand.EndDrag();
        }

        private int StagingIndex(CardView card, float x)
        {
            int count = 0;
            IReadOnlyList<CardView> staged = playerHand.SelectedCards;
            for (int i = 0; i < staged.Count && count < stagedX.Length; i++)
            {
                if (staged[i] == card)
                {
                    continue;
                }
                stagedX[count] = tableSlots[count] != null ? tableSlots[count].position.x : 0f;
                count++;
            }
            return CardDrop.InsertIndex(x, stagedX, count);
        }

        private Vector3 ScreenToWorld(Vector2 screenPosition)
        {
            return worldCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, -worldCamera.transform.position.z));
        }

        private CardView GetTopCardAt(Vector2 screenPosition)
        {
            Vector3 world = worldCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, -worldCamera.transform.position.z));
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(cardLayers);
            filter.useTriggers = true;
            hits.Clear();
            Physics2D.OverlapPoint(world, filter, hits);
            CardView best = null;
            for (int i = 0; i < hits.Count; i++)
            {
                CardView card = hits[i].GetComponentInParent<CardView>();
                if (card == null || !card.Interactable)
                {
                    continue;
                }
                if (best == null || card.SortingOrder > best.SortingOrder)
                {
                    best = card;
                }
            }
            return best;
        }
    }
}
