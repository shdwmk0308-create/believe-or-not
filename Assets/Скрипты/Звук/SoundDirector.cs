using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class SoundDirector : MonoBehaviour
    {
        [Header("Источники событий")]
        [SerializeField] private GameController controller;
        [SerializeField] private TableController table;
        [SerializeField] private GirlController girl;
        [Tooltip("«Интерфейс/Разговор»: приглушение музыки и звук печати текста.")]
        [SerializeField] private DialogueBox dialogueBox;
        [SerializeField] private HealthBarView playerHealth;

        [Header("Исполнитель")]
        [SerializeField] private AudioManager audioManager;

        private GameSettings settings;
        private GameRules rules;
        private bool isScreenDucked;

        private void OnEnable()
        {
            Subscribe(true);
            ButtonFeedback.Hovered += HandleButtonHovered;
            ButtonFeedback.Clicked += HandleButtonClicked;
        }

        private void OnDisable()
        {
            Subscribe(false);
            ButtonFeedback.Hovered -= HandleButtonHovered;
            ButtonFeedback.Clicked -= HandleButtonClicked;
            UnsubscribeRules();
        }

        private void Subscribe(bool isSubscribing)
        {
            SubscribeController(isSubscribing);
            SubscribeTable(isSubscribing);
            SubscribeSpeakers(isSubscribing);
        }

        private void SubscribeController(bool isSubscribing)
        {
            if (controller != null)
            {
                controller.OnMatchStarted -= HandleMatchStarted;
                controller.OnRoundStarting -= HandleRoundStarting;
                controller.OnRoundFinished -= HandleRoundFinished;
                controller.OnMatchFinished -= HandleMatchFinished;
                controller.OnHealthShown -= HandleHealthShown;
                controller.OnTrustShown -= HandleTrustShown;
                controller.OnQuestionStarted -= HandleQuestionStarted;
                controller.OnAnswerShown -= HandleAnswerShown;
                controller.OnStoryStarted -= HandleStoryStarted;
                if (isSubscribing)
                {
                    controller.OnMatchStarted += HandleMatchStarted;
                    controller.OnRoundStarting += HandleRoundStarting;
                    controller.OnRoundFinished += HandleRoundFinished;
                    controller.OnMatchFinished += HandleMatchFinished;
                    controller.OnHealthShown += HandleHealthShown;
                    controller.OnTrustShown += HandleTrustShown;
                    controller.OnQuestionStarted += HandleQuestionStarted;
                    controller.OnAnswerShown += HandleAnswerShown;
                    controller.OnStoryStarted += HandleStoryStarted;
                }
            }
        }

        private void SubscribeTable(bool isSubscribing)
        {
            if (table != null)
            {
                table.OnCardDrawn -= HandleCardDrawn;
                table.OnCardLanded -= HandleCardLanded;
                table.OnCardFlipped -= HandleCardFlipped;
                table.OnCardRevealed -= HandleCardRevealed;
                table.OnCardDiscarded -= HandleCardDiscarded;
                table.OnCardSelectionToggled -= HandleSelectionToggled;
                table.OnCardPickedUp -= HandleCardPickedUp;
                if (isSubscribing)
                {
                    table.OnCardDrawn += HandleCardDrawn;
                    table.OnCardLanded += HandleCardLanded;
                    table.OnCardFlipped += HandleCardFlipped;
                    table.OnCardRevealed += HandleCardRevealed;
                    table.OnCardDiscarded += HandleCardDiscarded;
                    table.OnCardSelectionToggled += HandleSelectionToggled;
                    table.OnCardPickedUp += HandleCardPickedUp;
                }
            }
        }

        private void SubscribeSpeakers(bool isSubscribing)
        {
            if (girl != null)
            {
                girl.TalkStarted -= HandleTalkStarted;
                girl.TalkFinished -= HandleTalkFinished;
                girl.Blip -= HandleBlip;
                if (isSubscribing)
                {
                    girl.TalkStarted += HandleTalkStarted;
                    girl.TalkFinished += HandleTalkFinished;
                    girl.Blip += HandleBlip;
                }
            }
            if (dialogueBox != null)
            {
                dialogueBox.TalkStarted -= HandleTalkStarted;
                dialogueBox.TalkFinished -= HandleTalkFinished;
                dialogueBox.Blip -= HandleBlip;
                if (isSubscribing)
                {
                    dialogueBox.TalkStarted += HandleTalkStarted;
                    dialogueBox.TalkFinished += HandleTalkFinished;
                    dialogueBox.Blip += HandleBlip;
                }
            }
        }

        private void HandleMatchStarted(GameRules newRules)
        {
            UnsubscribeRules();
            rules = newRules;
            settings = controller.Settings;
            if (rules != null)
            {
                rules.OnCardsPlaced += HandleCardsPlaced;
                rules.OnDecisionMade += HandleDecisionMade;
            }
            if (audioManager != null)
            {
                audioManager.Initialize(settings.Sounds, settings.Effects);
                audioManager.StartMusic(settings.Sounds != null ? settings.Sounds.Music : null);
                audioManager.SetLowHealth(false);
            }
            isScreenDucked = false;
            SetDucked(false);
        }

        private void UnsubscribeRules()
        {
            if (rules != null)
            {
                rules.OnCardsPlaced -= HandleCardsPlaced;
                rules.OnDecisionMade -= HandleDecisionMade;
                rules = null;
            }
        }

        private void HandleRoundStarting(int round)
        {
            if (audioManager != null)
            {
                audioManager.SetLowHealth(false);
            }
            Play(SoundEvent.RoundStart);
        }

        private void HandleRoundFinished(PlayerId? winner)
        {
            Play(SoundEvent.RoundEnd);
        }

        private void HandleMatchFinished(PlayerId winner)
        {
            isScreenDucked = true;
            SetDucked(true);
            Play(winner == PlayerId.Girl ? SoundEvent.Defeat : SoundEvent.Victory);
        }

        private void HandleStoryStarted()
        {
            isScreenDucked = true;
            SetDucked(true);
        }

        private void HandleHealthShown(HealthChange change, int cardCount)
        {
            if (change.Delta < 0)
            {
                Play(SoundEvent.Damage);
            }
            else if (change.Delta > 0)
            {
                Play(SoundEvent.Heal);
            }
            if (audioManager != null)
            {
                audioManager.SetLowHealth(playerHealth != null && playerHealth.IsLow);
            }
        }

        private void HandleTrustShown(TrustChange change)
        {
            if (change.Reason != TrustChangeReason.Drift && change.Delta != 0)
            {
                Play(change.Delta > 0 ? SoundEvent.TrustUp : SoundEvent.TrustDown);
            }
        }

        private void HandleQuestionStarted(PlayerId asker)
        {
            Play(SoundEvent.Question);
        }

        private void HandleAnswerShown(bool isCorrect)
        {
            Play(isCorrect ? SoundEvent.CorrectAnswer : SoundEvent.WrongAnswer);
        }

        private void HandleCardDrawn(PlayerId player, CardView card)
        {
            Play(controller != null && controller.Phase == TurnPhase.Dealing ? SoundEvent.Deal : SoundEvent.Draw);
        }

        private void HandleCardLanded(CardView card, CardZone zone)
        {
            if (zone == CardZone.Table && card != null)
            {
                Play(SoundEvent.Land);
            }
        }

        private void HandleCardFlipped(CardView card)
        {
            Play(SoundEvent.Flip);
        }

        private void HandleCardRevealed(CardView card, bool matched)
        {
            Play(matched ? SoundEvent.Match : SoundEvent.Mismatch);
        }

        private void HandleCardDiscarded(CardView card)
        {
            Play(SoundEvent.Discard);
        }

        private void HandleSelectionToggled(CardView card, bool isSelected)
        {
            Play(isSelected ? SoundEvent.Select : SoundEvent.Deselect);
        }

        private void HandleCardPickedUp(CardView card)
        {
            Play(SoundEvent.PickUp);
        }

        private void HandleCardsPlaced(PlayerId player, Claim claim)
        {
            Play(SoundEvent.Place);
        }

        private void HandleDecisionMade(PlayerId responder, Verdict verdict)
        {
            Play(verdict == Verdict.Believe ? SoundEvent.Believe : SoundEvent.Disbelieve);
        }

        private void HandleTalkStarted()
        {
            SetDucked(true);
        }

        private void HandleTalkFinished()
        {
            SetDucked(isScreenDucked);
        }

        private void HandleBlip()
        {
            EffectsSettings effects = settings != null ? settings.Effects : null;
            Play(SoundEvent.TextBlip, effects != null ? effects.BlipVolume : 0.5f);
        }

        private void HandleButtonHovered()
        {
            Play(SoundEvent.ButtonHover);
        }

        private void HandleButtonClicked()
        {
            Play(SoundEvent.ButtonClick);
        }

        private void SetDucked(bool value)
        {
            if (audioManager != null)
            {
                audioManager.SetDucked(value);
            }
        }

        private void Play(SoundEvent soundEvent, float volume = 1f)
        {
            if (audioManager != null)
            {
                audioManager.Play(soundEvent, volume);
            }
        }
    }
}
