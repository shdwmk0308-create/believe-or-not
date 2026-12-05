using System;
using System.Collections;
using System.Collections.Generic;
using LieGame.Core;
using TMPro;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class TableController : MonoBehaviour
    {
        [Header("Карты")]
        [SerializeField] private CardView cardPrefab;

        [Header("Ввод")]
        [SerializeField] private Camera worldCamera;
        [SerializeField] private LayerMask cardLayers = ~0;

        [Header("Места на столе")]
        [SerializeField] private Transform[] tableSlots;
        [SerializeField] private TMP_Text claimCaption;
        [SerializeField] private DiscardPileView discardPile;

        [Header("Руки")]
        [SerializeField] private HandView playerHand;
        [SerializeField] private HandView girlHand;

        [Header("Перетаскивание")]
        [Tooltip("Зона стола, куда бросают карты.")]
        [SerializeField] private TableDropZone dropZone;
        [Tooltip("Порядок отрисовки карты, которую держат.")]
        [SerializeField] private int dragSortingOrder = 400;

        [Header("Анимация стола")]
        [SerializeField] private float flyDuration = 0.45f;
        [SerializeField] private float placeInterval = 0.15f;
        [SerializeField] private float drawDuration = 0.5f;
        [SerializeField] private float discardDuration = 0.35f;
        [SerializeField] private float discardInterval = 0.1f;
        [SerializeField] private int tableSortingOrder = 200;
        [SerializeField] private int flightSortingOrder = 300;

        private GameSettings settings;
        private PlayerCardDragger dragger;
        private CardLabels labels = new CardLabels(null, null);
        private TableCards cardsOnTable;
        private bool isInputBlocked;

        public event Action<int> OnSelectionChanged;
        public event Action<CardView> OnCardPickedUp;
        public event Action<PlayerId, CardView> OnCardDrawn;
        public event Action<CardView, CardZone> OnCardLanded;
        public event Action<CardView> OnCardFlipped;
        public event Action<CardView, bool> OnCardRevealed;
        public event Action<CardView> OnCardDiscarded;
        public event Action<CardView, bool> OnCardSelectionToggled;

        public int SelectedCount => playerHand != null ? playerHand.SelectedCount : 0;

        public int SlotCount => tableSlots != null ? tableSlots.Length : 0;

        private TableCards CardsOnTable
        {
            get
            {
                if (cardsOnTable == null)
                {
                    cardsOnTable = new TableCards(this, tableSlots, discardPile, claimCaption, Timings);
                    cardsOnTable.Landed += (card, zone) => OnCardLanded?.Invoke(card, zone);
                    cardsOnTable.Revealed += (card, matched) => OnCardRevealed?.Invoke(card, matched);
                    cardsOnTable.Discarded += card => OnCardDiscarded?.Invoke(card);
                }
                return cardsOnTable;
            }
        }

        private TableTimings Timings => new TableTimings
        {
            FlyDuration = flyDuration,
            PlaceInterval = placeInterval,
            DiscardDuration = discardDuration,
            DiscardInterval = discardInterval,
            TableSortingOrder = tableSortingOrder,
            FlightSortingOrder = flightSortingOrder
        };

        public bool IsInputBlocked
        {
            get => isInputBlocked;
            set
            {
                isInputBlocked = value;
                if (value)
                {
                    dragger?.Cancel();
                }
            }
        }

        private void OnEnable()
        {
            if (playerHand != null)
            {
                playerHand.OnSelectionChanged += HandleSelectionChanged;
            }
        }

        private void OnDisable()
        {
            if (playerHand != null)
            {
                playerHand.OnSelectionChanged -= HandleSelectionChanged;
            }
        }

        private void Update()
        {
            if (dragger != null && !isInputBlocked)
            {
                dragger.UpdatePointer();
            }
        }

        public void CollectMissingReferences(List<string> missing, int requiredSlots)
        {
            if (SlotCount < requiredSlots)
            {
                missing.Add($"{name} -> TableController -> Table Slots: needs {requiredSlots}, has {SlotCount}");
            }
        }

        public void Initialize(GameSettings gameSettings, DialogueHub dialogueHub)
        {
            labels = new CardLabels(gameSettings, dialogueHub);
            settings = gameSettings;
            if (playerHand != null)
            {
                playerHand.SetStagingSlots(tableSlots);
            }
            if (dragger == null && playerHand != null)
            {
                dragger = new PlayerCardDragger(playerHand, worldCamera, cardLayers, dropZone, tableSlots, dragSortingOrder);
                dragger.PickedUp += card => OnCardPickedUp?.Invoke(card);
                dragger.SelectionToggled += (card, selected) => OnCardSelectionToggled?.Invoke(card, selected);
            }
            if (dragger != null)
            {
                dragger.Effects = settings != null ? settings.Effects : null;
            }
        }

        public string GetName(CardKind kind)
        {
            return labels.GetName(kind);
        }

        public void ClearAll()
        {
            StopAllCoroutines();
            if (playerHand != null)
            {
                playerHand.Clear();
            }
            if (girlHand != null)
            {
                girlHand.Clear();
            }
            CardsOnTable.Clear();
            dragger?.Reset();
        }

        public Coroutine DrawCard(PlayerId player, CardKind kind, Vector3 origin, Quaternion originRotation)
        {
            return StartCoroutine(DrawRoutine(GetHand(player), kind, origin, originRotation));
        }

        public void SetPlayerSelectionEnabled(bool isEnabled, int maxSelected)
        {
            playerHand.MaxSelected = maxSelected;
            SetPlayerInputEnabled(isEnabled);
        }

        public void SetPlayerInputEnabled(bool isEnabled)
        {
            bool isSelectable = isEnabled && playerHand.IsInteractive;
            if (dragger != null)
            {
                dragger.IsSelectionEnabled = isSelectable;
                if (!isSelectable)
                {
                    dragger.Cancel();
                }
            }
            playerHand.SetInteractable(isSelectable);
        }

        public void ClearPlayerSelection()
        {
            dragger?.Cancel();
            playerHand.ClearSelection();
        }

        public List<CardView> TakeSelectedPlayerCards()
        {
            List<CardView> cards = playerHand.TakeSelected();
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].Interactable = false;
            }
            return cards;
        }

        public List<CardView> TakeCards(PlayerId player, IReadOnlyList<CardKind> kinds)
        {
            HandView hand = GetHand(player);
            List<CardView> cards = new List<CardView>();
            for (int i = 0; i < kinds.Count; i++)
            {
                CardView card = hand.TakeByKind(kinds[i]);
                if (card != null)
                {
                    card.Interactable = false;
                    cards.Add(card);
                }
            }
            return cards;
        }

        public static List<CardKind> KindsOf(IReadOnlyList<CardView> cards)
        {
            List<CardKind> kinds = new List<CardKind>(cards.Count);
            for (int i = 0; i < cards.Count; i++)
            {
                kinds.Add(cards[i].Kind);
            }
            return kinds;
        }

        public IEnumerator PlaceOnTable(IReadOnlyList<CardView> cards, Func<string> caption)
        {
            return CardsOnTable.Place(cards, caption);
        }

        public IEnumerator RevealTable(CardKind claimed, float interval, bool showsMatch)
        {
            return CardsOnTable.Reveal(claimed, interval, showsMatch);
        }

        public IEnumerator ConcealTable(float interval)
        {
            return CardsOnTable.Conceal(interval);
        }

        public IEnumerator DiscardTable()
        {
            return CardsOnTable.Discard();
        }

        public void RefreshTexts()
        {
            labels.Apply(playerHand != null ? playerHand.Cards : null);
            labels.Apply(girlHand != null ? girlHand.Cards : null);
            labels.Apply(CardsOnTable.Cards);
            CardsOnTable.RefreshCaption();
        }

        private HandView GetHand(PlayerId player)
        {
            return player == PlayerId.Human ? playerHand : girlHand;
        }

        private IEnumerator DrawRoutine(HandView hand, CardKind kind, Vector3 origin, Quaternion originRotation)
        {
            if (cardPrefab == null || hand == null)
            {
                yield break;
            }
            CardView card = CreateCard(hand, kind, origin, originRotation);
            hand.Add(card);
            hand.GetTargetWorld(card, out Vector3 position, out Quaternion rotation);
            yield return card.MoveTo(position, rotation, Vector3.one, drawDuration);
            if (card == null)
            {
                yield break;
            }
            OnCardLanded?.Invoke(card, CardZone.Hand);
            Coroutine flip = card.ApplyZone(CardZone.Hand, hand.IsPlayerOwned);
            if (flip != null)
            {
                yield return flip;
            }
            if (card != null && hand == playerHand)
            {
                card.Interactable = dragger != null && dragger.IsSelectionEnabled;
            }
        }

        private CardView CreateCard(HandView hand, CardKind kind, Vector3 origin, Quaternion originRotation)
        {
            CardData data = labels.GetData(kind);
            if (data == null)
            {
                Debug.LogError($"Game settings have no card data for {kind}", this);
            }
            CardView card = Instantiate(cardPrefab, origin, originRotation, hand.transform);
            card.name = cardPrefab.name + "_" + labels.GetName(kind);
            card.Configure(settings != null ? settings.Effects : null);
            card.Flipped += flipped => OnCardFlipped?.Invoke(flipped);
            OnCardDrawn?.Invoke(hand == playerHand ? PlayerId.Human : PlayerId.Girl, card);
            card.SetData(data);
            labels.Apply(card);
            card.ApplyZone(CardZone.Deck, hand.IsPlayerOwned);
            card.Interactable = false;
            float parentScale = hand.transform.lossyScale.x;
            card.transform.localScale = Mathf.Approximately(parentScale, 0f) ? Vector3.one : Vector3.one / parentScale;
            card.SortingOrder = flightSortingOrder;
            return card;
        }

        private void HandleSelectionChanged(int count)
        {
            OnSelectionChanged?.Invoke(count);
        }
    }
}
