using System;
using System.Collections;
using LieGame.Core;
using TMPro;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class GirlSpeech
    {
        private const float LabelPunchDecay = 0.6f;
        private const float PopStartScale = 0.6f;
        private const float DefaultCharactersPerSecond = 40f;
        private const float DefaultPunctuationPause = 0.15f;
        private const int DefaultBlipEvery = 2;
        private const float MinSpeed = 0.1f;

        private readonly MonoBehaviour host;
        private readonly CanvasGroup group;
        private readonly RectTransform rect;
        private readonly TMP_Text label;
        private readonly float holdAfterTyping;
        private readonly float characterPunch;
        private readonly float popDuration;
        private readonly Vector3 baseScale;
        private Coroutine typing;
        private Coroutine popRoutine;
        private bool isRestartRequested;
        private float labelPunch;

        public event Action TalkStarted;
        public event Action TalkFinished;
        public event Action Blip;

        public GirlSpeech(MonoBehaviour host, CanvasGroup group, RectTransform rect, TMP_Text label, float holdAfterTyping, float characterPunch, float popDuration)
        {
            this.host = host;
            this.group = group;
            this.rect = rect;
            this.label = label;
            this.holdAfterTyping = holdAfterTyping;
            this.characterPunch = characterPunch;
            this.popDuration = popDuration;
            baseScale = rect != null ? rect.localScale : Vector3.one;
        }

        public EffectsSettings Effects { get; set; }

        public float Speed { get; set; } = 1f;

        public void Update()
        {
            if (label != null)
            {
                label.rectTransform.localScale = Vector3.one * (1f + labelPunch);
                labelPunch = Mathf.MoveTowards(labelPunch, 0f, Time.unscaledDeltaTime * LabelPunchDecay);
            }
        }

        public void Restart()
        {
            if (typing != null)
            {
                isRestartRequested = true;
            }
        }

        public Coroutine Say(Func<string> text)
        {
            if (text == null || string.IsNullOrEmpty(text()))
            {
                return null;
            }
            if (typing != null)
            {
                host.StopCoroutine(typing);
            }
            isRestartRequested = false;
            typing = host.StartCoroutine(TypeRoutine(text));
            return typing;
        }

        public void Hide()
        {
            if (typing != null)
            {
                host.StopCoroutine(typing);
                typing = null;
                TalkFinished?.Invoke();
            }
            GameUI.SetVisible(group, false);
            if (label != null)
            {
                label.text = string.Empty;
            }
        }

        private IEnumerator TypeRoutine(Func<string> source)
        {
            bool wasVisible = group != null && group.alpha > 0.5f;
            GameUI.SetVisible(group, true);
            if (group != null)
            {
                group.interactable = false;
                group.blocksRaycasts = false;
            }
            if (!wasVisible && rect != null)
            {
                Tween.Restart(host, ref popRoutine, Tween.Run(0f, 1f, popDuration, EaseType.OutBack, value => rect.localScale = baseScale * Mathf.LerpUnclamped(PopStartScale, 1f, value), () => popRoutine = null));
            }
            TalkStarted?.Invoke();
            bool isFinished = false;
            while (!isFinished)
            {
                isRestartRequested = false;
                if (label != null)
                {
                    yield return TypeOnce(source());
                    if (isRestartRequested)
                    {
                        continue;
                    }
                }
                float hold = 0f;
                while (hold < holdAfterTyping && !isRestartRequested)
                {
                    hold += Time.deltaTime;
                    yield return null;
                }
                isFinished = !isRestartRequested;
            }
            typing = null;
            TalkFinished?.Invoke();
        }

        private IEnumerator TypeOnce(string text)
        {
            label.text = text;
            label.maxVisibleCharacters = 0;
            label.ForceMeshUpdate();
            int total = label.textInfo.characterCount;
            float speed = (Effects != null ? Effects.CharactersPerSecond : DefaultCharactersPerSecond) * Mathf.Max(MinSpeed, Speed);
            float pause = Effects != null ? Effects.PunctuationPause : DefaultPunctuationPause;
            float shown = 0f;
            int visible = 0;
            while (visible < total && !isRestartRequested)
            {
                shown += speed * Time.deltaTime;
                int target = Mathf.Min(total, Mathf.FloorToInt(shown));
                while (visible < target)
                {
                    char character = label.textInfo.characterInfo[visible].character;
                    visible++;
                    ShowCharacter(character, visible);
                    if (TextBank.IsPausePunctuation(character) && visible < total && pause > 0f)
                    {
                        yield return new WaitForSeconds(pause);
                        shown = visible;
                        target = visible;
                    }
                }
                yield return null;
            }
            if (!isRestartRequested)
            {
                label.maxVisibleCharacters = total;
            }
        }

        private void ShowCharacter(char character, int visible)
        {
            label.maxVisibleCharacters = visible;
            if (char.IsWhiteSpace(character))
            {
                return;
            }
            labelPunch = characterPunch;
            int blipEvery = Effects != null ? Effects.BlipEvery : DefaultBlipEvery;
            if (visible % Mathf.Max(1, blipEvery) == 0)
            {
                Blip?.Invoke();
            }
        }
    }
}
