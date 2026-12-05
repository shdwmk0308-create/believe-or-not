using System;
using LieGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace LieGame.Game
{
    public sealed class CardView : MonoBehaviour
    {
        [SerializeField] private Transform flipRoot;
        [SerializeField] private GameObject faceRoot;
        [SerializeField] private SpriteRenderer faceRenderer;
        [SerializeField] private SpriteRenderer artRenderer;
        [SerializeField] private SpriteRenderer backgroundRenderer;
        [SerializeField] private SpriteRenderer backRenderer;
        [SerializeField] private SpriteRenderer chameleonBadge;
        [SerializeField] private SpriteRenderer highlightRenderer;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private SortingGroup sortingGroup;
        [SerializeField] private float flipDuration = 0.35f;
        [SerializeField] private float hoverScale = 1.06f;

        [Header("Выбор")]
        [SerializeField] private Color selectedColor = Color.white;
        [SerializeField] private float shakeDuration = 0.25f;
        [SerializeField] private float shakeDistance = 0.08f;
        [SerializeField] private float shakeFrequency = 30f;

        [Header("Отметка при вскрытии")]
        [SerializeField] private TMP_Text matchLabel;
        [SerializeField] private Color matchColor = Color.white;
        [SerializeField] private Color mismatchColor = Color.white;

        [Header("Эффекты")]
        [Tooltip("Тень под картой, растёт в полёте.")]
        [SerializeField] private SpriteRenderer shadowRenderer;
        [Tooltip("Оверлей трещины при несовпадении.")]
        [SerializeField] private SpriteRenderer crackRenderer;
        [Tooltip("Белая вспышка в середине переворота.")]
        [SerializeField] private SpriteRenderer flashRenderer;
        [Tooltip("След за летящей картой.")]
        [SerializeField] private TrailRenderer trail;
        [Tooltip("Радужное переливание вскрытого Хамелеона.")]
        [SerializeField] private Gradient chameleonGradient = new Gradient();
        [SerializeField, Range(0.05f, 2f)] private float chameleonSpeed = 0.4f;
        [SerializeField] private Vector3 shadowOffset = new Vector3(0.08f, -0.12f, 0f);
        [SerializeField, Range(0f, 1f)] private float shadowFlightGrowth = 0.35f;
        [SerializeField, Range(0f, 1f)] private float flipPunch = 0.12f;
        [SerializeField, Range(0f, 1f)] private float selectPunch = 0.1f;
        [SerializeField] private Color mismatchTint = Color.white;

        private CardData data;
        private EffectsSettings effects;
        private CardZone zone = CardZone.Deck;
        private bool isPlayerOwned;
        private bool isRevealedOnTable;
        private bool isFaceUp = true;
        private bool isHovered;
        private bool isSelected;
        private bool isInteractable;
        private bool isDragging;
        private Color hoverColor = Color.white;
        private CardMotion motion;
        private CardPose pose;
        private CardMarks marks;
        private CardFace face;
        private CardPulse pulse;
        private CardFlip flip;

        public event Action<CardView> Flipped;

        public CardData Data => data;
        public CardKind Kind => data != null ? data.Kind : CardKind.Fox;
        public bool IsPlayerOwned => isPlayerOwned;
        public bool IsFlipping => flip.IsFlipping;
        public bool IsMoving => motion != null && motion.IsMoving;
        public bool IsHovered => isHovered;

        public float TargetRaise
        {
            get => pose.TargetRaise;
            set => pose.TargetRaise = value;
        }

        public bool Interactable
        {
            get => isInteractable;
            set
            {
                isInteractable = value;
                if (!isInteractable)
                {
                    SetHovered(false);
                }
            }
        }

        public bool Selected
        {
            get => isSelected;
            set
            {
                if (isSelected == value)
                {
                    return;
                }
                isSelected = value;
                ApplyHighlight();
                if (isSelected)
                {
                    pulse.StartPunch(selectPunch);
                }
            }
        }

        public int SortingOrder
        {
            get => sortingGroup != null ? sortingGroup.sortingOrder : 0;
            set
            {
                if (sortingGroup != null)
                {
                    sortingGroup.sortingOrder = value;
                }
            }
        }

        private void Awake()
        {
            if (highlightRenderer != null)
            {
                hoverColor = highlightRenderer.color;
            }
            pulse = new CardPulse(this, flashRenderer);
            flip = new CardFlip(this, flipDuration);
            motion = new CardMotion(this, trail, shakeDuration, shakeDistance, shakeFrequency);
            pose = new CardPose(flipRoot, shadowRenderer != null ? shadowRenderer.transform : null, motion, shadowOffset, shadowFlightGrowth);
            face = new CardFace(faceRoot, faceRenderer, artRenderer, backgroundRenderer, backRenderer, chameleonBadge, nameLabel);
            marks = new CardMarks(matchLabel, crackRenderer, backgroundRenderer, artRenderer, matchColor, mismatchColor, mismatchTint, chameleonGradient, chameleonSpeed);
            HideMatch();
            ApplyHighlight();
        }

        private void Update()
        {
            pose.Update(Time.unscaledDeltaTime, isDragging, isHovered);
            pose.Apply(flip.Angle, isHovered || isSelected ? hoverScale : 1f, pulse.Punch);
            marks.Update();
        }

        public void Configure(EffectsSettings effectsSettings)
        {
            effects = effectsSettings;
            motion.Effects = effectsSettings;
            pose.Effects = effectsSettings;
            pulse.Effects = effectsSettings;
        }

        public void SetData(CardData cardData)
        {
            data = cardData;
            marks.SetBackgroundColor(data != null ? data.BackgroundColor : (Color?)null);
            if (data != null)
            {
                face.Show(data);
            }
        }

        public void SetPointer(Vector3 worldPoint)
        {
            pose.PointAt(transform, worldPoint);
        }

        public void SetDragging(bool value)
        {
            if (isDragging == value)
            {
                return;
            }
            isDragging = value;
            pose.ResetDragTilt();
            if (isDragging)
            {
                SetHovered(false);
            }
            ApplyHighlight();
        }

        public void SetDragVelocity(Vector2 velocity)
        {
            pose.SetDragVelocity(velocity);
        }

        public Coroutine ApplyZone(CardZone newZone, bool isPlayerOwner)
        {
            zone = newZone;
            isPlayerOwned = isPlayerOwner;
            if (zone != CardZone.Table)
            {
                isRevealedOnTable = false;
                HideMatch();
            }
            bool shouldFaceUp = ResolveFaceUp();
            if (zone == CardZone.Deck || zone == CardZone.Discard)
            {
                flip.Stop();
                ApplyFace(false);
                return null;
            }
            if (!flip.IsFlipping && shouldFaceUp == isFaceUp)
            {
                return null;
            }
            return flip.Play(TurnOverAtEdge);
        }

        public Coroutine Reveal()
        {
            if (zone != CardZone.Table)
            {
                return null;
            }
            isRevealedOnTable = true;
            return ApplyZone(CardZone.Table, isPlayerOwned);
        }

        public Coroutine Conceal()
        {
            if (zone != CardZone.Table)
            {
                return null;
            }
            isRevealedOnTable = false;
            HideMatch();
            return ApplyZone(CardZone.Table, isPlayerOwned);
        }

        public void SetTexts(string displayName, string matchMark, string mismatchMark)
        {
            if (nameLabel != null)
            {
                nameLabel.text = displayName ?? string.Empty;
            }
            marks.SetTexts(matchMark, mismatchMark);
        }

        public void ShowMatch(bool matched)
        {
            if (!isFaceUp)
            {
                return;
            }
            marks.Show(matched, Kind == CardKind.Chameleon, effects == null || effects.IsEnabled);
            if (matched)
            {
                pulse.StartPunch(flipPunch);
                return;
            }
            pulse.Flash(mismatchColor);
            Shake();
        }

        public void HideMatch()
        {
            marks.Hide();
        }

        public Coroutine MoveTo(Vector3 position, Quaternion rotation, Vector3 localScale, float duration)
        {
            return motion.MoveTo(position, rotation, localScale, duration);
        }

        public void Shake()
        {
            motion.Shake();
        }

        public void SetHovered(bool value)
        {
            bool isHoveredNow = value && isInteractable;
            if (isHovered == isHoveredNow)
            {
                return;
            }
            isHovered = isHoveredNow;
            ApplyHighlight();
        }

        private bool ResolveFaceUp()
        {
            switch (zone)
            {
                case CardZone.Hand:
                    return isPlayerOwned;
                case CardZone.Table:
                    return isRevealedOnTable;
                default:
                    return false;
            }
        }

        private void ApplyHighlight()
        {
            if (highlightRenderer != null)
            {
                highlightRenderer.enabled = isHovered || isSelected || isDragging;
                highlightRenderer.color = isSelected ? selectedColor : hoverColor;
            }
        }

        private void ApplyFace(bool shouldFaceUp)
        {
            isFaceUp = shouldFaceUp;
            face.SetFaceUp(shouldFaceUp);
            if (!shouldFaceUp)
            {
                HideMatch();
            }
        }

        private void TurnOverAtEdge()
        {
            ApplyFace(ResolveFaceUp());
            pulse.Flash(Color.white);
            pulse.StartPunch(flipPunch);
            Flipped?.Invoke(this);
        }
    }

    public enum CardZone
    {
        Deck,
        Hand,
        Table,
        Discard
    }
}
