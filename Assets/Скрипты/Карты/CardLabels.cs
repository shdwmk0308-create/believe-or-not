using System.Collections.Generic;
using LieGame.Core;

namespace LieGame.Game
{
    public sealed class CardLabels
    {
        private readonly GameSettings settings;
        private readonly DialogueHub hub;

        public CardLabels(GameSettings settings, DialogueHub hub)
        {
            this.settings = settings;
            this.hub = hub;
        }

        public CardData GetData(CardKind kind)
        {
            return settings != null ? settings.GetData(kind) : null;
        }

        public string GetName(CardKind kind)
        {
            return settings != null ? settings.GetName(kind, hub != null ? hub.CurrentLanguage : Language.Russian) : kind.ToString();
        }

        public void Apply(IReadOnlyList<CardView> cards)
        {
            if (cards == null)
            {
                return;
            }
            for (int i = 0; i < cards.Count; i++)
            {
                Apply(cards[i]);
            }
        }

        public void Apply(CardView card)
        {
            if (card == null)
            {
                return;
            }
            string match = hub != null ? hub.Ui(UiTextIds.MatchMark) : string.Empty;
            string mismatch = hub != null ? hub.Ui(UiTextIds.MismatchMark) : string.Empty;
            card.SetTexts(card.Data != null ? GetName(card.Kind) : string.Empty, match, mismatch);
        }
    }
}
