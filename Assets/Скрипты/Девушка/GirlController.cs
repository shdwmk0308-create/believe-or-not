using System;
using LieGame.Core;
using TMPro;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class GirlController : MonoBehaviour
    {
        [Header("Персонаж")]
        [SerializeField] private SpriteRenderer bodyRenderer;
        [Tooltip("Второй SpriteRenderer поверх тела для плавной смены выражений.")]
        [SerializeField] private SpriteRenderer crossfadeRenderer;
        [SerializeField] private Transform swayRoot;

        [Header("Моргание")]
        [SerializeField] private Vector2 blinkInterval = new Vector2(2.5f, 5f);
        [SerializeField] private float blinkDuration = 0.12f;

        [Header("Дыхание")]
        [SerializeField] private float breathScale = 0.012f;
        [SerializeField] private float breathSpeed = 0.28f;
        [SerializeField] private float swayAngle = 1.2f;

        [Header("Реакции")]
        [SerializeField, Range(0.05f, 1f)] private float crossfadeDuration = 0.2f;
        [Tooltip("Сколько секунд лицо плавно меняется на следующий этап («Лицо по ходу игры» в «ПерсонажДевушки»).")]
        [SerializeField, Range(0.05f, 5f)] private float faceChangeDuration = 1.6f;
        [SerializeField] private float flinchDistance = 0.12f;
        [SerializeField, Range(0.05f, 1f)] private float flinchDuration = 0.35f;
        [SerializeField] private float questionTilt = 6f;

        [Header("Пузырь диалога")]
        [SerializeField] private CanvasGroup bubbleGroup;
        [SerializeField] private RectTransform bubbleRect;
        [SerializeField] private TMP_Text bubbleLabel;
        [SerializeField] private float holdAfterTyping = 0.8f;
        [SerializeField, Range(0f, 0.3f)] private float characterPunch = 0.04f;
        [SerializeField, Range(0.05f, 1f)] private float popDuration = 0.25f;

        private const float MinBlinkInterval = 0.1f;

        private GirlCharacter character;
        private EffectsSettings effects;
        private GirlExpression expression = GirlExpression.Neutral;
        private int playerWins;
        private Sprite eyesOpen;
        private Sprite eyesClosed;
        private float nextBlinkTime;
        private float blinkEndTime;
        private bool isBlinking;
        private GirlSpeech speech;
        private GirlPose pose;
        private Coroutine crossfadeRoutine;
        private TextBank textBank;
        private DialogueHub hub;

        public event Action TalkStarted;
        public event Action TalkFinished;
        public event Action Blip;

        public GirlCharacter Character => character;

        public GirlExpression Expression => expression;

        public Vector2 TellOffset => pose.TellOffset;

        public float TellAngle => pose.TellAngle;

        public float SpeechSpeed
        {
            get => speech != null ? speech.Speed : 1f;
            set
            {
                if (speech != null)
                {
                    speech.Speed = value;
                }
            }
        }

        private Language CurrentLanguage => hub != null ? hub.CurrentLanguage : Language.Russian;

        private void Awake()
        {
            if (swayRoot == null)
            {
                swayRoot = transform;
            }
            pose = new GirlPose(this, swayRoot, breathScale, breathSpeed, swayAngle, flinchDistance, flinchDuration, questionTilt);
            speech = new GirlSpeech(this, bubbleGroup, bubbleRect, bubbleLabel, holdAfterTyping, characterPunch, popDuration);
            speech.TalkStarted += () => TalkStarted?.Invoke();
            speech.TalkFinished += () => TalkFinished?.Invoke();
            speech.Blip += () => Blip?.Invoke();
            if (crossfadeRenderer != null)
            {
                crossfadeRenderer.color = new Color(1f, 1f, 1f, 0f);
            }
            textBank = new TextBank(new SystemRandom(Environment.TickCount));
            ScheduleBlink();
            HideBubble();
        }

        private void Update()
        {
            UpdateBlink();
            pose.Update();
            speech.Update();
        }

        private void OnEnable()
        {
            if (hub != null)
            {
                hub.LanguageChanged -= RestartLine;
                hub.LanguageChanged += RestartLine;
            }
        }

        private void OnDisable()
        {
            if (hub != null)
            {
                hub.LanguageChanged -= RestartLine;
            }
        }

        public void Initialize(GirlCharacter girlCharacter, EffectsSettings effectsSettings, DialogueHub dialogueHub)
        {
            character = girlCharacter;
            effects = effectsSettings;
            speech.Effects = effectsSettings;
            if (hub != dialogueHub)
            {
                if (hub != null)
                {
                    hub.LanguageChanged -= RestartLine;
                }
                hub = dialogueHub;
                if (hub != null && isActiveAndEnabled)
                {
                    hub.LanguageChanged += RestartLine;
                }
            }
            SetExpression(GirlExpression.Neutral);
        }

        public void RestartLine()
        {
            speech.Restart();
        }

        public void ResetState()
        {
            HideBubble();
            SetTilt(false);
            SetTellPose(Vector2.zero, 0f);
            SpeechSpeed = 1f;
            playerWins = 0;
            SetExpression(GirlExpression.Neutral);
        }

        public void SetPlayerWins(int wins)
        {
            if (wins == playerWins)
            {
                return;
            }
            playerWins = wins;
            ChangeSprite(expression, faceChangeDuration);
        }

        public void SetExpression(GirlExpression value)
        {
            ChangeSprite(value, crossfadeDuration);
        }

        public Func<string> PickLine(GirlSituation situation, params object[] args)
        {
            if (character == null)
            {
                return () => string.Empty;
            }
            LineSet set = character.GetLines(situation);
            SetExpression(set.Expression);
            int index = textBank.PickIndex(situation, set.Lines.Count);
            GirlCharacter source = character;
            return () => TextBank.Format(source.GetLine(situation, index, CurrentLanguage), TextBank.ResolveArgs(args));
        }

        public Coroutine Say(GirlSituation situation, params object[] args)
        {
            return SayText(PickLine(situation, args));
        }

        public Coroutine SayText(Func<string> text)
        {
            return speech.Say(text);
        }

        public void Flinch()
        {
            if (!isActiveAndEnabled || (effects != null && !effects.IsEnabled))
            {
                return;
            }
            pose.Flinch();
        }

        public void SetTellPose(Vector2 offset, float angle)
        {
            pose.SetTell(offset, angle);
        }

        public void Blink()
        {
            if (eyesClosed == null)
            {
                pose.Twitch();
                return;
            }
            isBlinking = true;
            blinkEndTime = Time.time + blinkDuration;
            ApplySprite();
        }

        public void SetTilt(bool isTilted)
        {
            pose.SetTilt(isTilted);
        }

        public void HideBubble()
        {
            speech.Hide();
        }

        private void ChangeSprite(GirlExpression value, float duration)
        {
            Sprite previous = bodyRenderer != null ? bodyRenderer.sprite : null;
            expression = value;
            eyesOpen = null;
            eyesClosed = null;
            if (character != null && !character.TryGetStageSprites(playerWins, out eyesOpen, out eyesClosed))
            {
                character.TryGetSprites(value, out eyesOpen, out eyesClosed);
            }
            ApplySprite();
            if (previous != null && crossfadeRenderer != null && bodyRenderer.sprite != previous && isActiveAndEnabled)
            {
                crossfadeRenderer.sprite = previous;
                Tween.Restart(this, ref crossfadeRoutine, Tween.Run(1f, 0f, duration, EaseType.OutQuad, a => crossfadeRenderer.color = new Color(1f, 1f, 1f, a), () => crossfadeRoutine = null));
            }
        }

        private void UpdateBlink()
        {
            if (isBlinking)
            {
                if (Time.time >= blinkEndTime)
                {
                    isBlinking = false;
                    ApplySprite();
                    ScheduleBlink();
                }
                return;
            }
            if (Time.time >= nextBlinkTime && eyesClosed != null)
            {
                isBlinking = true;
                blinkEndTime = Time.time + blinkDuration;
                ApplySprite();
            }
        }

        private void ScheduleBlink()
        {
            float min = Mathf.Max(MinBlinkInterval, Mathf.Min(blinkInterval.x, blinkInterval.y));
            float max = Mathf.Max(min, Mathf.Max(blinkInterval.x, blinkInterval.y));
            nextBlinkTime = Time.time + UnityEngine.Random.Range(min, max);
        }

        private void ApplySprite()
        {
            if (bodyRenderer == null)
            {
                return;
            }
            Sprite sprite = isBlinking && eyesClosed != null ? eyesClosed : eyesOpen;
            if (sprite != null)
            {
                bodyRenderer.sprite = sprite;
            }
        }
    }
}
