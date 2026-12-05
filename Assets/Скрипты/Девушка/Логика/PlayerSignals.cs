using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public enum SignalKind
    {
        CardCount,
        DecisionTime,
        SelectionChanges,
        RepeatedKind
    }

    public sealed class PlayerSignals
    {
        public static readonly SignalKind[] Kinds = (SignalKind[])Enum.GetValues(typeof(SignalKind));

        public PlayerSignals(double decisionSeconds, int selectionChanges, int cardCount, bool repeatsRecentKind)
        {
            DecisionSeconds = Math.Max(0d, decisionSeconds);
            SelectionChanges = Math.Max(0, selectionChanges);
            CardCount = Math.Max(0, cardCount);
            RepeatsRecentKind = repeatsRecentKind;
        }

        public double DecisionSeconds { get; }
        public int SelectionChanges { get; }
        public int CardCount { get; }
        public bool RepeatsRecentKind { get; }

        public double Value(SignalKind kind)
        {
            switch (kind)
            {
                case SignalKind.CardCount: return CardCount;
                case SignalKind.DecisionTime: return DecisionSeconds;
                case SignalKind.SelectionChanges: return SelectionChanges;
                case SignalKind.RepeatedKind: return RepeatsRecentKind ? 1d : 0d;
                default: return 0d;
            }
        }
    }

    public sealed class SignalSamples
    {
        private int count;
        private double sum;
        private double sumSquares;

        public int Count => count;
        public double Mean => count > 0 ? sum / count : 0d;
        public double Variance => count > 1 ? Math.Max(0d, (sumSquares - sum * sum / count) / (count - 1)) : 0d;

        public void Add(double value)
        {
            count++;
            sum += value;
            sumSquares += value * value;
        }

        public void Clear()
        {
            count = 0;
            sum = 0d;
            sumSquares = 0d;
        }
    }

    public readonly struct SignalReading
    {
        public SignalReading(SignalKind kind, double evidence, double reliability)
        {
            Kind = kind;
            Evidence = evidence;
            Reliability = reliability;
        }

        public SignalKind Kind { get; }
        public double Evidence { get; }
        public double Reliability { get; }
    }

    public sealed class PlayerReadModel
    {
        private const double MinHalfWidthShare = 0.25d;
        private const double DecisionTimeMinSpread = 0.75d;
        private const double RepeatedKindMinSpread = 0.25d;
        private const double DefaultMinSpread = 0.5d;
        private const double Shrink = 2d;

        private readonly Dictionary<SignalKind, SignalSamples> lies = new Dictionary<SignalKind, SignalSamples>();
        private readonly Dictionary<SignalKind, SignalSamples> truths = new Dictionary<SignalKind, SignalSamples>();

        public PlayerReadModel()
        {
            foreach (SignalKind kind in PlayerSignals.Kinds)
            {
                lies[kind] = new SignalSamples();
                truths[kind] = new SignalSamples();
            }
        }

        public int LieSamples => lies[SignalKind.CardCount].Count;
        public int TruthSamples => truths[SignalKind.CardCount].Count;
        public int TotalSamples => LieSamples + TruthSamples;

        public SignalSamples Lies(SignalKind kind)
        {
            return lies[kind];
        }

        public SignalSamples Truths(SignalKind kind)
        {
            return truths[kind];
        }

        public void Observe(PlayerSignals signals, bool wasLie)
        {
            if (signals == null)
            {
                return;
            }
            Dictionary<SignalKind, SignalSamples> target = wasLie ? lies : truths;
            foreach (SignalKind kind in PlayerSignals.Kinds)
            {
                target[kind].Add(signals.Value(kind));
            }
        }

        public void Clear()
        {
            foreach (SignalKind kind in PlayerSignals.Kinds)
            {
                lies[kind].Clear();
                truths[kind].Clear();
            }
        }

        public SignalReading Read(SignalKind kind, PlayerSignals signals)
        {
            SignalSamples lie = lies[kind];
            SignalSamples truth = truths[kind];
            if (signals == null || lie.Count == 0 || truth.Count == 0)
            {
                return new SignalReading(kind, 0d, 0d);
            }
            double difference = lie.Mean - truth.Mean;
            double pooled = Math.Sqrt((lie.Variance * Math.Max(0, lie.Count - 1) + truth.Variance * Math.Max(0, truth.Count - 1)) / Math.Max(1, lie.Count + truth.Count - 2));
            double spread = Math.Max(pooled, MinSpread(kind));
            double separation = Math.Abs(difference) / spread;
            int samples = Math.Min(lie.Count, truth.Count);
            double reliability = Math.Min(1d, separation / 2d) * samples / (samples + Shrink);
            if (reliability <= 0d)
            {
                return new SignalReading(kind, 0d, 0d);
            }
            double middle = (lie.Mean + truth.Mean) * 0.5d;
            double half = Math.Max(Math.Abs(difference) * 0.5d, spread * MinHalfWidthShare);
            double position = (signals.Value(kind) - middle) / half * Math.Sign(difference);
            double evidence = Math.Max(-1d, Math.Min(1d, position)) * reliability;
            return new SignalReading(kind, evidence, reliability);
        }

        public static double MinSpread(SignalKind kind)
        {
            switch (kind)
            {
                case SignalKind.DecisionTime: return DecisionTimeMinSpread;
                case SignalKind.RepeatedKind: return RepeatedKindMinSpread;
                default: return DefaultMinSpread;
            }
        }
    }
}
