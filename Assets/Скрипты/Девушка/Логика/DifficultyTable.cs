using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public sealed class SignalWeights
    {
        public static readonly SignalWeights None = new SignalWeights(0d, 0d, 0d, 0d);

        public SignalWeights(double cardCount, double decisionTime, double selectionChanges, double repeatedKind)
        {
            CardCount = Clamp01(cardCount);
            DecisionTime = Clamp01(decisionTime);
            SelectionChanges = Clamp01(selectionChanges);
            RepeatedKind = Clamp01(repeatedKind);
        }

        public double CardCount { get; }
        public double DecisionTime { get; }
        public double SelectionChanges { get; }
        public double RepeatedKind { get; }

        public double Get(SignalKind kind)
        {
            switch (kind)
            {
                case SignalKind.CardCount: return CardCount;
                case SignalKind.DecisionTime: return DecisionTime;
                case SignalKind.SelectionChanges: return SelectionChanges;
                case SignalKind.RepeatedKind: return RepeatedKind;
                default: return 0d;
            }
        }

        internal static double Clamp01(double value)
        {
            if (double.IsNaN(value))
            {
                return 0d;
            }
            return Math.Min(1d, Math.Max(0d, value));
        }
    }

    public sealed class DifficultyProfile
    {
        public static readonly DifficultyProfile Default = new DifficultyProfile(1d, 1d, 3, 0.4d, 0.8d);

        public DifficultyProfile(double cardCountingWeight, double playerProfileWeight, int maxSameDecisionStreak, double lieChance, double multiCardDistrustMultiplier, SignalWeights signals = null)
        {
            CardCountingWeight = SignalWeights.Clamp01(cardCountingWeight);
            PlayerProfileWeight = SignalWeights.Clamp01(playerProfileWeight);
            MaxSameDecisionStreak = Math.Max(0, maxSameDecisionStreak);
            LieChance = SignalWeights.Clamp01(lieChance);
            MultiCardDistrustMultiplier = SignalWeights.Clamp01(multiCardDistrustMultiplier);
            Signals = signals ?? SignalWeights.None;
        }

        public double CardCountingWeight { get; }
        public double PlayerProfileWeight { get; }
        public int MaxSameDecisionStreak { get; }
        public double LieChance { get; }
        public double MultiCardDistrustMultiplier { get; }
        public SignalWeights Signals { get; }
    }

    public sealed class DifficultyTable
    {
        private readonly List<DifficultyProfile> rounds = new List<DifficultyProfile>();

        public DifficultyTable(IEnumerable<DifficultyProfile> rounds)
        {
            if (rounds == null)
            {
                return;
            }
            foreach (DifficultyProfile profile in rounds)
            {
                if (profile != null)
                {
                    this.rounds.Add(profile);
                }
            }
        }

        public DifficultyTable(params DifficultyProfile[] rounds) : this((IEnumerable<DifficultyProfile>)rounds)
        {
        }

        public int Count => rounds.Count;

        public DifficultyProfile Get(int roundNumber)
        {
            if (rounds.Count == 0)
            {
                return DifficultyProfile.Default;
            }
            int index = Math.Min(rounds.Count - 1, Math.Max(0, roundNumber - 1));
            return rounds[index];
        }
    }
}
