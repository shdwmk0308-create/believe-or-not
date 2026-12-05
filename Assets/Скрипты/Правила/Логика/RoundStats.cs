using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public enum SummaryFact
    {
        GirlCaughtPlayer,
        PlayerWrongAccusation,
        NoticedSignal,
        MissedTell,
        PlayerCaughtGirl,
        GirlWrongAccusation,
        Quiet
    }

    public readonly struct SummaryLine
    {
        public SummaryLine(SummaryFact fact, int count, SignalKind signal = SignalKind.CardCount, TellKind tell = TellKind.LookAway)
        {
            Fact = fact;
            Count = count;
            Signal = signal;
            Tell = tell;
        }

        public SummaryFact Fact { get; }
        public int Count { get; }
        public SignalKind Signal { get; }
        public TellKind Tell { get; }
    }

    public sealed class RoundStats
    {
        private readonly Dictionary<SignalKind, int> noticed = new Dictionary<SignalKind, int>();
        private readonly Dictionary<TellKind, int> missed = new Dictionary<TellKind, int>();

        public int GirlCaughtPlayer { get; private set; }
        public int PlayerWrongAccusations { get; private set; }
        public int PlayerCaughtGirl { get; private set; }
        public int GirlWrongAccusations { get; private set; }

        public int NoticedCount(SignalKind kind)
        {
            return noticed.TryGetValue(kind, out int count) ? count : 0;
        }

        public int MissedCount(TellKind kind)
        {
            return missed.TryGetValue(kind, out int count) ? count : 0;
        }

        public void RecordPlayerClaim(RoundResult result, GirlDecision decision)
        {
            if (result == null || !result.WasRevealed)
            {
                return;
            }
            if (result.ClaimWasTrue == false)
            {
                GirlCaughtPlayer++;
                if (decision != null && decision.NoticedSignal.HasValue)
                {
                    SignalKind kind = decision.NoticedSignal.Value;
                    noticed[kind] = NoticedCount(kind) + 1;
                }
            }
            else
            {
                GirlWrongAccusations++;
            }
        }

        public void RecordGirlClaim(RoundResult result, bool wasLie, IReadOnlyList<TellDefinition> shownTells, int round)
        {
            if (result == null)
            {
                return;
            }
            if (result.WasRevealed)
            {
                if (result.ClaimWasTrue == false)
                {
                    PlayerCaughtGirl++;
                }
                else
                {
                    PlayerWrongAccusations++;
                }
                return;
            }
            if (!wasLie || shownTells == null)
            {
                return;
            }
            for (int i = 0; i < shownTells.Count; i++)
            {
                if (shownTells[i].IsHonest(round))
                {
                    TellKind kind = shownTells[i].Kind;
                    missed[kind] = MissedCount(kind) + 1;
                }
            }
        }

        public List<SummaryLine> Build(int maxLines = 4)
        {
            List<SummaryLine> lines = new List<SummaryLine>();
            Add(lines, SummaryFact.GirlCaughtPlayer, GirlCaughtPlayer);
            Add(lines, SummaryFact.PlayerWrongAccusation, PlayerWrongAccusations);
            if (TryTop(noticed, out SignalKind signal, out int noticedCount))
            {
                lines.Add(new SummaryLine(SummaryFact.NoticedSignal, noticedCount, signal));
            }
            if (TryTop(missed, out TellKind tell, out int missedCount))
            {
                lines.Add(new SummaryLine(SummaryFact.MissedTell, missedCount, tell: tell));
            }
            Add(lines, SummaryFact.PlayerCaughtGirl, PlayerCaughtGirl);
            Add(lines, SummaryFact.GirlWrongAccusation, GirlWrongAccusations);
            List<SummaryLine> ordered = new List<SummaryLine>(lines);
            ordered.Sort((a, b) => b.Count != a.Count ? b.Count.CompareTo(a.Count) : lines.IndexOf(a).CompareTo(lines.IndexOf(b)));
            if (ordered.Count > Math.Max(1, maxLines))
            {
                ordered.RemoveRange(Math.Max(1, maxLines), ordered.Count - Math.Max(1, maxLines));
            }
            if (ordered.Count == 0)
            {
                ordered.Add(new SummaryLine(SummaryFact.Quiet, 0));
            }
            return ordered;
        }

        private static void Add(List<SummaryLine> lines, SummaryFact fact, int count)
        {
            if (count > 0)
            {
                lines.Add(new SummaryLine(fact, count));
            }
        }

        private static bool TryTop<T>(Dictionary<T, int> counts, out T key, out int count)
        {
            key = default;
            count = 0;
            foreach (KeyValuePair<T, int> pair in counts)
            {
                if (pair.Value > count)
                {
                    key = pair.Key;
                    count = pair.Value;
                }
            }
            return count > 0;
        }
    }
}
