using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public enum TellKind
    {
        LookAway,
        TouchRibbon,
        PauseBeforeLine,
        RapidBlink,
        FastLine,
        SlightSmile
    }

    public sealed class TellDefinition
    {
        private readonly double[] lieChances;
        private readonly double[] truthChances;

        public TellDefinition(string id, TellKind kind, IReadOnlyList<double> lieChances, IReadOnlyList<double> truthChances)
        {
            Id = id ?? string.Empty;
            Kind = kind;
            this.lieChances = Copy(lieChances);
            this.truthChances = Copy(truthChances);
        }

        public string Id { get; }
        public TellKind Kind { get; }

        public double Chance(int round, bool isLie)
        {
            double[] source = isLie ? lieChances : truthChances;
            if (source.Length == 0)
            {
                return 0d;
            }
            int index = Math.Min(source.Length - 1, Math.Max(0, round - 1));
            return source[index];
        }

        public bool IsHonest(int round)
        {
            return Chance(round, true) > Chance(round, false);
        }

        private static double[] Copy(IReadOnlyList<double> values)
        {
            if (values == null)
            {
                return Array.Empty<double>();
            }
            double[] copy = new double[values.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                copy[i] = SignalWeights.Clamp01(values[i]);
            }
            return copy;
        }
    }

    public sealed class TellSchedule
    {
        private readonly List<TellDefinition> tells = new List<TellDefinition>();

        public TellSchedule(IEnumerable<TellDefinition> tells)
        {
            if (tells == null)
            {
                return;
            }
            foreach (TellDefinition tell in tells)
            {
                if (tell != null)
                {
                    this.tells.Add(tell);
                }
            }
        }

        public IReadOnlyList<TellDefinition> Tells => tells;

        public List<TellDefinition> Roll(int round, bool isLie, IRandom random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            List<TellDefinition> shown = new List<TellDefinition>();
            for (int i = 0; i < tells.Count; i++)
            {
                double chance = tells[i].Chance(round, isLie);
                if (chance > 0d && random.NextDouble() < chance)
                {
                    shown.Add(tells[i]);
                }
            }
            return shown;
        }
    }
}
