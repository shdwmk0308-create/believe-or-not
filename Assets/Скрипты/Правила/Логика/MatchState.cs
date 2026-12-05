using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public enum HealthChangeReason
    {
        RoundStart,
        CaughtLying,
        WrongAccusation,
        CorrectAnswer,
        WrongAnswer
    }

    public readonly struct HealthChange
    {
        public HealthChange(PlayerId player, int oldValue, int newValue, HealthChangeReason reason)
        {
            Player = player;
            OldValue = oldValue;
            NewValue = newValue;
            Reason = reason;
        }

        public PlayerId Player { get; }
        public int OldValue { get; }
        public int NewValue { get; }
        public HealthChangeReason Reason { get; }
        public int Delta => NewValue - OldValue;
    }

    public sealed class MatchConfig
    {
        public MatchConfig(int startHealth, int damagePerCard, double wrongAccusationMultiplier, int maxRounds, int roundsToWin, int correctAnswerHeal, int wrongAnswerDamage, TrustConfig trust = null, RuleToggles toggles = null)
        {
            if (startHealth < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(startHealth));
            }
            if (damagePerCard < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damagePerCard));
            }
            if (wrongAccusationMultiplier < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(wrongAccusationMultiplier));
            }
            if (maxRounds < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRounds));
            }
            if (roundsToWin < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(roundsToWin));
            }
            if (correctAnswerHeal < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(correctAnswerHeal));
            }
            if (wrongAnswerDamage < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(wrongAnswerDamage));
            }
            StartHealth = startHealth;
            DamagePerCard = damagePerCard;
            WrongAccusationMultiplier = wrongAccusationMultiplier;
            MaxRounds = maxRounds;
            RoundsToWin = roundsToWin;
            CorrectAnswerHeal = correctAnswerHeal;
            WrongAnswerDamage = wrongAnswerDamage;
            Trust = trust ?? TrustConfig.Default;
            Toggles = toggles ?? RuleToggles.All;
        }

        public int StartHealth { get; }
        public int DamagePerCard { get; }
        public double WrongAccusationMultiplier { get; }
        public int MaxRounds { get; }
        public int RoundsToWin { get; }
        public int CorrectAnswerHeal { get; }
        public int WrongAnswerDamage { get; }
        public TrustConfig Trust { get; }
        public RuleToggles Toggles { get; }

        public int LieDamage(int cardCount)
        {
            return DamagePerCard * Math.Max(0, cardCount);
        }

        public int WrongAccusationDamage(int cardCount)
        {
            return (int)Math.Round(LieDamage(cardCount) * WrongAccusationMultiplier, MidpointRounding.AwayFromZero);
        }
    }

    public sealed class MatchState
    {
        private readonly MatchConfig config;
        private readonly Dictionary<PlayerId, int> health = new Dictionary<PlayerId, int>();
        private readonly Dictionary<PlayerId, int> wins = new Dictionary<PlayerId, int>();
        private readonly Dictionary<PlayerId, int> mistakes = new Dictionary<PlayerId, int>();

        public MatchState(MatchConfig config)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            health[PlayerId.Human] = config.StartHealth;
            health[PlayerId.Girl] = config.StartHealth;
            wins[PlayerId.Human] = 0;
            wins[PlayerId.Girl] = 0;
            mistakes[PlayerId.Human] = 0;
            mistakes[PlayerId.Girl] = 0;
            RoundNumber = 1;
            Trust = new TrustMeter(config.Trust);
        }

        public MatchConfig Config => config;

        public TrustMeter Trust { get; }

        public int RoundNumber { get; private set; }

        public int PlayedRounds { get; private set; }

        public int Draws { get; private set; }

        public bool IsRoundActive { get; private set; }

        public bool IsMatchOver => MatchWinner.HasValue;

        public PlayerId? MatchWinner { get; private set; }

        public PlayerId? LastRoundWinner { get; private set; }

        public bool AnyoneDefeated => IsDefeated(PlayerId.Human) || IsDefeated(PlayerId.Girl);

        public int GetHealth(PlayerId player)
        {
            return health[player];
        }

        public int GetWins(PlayerId player)
        {
            return wins[player];
        }

        public int GetMistakes(PlayerId player)
        {
            return mistakes[player];
        }

        public bool IsDefeated(PlayerId player)
        {
            return config.Toggles.Health && health[player] <= 0;
        }

        public void StartRound()
        {
            if (IsMatchOver)
            {
                throw new InvalidOperationException("Match is already over");
            }
            if (IsRoundActive)
            {
                throw new InvalidOperationException("Round is already active");
            }
            health[PlayerId.Human] = config.StartHealth;
            health[PlayerId.Girl] = config.StartHealth;
            mistakes[PlayerId.Human] = 0;
            mistakes[PlayerId.Girl] = 0;
            IsRoundActive = true;
        }

        public HealthChange Damage(PlayerId player, int amount, HealthChangeReason reason)
        {
            int old = health[player];
            if (amount > 0)
            {
                mistakes[player]++;
            }
            if (!config.Toggles.Health)
            {
                return new HealthChange(player, old, old, reason);
            }
            health[player] = Math.Max(0, old - Math.Max(0, amount));
            return new HealthChange(player, old, health[player], reason);
        }

        public HealthChange Heal(PlayerId player, int amount, HealthChangeReason reason)
        {
            int old = health[player];
            if (!config.Toggles.Health)
            {
                return new HealthChange(player, old, old, reason);
            }
            health[player] = Math.Min(config.StartHealth, old + Math.Max(0, amount));
            return new HealthChange(player, old, health[player], reason);
        }

        public PlayerId? DetermineRoundWinner()
        {
            if (!config.Toggles.Health)
            {
                int humanMistakes = mistakes[PlayerId.Human];
                int girlMistakes = mistakes[PlayerId.Girl];
                if (humanMistakes == girlMistakes)
                {
                    return null;
                }
                return humanMistakes < girlMistakes ? PlayerId.Human : PlayerId.Girl;
            }
            int human = health[PlayerId.Human];
            int girl = health[PlayerId.Girl];
            if (human == girl)
            {
                return null;
            }
            return human > girl ? PlayerId.Human : PlayerId.Girl;
        }

        public PlayerId? EndRound()
        {
            if (!IsRoundActive)
            {
                throw new InvalidOperationException("Round is not active");
            }
            IsRoundActive = false;
            PlayerId? winner = DetermineRoundWinner();
            LastRoundWinner = winner;
            if (!winner.HasValue)
            {
                Draws++;
                return null;
            }
            wins[winner.Value]++;
            PlayedRounds++;
            if (wins[winner.Value] >= config.RoundsToWin)
            {
                MatchWinner = winner;
            }
            else if (PlayedRounds >= config.MaxRounds && wins[PlayerId.Human] != wins[PlayerId.Girl])
            {
                MatchWinner = wins[PlayerId.Human] > wins[PlayerId.Girl] ? PlayerId.Human : PlayerId.Girl;
            }
            else
            {
                RoundNumber++;
            }
            return winner;
        }
    }
}
