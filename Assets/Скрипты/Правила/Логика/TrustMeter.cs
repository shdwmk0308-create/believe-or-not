using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public enum TrustChangeReason
    {
        Drift,
        CaughtLying,
        WrongDisbelief,
        CorrectAnswer,
        WrongAnswer
    }

    public readonly struct TrustChange
    {
        public TrustChange(int oldValue, int newValue, TrustChangeReason reason)
        {
            OldValue = oldValue;
            NewValue = newValue;
            Reason = reason;
        }

        public int OldValue { get; }
        public int NewValue { get; }
        public TrustChangeReason Reason { get; }
        public int Delta => NewValue - OldValue;
    }

    public sealed class TrustConfig
    {
        public static readonly TrustConfig Default = new TrustConfig(TrustMeter.Neutral, -8, 6, 2);

        public TrustConfig(int start, int caughtLying, int wrongDisbelief, int driftPerTurn)
        {
            Start = Math.Min(TrustMeter.Max, Math.Max(TrustMeter.Min, start));
            CaughtLying = caughtLying;
            WrongDisbelief = wrongDisbelief;
            DriftPerTurn = Math.Max(0, driftPerTurn);
        }

        public int Start { get; }
        public int CaughtLying { get; }
        public int WrongDisbelief { get; }
        public int DriftPerTurn { get; }
    }

    public sealed class TrustMeter
    {
        public const int Min = 0;
        public const int Max = 100;
        public const int Neutral = 50;

        private readonly TrustConfig config;

        public TrustMeter(TrustConfig config)
        {
            this.config = config ?? TrustConfig.Default;
            Value = this.config.Start;
        }

        public TrustConfig Config => config;
        public int Value { get; private set; }

        public static double Shift(int trust, double maxShift)
        {
            int clamped = Math.Min(Max, Math.Max(Min, trust));
            return (clamped - Neutral) / (double)Neutral * maxShift;
        }

        public TrustChange Apply(int delta, TrustChangeReason reason)
        {
            int old = Value;
            Value = Math.Min(Max, Math.Max(Min, old + delta));
            return new TrustChange(old, Value, reason);
        }

        public TrustChange DriftTowardStart()
        {
            int old = Value;
            int step = config.DriftPerTurn;
            if (Value > config.Start)
            {
                Value = Math.Max(config.Start, Value - step);
            }
            else if (Value < config.Start)
            {
                Value = Math.Min(config.Start, Value + step);
            }
            return new TrustChange(old, Value, TrustChangeReason.Drift);
        }

        public void AfterTurn(RoundResult result, List<TrustChange> changes)
        {
            TrustChange drift = DriftTowardStart();
            if (drift.Delta != 0)
            {
                changes.Add(drift);
            }
            if (!result.WasRevealed || result.Guesser != PlayerId.Girl)
            {
                return;
            }
            bool wasCaught = result.ClaimWasTrue == false;
            int delta = wasCaught ? config.CaughtLying : config.WrongDisbelief;
            if (delta != 0)
            {
                changes.Add(Apply(delta, wasCaught ? TrustChangeReason.CaughtLying : TrustChangeReason.WrongDisbelief));
            }
        }

        public void Reset()
        {
            Value = config.Start;
        }
    }
}
