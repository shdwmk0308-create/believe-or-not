using System.Collections.Generic;

namespace LieGame.Core
{
    public static class MoveValidator
    {
        public static MoveError NotOver(RulesPhase phase)
        {
            if (phase == RulesPhase.GameOver)
            {
                return MoveError.GameOver;
            }
            return phase == RulesPhase.RoundOver ? MoveError.RoundOver : MoveError.None;
        }

        public static MoveError Active(GameRules rules, PlayerId player, RulesPhase required)
        {
            MoveError over = NotOver(rules.Phase);
            if (over != MoveError.None)
            {
                return over;
            }
            if (player != rules.ActivePlayer)
            {
                return MoveError.NotYourTurn;
            }
            return rules.Phase != required ? MoveError.WrongPhase : MoveError.None;
        }

        public static MoveError Play(GameRules rules, PlayerId player, IReadOnlyList<CardKind> cards, CardKind claimed)
        {
            MoveError common = Active(rules, player, RulesPhase.AwaitingPlay);
            if (common != MoveError.None)
            {
                return common;
            }
            if (cards == null || cards.Count == 0)
            {
                return MoveError.TooFewCards;
            }
            if (cards.Count > rules.Config.MaxCardsPerPlay)
            {
                return MoveError.TooManyCards;
            }
            IReadOnlyList<CardKind> hand = rules.GetHand(player);
            for (int i = 0; i < cards.Count; i++)
            {
                if (CardKinds.Count(cards, cards[i]) > CardKinds.Count(hand, cards[i]))
                {
                    return MoveError.CardNotInHand;
                }
            }
            return rules.Config.Contains(claimed) ? MoveError.None : MoveError.InvalidClaim;
        }

        public static MoveError Verdict(GameRules rules, PlayerId responder)
        {
            MoveError over = NotOver(rules.Phase);
            if (over != MoveError.None)
            {
                return over;
            }
            if (rules.Phase != RulesPhase.AwaitingVerdict)
            {
                return MoveError.WrongPhase;
            }
            return responder != rules.Responder ? MoveError.NotYourTurn : MoveError.None;
        }

        public static MoveError GirlAnswer(GameRules rules)
        {
            MoveError over = NotOver(rules.Phase);
            if (over != MoveError.None)
            {
                return over;
            }
            return rules.PendingQuestion == PlayerId.Girl ? MoveError.None : MoveError.NoQuestion;
        }

        public static MoveError DiscardSet(GameRules rules, PlayerId player, CardKind kind)
        {
            MoveError common = Active(rules, player, RulesPhase.AwaitingPlay);
            if (common != MoveError.None)
            {
                return common;
            }
            if (!CardKinds.IsAnimal(kind))
            {
                return MoveError.InvalidClaim;
            }
            return CardKinds.Count(rules.GetHand(player), kind) < GameRules.SetSize ? MoveError.CardNotInHand : MoveError.None;
        }
    }
}
