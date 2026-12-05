using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class RoundIndicatorView : MonoBehaviour
    {
        [SerializeField] private TMP_Text roundLabel;
        [SerializeField] private Image[] playerDots;
        [SerializeField] private Image[] girlDots;
        [SerializeField] private Color wonColor = Color.white;
        [SerializeField] private Color emptyColor = Color.white;

        private Func<string> roundText;

        public void Show(Func<string> text, int playerWins, int girlWins, int roundsToWin)
        {
            roundText = text;
            RefreshTexts();
            ApplyDots(playerDots, playerWins, roundsToWin);
            ApplyDots(girlDots, girlWins, roundsToWin);
        }

        public void RefreshTexts()
        {
            if (roundLabel != null)
            {
                roundLabel.text = roundText != null ? roundText() : string.Empty;
            }
        }

        private void ApplyDots(Image[] dots, int wins, int roundsToWin)
        {
            if (dots == null)
            {
                return;
            }
            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i] == null)
                {
                    continue;
                }
                dots[i].gameObject.SetActive(i < roundsToWin);
                dots[i].color = i < wins ? wonColor : emptyColor;
            }
        }
    }
}
