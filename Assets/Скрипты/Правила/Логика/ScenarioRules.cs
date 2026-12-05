using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public static class ScenarioStage
    {
        public static bool IsLateGame(int playerWins, int roundsToWin)
        {
            return roundsToWin > 0 && playerWins >= roundsToWin - 1;
        }

        public static bool IsPersonalUnlocked(int roundNumber, int fromRound)
        {
            return roundNumber >= Math.Max(1, fromRound);
        }
    }

    public static class FaceStages
    {
        public static int Pick(IReadOnlyList<int> fromPlayerWins, int playerWins)
        {
            int best = -1;
            int bestThreshold = int.MinValue;
            int count = fromPlayerWins != null ? fromPlayerWins.Count : 0;
            for (int i = 0; i < count; i++)
            {
                int threshold = fromPlayerWins[i];
                if (threshold <= playerWins && threshold >= bestThreshold)
                {
                    best = i;
                    bestThreshold = threshold;
                }
            }
            return best;
        }
    }

    public readonly struct LineRange
    {
        public LineRange(int start, int count)
        {
            Start = start;
            Count = count;
        }

        public int Start { get; }
        public int Count { get; }
    }

    public static class LineGroups
    {
        public static List<LineRange> Group(IReadOnlyList<bool> withNext)
        {
            List<LineRange> result = new List<LineRange>();
            int count = withNext != null ? withNext.Count : 0;
            int start = 0;
            for (int i = 0; i < count; i++)
            {
                if (!withNext[i] || i == count - 1)
                {
                    result.Add(new LineRange(start, i - start + 1));
                    start = i + 1;
                }
            }
            return result;
        }
    }

    public sealed class QuestionDeck
    {
        private readonly bool[] personal;
        private readonly bool[] asked;
        private readonly IRandom random;

        public QuestionDeck(IReadOnlyList<bool> personalFlags, IRandom random)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            int count = personalFlags != null ? personalFlags.Count : 0;
            personal = new bool[count];
            asked = new bool[count];
            for (int i = 0; i < count; i++)
            {
                personal[i] = personalFlags[i];
            }
        }

        public int Count => personal.Length;

        public bool IsPersonal(int index)
        {
            return index >= 0 && index < Count && personal[index];
        }

        public void MarkAsked(int index)
        {
            if (index >= 0 && index < Count)
            {
                asked[index] = true;
            }
        }

        public List<int> Offer(int count, bool isPersonalUnlocked, int maxPersonal)
        {
            List<int> result = new List<int>();
            if (count <= 0 || Count == 0)
            {
                return result;
            }
            List<int> personalLeft = isPersonalUnlocked ? Remaining(true) : new List<int>();
            int personalSlots = Math.Min(personalLeft.Count, Math.Min(count, Math.Max(0, maxPersonal)));
            List<int> ordinary = OrdinaryLeft();
            Shuffle(ordinary);
            for (int i = 0; i < ordinary.Count && result.Count < count - personalSlots; i++)
            {
                result.Add(ordinary[i]);
            }
            for (int i = 0; i < personalLeft.Count && result.Count < count; i++)
            {
                result.Add(personalLeft[i]);
            }
            if (result.Count == 0)
            {
                List<int> locked = Remaining(true);
                for (int i = 0; i < locked.Count && result.Count < count; i++)
                {
                    result.Add(locked[i]);
                }
            }
            return result;
        }

        public int Next(bool isPersonalUnlocked)
        {
            if (Count == 0)
            {
                return -1;
            }
            if (isPersonalUnlocked)
            {
                List<int> personalLeft = Remaining(true);
                if (personalLeft.Count > 0)
                {
                    return personalLeft[0];
                }
            }
            List<int> ordinary = OrdinaryLeft();
            if (ordinary.Count > 0)
            {
                return ordinary[random.Next(ordinary.Count)];
            }
            List<int> rest = Remaining(true);
            return rest.Count > 0 ? rest[0] : -1;
        }

        private List<int> OrdinaryLeft()
        {
            List<int> ordinary = Remaining(false);
            if (ordinary.Count > 0)
            {
                return ordinary;
            }
            for (int i = 0; i < Count; i++)
            {
                if (!personal[i])
                {
                    asked[i] = false;
                }
            }
            return Remaining(false);
        }

        private List<int> Remaining(bool isPersonalOnly)
        {
            List<int> result = new List<int>();
            for (int i = 0; i < Count; i++)
            {
                if (personal[i] == isPersonalOnly && !asked[i])
                {
                    result.Add(i);
                }
            }
            return result;
        }

        private void Shuffle(List<int> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
    }

    public enum RemarkKind
    {
        None,
        Regular,
        Late
    }

    public readonly struct RemarkPick
    {
        public RemarkPick(RemarkKind kind, int index)
        {
            Kind = kind;
            Index = index;
        }

        public RemarkKind Kind { get; }
        public int Index { get; }

        public static RemarkPick None => new RemarkPick(RemarkKind.None, -1);
    }

    public sealed class RemarkSchedule
    {
        private readonly List<int> remaining = new List<int>();
        private readonly int regularCount;
        private readonly int lateCount;
        private readonly double regularChance;
        private readonly int gap;
        private readonly double lateChance;
        private readonly IRandom random;
        private int turnsSinceRemark = int.MaxValue / 2;
        private int lastRegular = -1;

        public RemarkSchedule(int regularCount, int lateCount, double regularChance, int gap, double lateChance, IRandom random)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.regularCount = Math.Max(0, regularCount);
            this.lateCount = Math.Max(0, lateCount);
            this.regularChance = regularChance;
            this.gap = Math.Max(0, gap);
            this.lateChance = lateChance;
        }

        public int NextLate { get; private set; }
        public bool IsLateExhausted => NextLate >= lateCount;

        public RemarkPick AfterTurn(bool isLateGame, bool wasQuestionAsked)
        {
            turnsSinceRemark++;
            if (wasQuestionAsked)
            {
                return RemarkPick.None;
            }
            if (isLateGame && NextLate < lateCount)
            {
                if (!Roll(lateChance))
                {
                    return RemarkPick.None;
                }
                turnsSinceRemark = 0;
                return new RemarkPick(RemarkKind.Late, NextLate++);
            }
            if (regularCount == 0 || turnsSinceRemark <= gap || !Roll(regularChance))
            {
                return RemarkPick.None;
            }
            turnsSinceRemark = 0;
            return new RemarkPick(RemarkKind.Regular, PickRegular());
        }

        private int PickRegular()
        {
            if (remaining.Count == 0)
            {
                for (int i = 0; i < regularCount; i++)
                {
                    if (i != lastRegular || regularCount == 1)
                    {
                        remaining.Add(i);
                    }
                }
            }
            int position = random.Next(remaining.Count);
            int index = remaining[position];
            remaining.RemoveAt(position);
            lastRegular = index;
            return index;
        }

        private bool Roll(double chance)
        {
            if (chance >= 1.0)
            {
                return true;
            }
            return chance > 0.0 && random.NextDouble() < chance;
        }
    }
}
