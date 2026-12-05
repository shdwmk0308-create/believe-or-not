using LieGame.Core;

namespace LieGame.Game
{
    public sealed class GameHud
    {
        private readonly HealthBarView playerHealth;
        private readonly HealthBarView girlHealth;
        private readonly RoundIndicatorView roundIndicator;
        private readonly TrustIndicatorView trustIndicator;
        private readonly DialogueHub dialogues;
        private GameRules rules;

        public GameHud(HealthBarView playerHealth, HealthBarView girlHealth, RoundIndicatorView roundIndicator, TrustIndicatorView trustIndicator, DialogueHub dialogues)
        {
            this.playerHealth = playerHealth;
            this.girlHealth = girlHealth;
            this.roundIndicator = roundIndicator;
            this.trustIndicator = trustIndicator;
            this.dialogues = dialogues;
        }

        public HealthBarView Bar(PlayerId player)
        {
            return player == PlayerId.Human ? playerHealth : girlHealth;
        }

        public void Configure(GameRules value, EffectsSettings effects)
        {
            rules = value;
            if (rules.Toggles.Health)
            {
                playerHealth.Initialize(effects, () => Ui(UiTextIds.HealthValue));
                girlHealth.Initialize(effects, () => Ui(UiTextIds.HealthValue));
            }
            else
            {
                playerHealth.Initialize(effects, () => Mistakes(PlayerId.Human));
                girlHealth.Initialize(effects, () => Mistakes(PlayerId.Girl));
            }
            trustIndicator.gameObject.SetActive(rules.Toggles.Trust);
            trustIndicator.SetImmediate(rules.Match.Trust.Value);
        }

        public void ResetHealth()
        {
            int max = rules.MatchConfig.StartHealth;
            playerHealth.SetImmediate(rules.GetHealth(PlayerId.Human), max);
            girlHealth.SetImmediate(rules.GetHealth(PlayerId.Girl), max);
        }

        public void ShowHealth(HealthChange change)
        {
            Bar(change.Player).SetValue(change.NewValue);
        }

        public void ShowTrust(int value)
        {
            trustIndicator.SetValue(value);
        }

        public void RefreshRounds()
        {
            MatchState match = rules.Match;
            int round = match.RoundNumber;
            int maxRounds = rules.MatchConfig.MaxRounds;
            roundIndicator.Show(() => TextBank.Format(Ui(UiTextIds.RoundIndicator), round, maxRounds), match.GetWins(PlayerId.Human), match.GetWins(PlayerId.Girl), rules.MatchConfig.RoundsToWin);
        }

        public void RefreshTexts()
        {
            roundIndicator.RefreshTexts();
        }

        private string Mistakes(PlayerId player)
        {
            return rules != null ? TextBank.Format(Ui(UiTextIds.MistakesValue), rules.Match.GetMistakes(player)) : string.Empty;
        }

        private string Ui(string id)
        {
            return dialogues != null ? dialogues.Ui(id) : string.Empty;
        }
    }
}
