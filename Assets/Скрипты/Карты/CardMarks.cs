using TMPro;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class CardMarks
    {
        private readonly TMP_Text label;
        private readonly SpriteRenderer crack;
        private readonly SpriteRenderer background;
        private readonly SpriteRenderer art;
        private readonly Color matchColor;
        private readonly Color mismatchColor;
        private readonly Color mismatchTint;
        private readonly Gradient chameleonGradient;
        private readonly float chameleonSpeed;
        private string matchText = string.Empty;
        private string mismatchText = string.Empty;
        private bool wasLastMatched;
        private bool isChameleonShimmering;
        private bool hasBackgroundColor;
        private Color backgroundColor = Color.white;

        public CardMarks(TMP_Text label, SpriteRenderer crack, SpriteRenderer background, SpriteRenderer art, Color matchColor, Color mismatchColor, Color mismatchTint, Gradient chameleonGradient, float chameleonSpeed)
        {
            this.label = label;
            this.crack = crack;
            this.background = background;
            this.art = art;
            this.matchColor = matchColor;
            this.mismatchColor = mismatchColor;
            this.mismatchTint = mismatchTint;
            this.chameleonGradient = chameleonGradient;
            this.chameleonSpeed = chameleonSpeed;
            if (crack != null)
            {
                crack.enabled = false;
            }
        }

        public void SetBackgroundColor(Color? color)
        {
            hasBackgroundColor = color.HasValue;
            backgroundColor = color ?? Color.white;
        }

        public void SetTexts(string matchMark, string mismatchMark)
        {
            matchText = matchMark ?? string.Empty;
            mismatchText = mismatchMark ?? string.Empty;
            if (label != null && label.gameObject.activeSelf)
            {
                label.text = wasLastMatched ? matchText : mismatchText;
            }
        }

        public void Show(bool matched, bool isChameleon, bool areEffectsOn)
        {
            if (label != null)
            {
                wasLastMatched = matched;
                label.text = matched ? matchText : mismatchText;
                label.color = matched ? matchColor : mismatchColor;
                label.gameObject.SetActive(!string.IsNullOrEmpty(label.text));
            }
            if (isChameleon)
            {
                isChameleonShimmering = areEffectsOn;
            }
            if (matched)
            {
                return;
            }
            if (crack != null)
            {
                crack.enabled = areEffectsOn;
            }
            if (background != null && !isChameleon)
            {
                background.color = backgroundColor * mismatchTint;
            }
            if (art != null && art.enabled)
            {
                art.color = mismatchTint;
            }
        }

        public void Hide()
        {
            if (label != null)
            {
                label.gameObject.SetActive(false);
            }
            if (crack != null)
            {
                crack.enabled = false;
            }
            isChameleonShimmering = false;
            if (background != null && hasBackgroundColor)
            {
                background.color = backgroundColor;
            }
            if (art != null)
            {
                art.color = Color.white;
            }
        }

        public void Update()
        {
            if (isChameleonShimmering && background != null)
            {
                background.color = chameleonGradient.Evaluate(Mathf.Repeat(Time.unscaledTime * chameleonSpeed, 1f));
            }
        }
    }
}
