using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public enum DecisionFactor
    {
        Base,
        CardCounting,
        PlayerHistory,
        Mood,
        ClaimSize,
        Trust,
        SignalCardCount,
        SignalDecisionTime,
        SignalSelectionChanges,
        SignalRepeatedKind,
        StreakLimit
    }

    public static class DecisionFactors
    {
        public static DecisionFactor FromSignal(SignalKind kind)
        {
            switch (kind)
            {
                case SignalKind.CardCount: return DecisionFactor.SignalCardCount;
                case SignalKind.DecisionTime: return DecisionFactor.SignalDecisionTime;
                case SignalKind.SelectionChanges: return DecisionFactor.SignalSelectionChanges;
                default: return DecisionFactor.SignalRepeatedKind;
            }
        }

        public static bool TryGetSignal(DecisionFactor factor, out SignalKind kind)
        {
            switch (factor)
            {
                case DecisionFactor.SignalCardCount: kind = SignalKind.CardCount; return true;
                case DecisionFactor.SignalDecisionTime: kind = SignalKind.DecisionTime; return true;
                case DecisionFactor.SignalSelectionChanges: kind = SignalKind.SelectionChanges; return true;
                case DecisionFactor.SignalRepeatedKind: kind = SignalKind.RepeatedKind; return true;
                default: kind = SignalKind.CardCount; return false;
            }
        }
    }

    public readonly struct FactorShift
    {
        public FactorShift(DecisionFactor factor, double shift)
        {
            Factor = factor;
            Shift = shift;
        }

        public DecisionFactor Factor { get; }
        public double Shift { get; }
    }

    public sealed class BelieveBreakdown
    {
        private readonly List<FactorShift> factors = new List<FactorShift>();

        public BelieveBreakdown(double baseChance)
        {
            BaseChance = baseChance;
            Chance = baseChance;
        }

        public double BaseChance { get; }

        public double Chance { get; private set; }

        public IReadOnlyList<FactorShift> Factors => factors;

        public FactorShift Dominant
        {
            get
            {
                FactorShift best = new FactorShift(DecisionFactor.Base, 0d);
                for (int i = 0; i < factors.Count; i++)
                {
                    if (Math.Abs(factors[i].Shift) > Math.Abs(best.Shift))
                    {
                        best = factors[i];
                    }
                }
                return best;
            }
        }

        public double Apply(DecisionFactor factor, double next)
        {
            double shift = next - Chance;
            Chance = next;
            if (shift == 0d)
            {
                return next;
            }
            for (int i = 0; i < factors.Count; i++)
            {
                if (factors[i].Factor == factor)
                {
                    factors[i] = new FactorShift(factor, factors[i].Shift + shift);
                    return next;
                }
            }
            factors.Add(new FactorShift(factor, shift));
            return next;
        }

        public double ShiftOf(DecisionFactor factor)
        {
            for (int i = 0; i < factors.Count; i++)
            {
                if (factors[i].Factor == factor)
                {
                    return factors[i].Shift;
                }
            }
            return 0d;
        }
    }

    public sealed class GirlDecision
    {
        public GirlDecision(Verdict verdict, BelieveBreakdown breakdown, bool wasStreakFlipped, SignalKind? noticedSignal)
        {
            Verdict = verdict;
            Breakdown = breakdown ?? throw new ArgumentNullException(nameof(breakdown));
            WasStreakFlipped = wasStreakFlipped;
            NoticedSignal = noticedSignal;
        }

        public Verdict Verdict { get; }
        public BelieveBreakdown Breakdown { get; }
        public bool WasStreakFlipped { get; }
        public SignalKind? NoticedSignal { get; }
        public DecisionFactor Reason => WasStreakFlipped ? DecisionFactor.StreakLimit : Breakdown.Dominant.Factor;
    }
}
