using System.Collections;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class CardPulse
    {
        private const float PunchDuration = 0.3f;
        private const float FlashStartAlpha = 0.85f;
        private const float FlashDuration = 0.22f;

        private readonly MonoBehaviour host;
        private readonly SpriteRenderer flash;
        private Coroutine punchRoutine;
        private Coroutine flashRoutine;

        public CardPulse(MonoBehaviour host, SpriteRenderer flash)
        {
            this.host = host;
            this.flash = flash;
            if (flash != null)
            {
                Color color = flash.color;
                color.a = 0f;
                flash.color = color;
            }
        }

        public float Punch { get; private set; }
        public EffectsSettings Effects { get; set; }

        public void StartPunch(float strength)
        {
            if (!host.isActiveAndEnabled || strength <= 0f)
            {
                return;
            }
            Tween.Restart(host, ref punchRoutine, PunchRoutine(strength));
        }

        public void Flash(Color color)
        {
            if (flash == null || !host.isActiveAndEnabled)
            {
                return;
            }
            float scale = Effects != null ? Mathf.Min(1f, Effects.FlashScale) : 1f;
            if (scale <= 0f)
            {
                return;
            }
            Tween.Restart(host, ref flashRoutine, Tween.Run(FlashStartAlpha * scale, 0f, FlashDuration, EaseType.OutQuad, value =>
            {
                Color tinted = color;
                tinted.a = value;
                flash.color = tinted;
            }, () => flashRoutine = null));
        }

        private IEnumerator PunchRoutine(float strength)
        {
            yield return Tween.Punch(PunchDuration, value => Punch = value * strength);
            punchRoutine = null;
        }
    }
}
