using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public enum GirlExpression
    {
        Neutral,
        Smile,
        Sly,
        Surprised,
        Sad
    }

    public enum GirlSituation
    {
        GameStart,
        Believes,
        Disbelieves,
        CaughtLying,
        GuessedRight,
        GuessedWrong,
        ClaimThreeCards,
        ClaimFourCards,
        TookDamage,
        DealtDamage,
        RoundWon,
        RoundLost,
        MatchWon,
        MatchLost,
        CorrectAnswer,
        WrongAnswer,
        GirlClaim,
        RoundTwoStart,
        RoundThreeStart,
        TrustUp,
        TrustDown,
        NoticedCardCount,
        NoticedDecisionTime,
        NoticedSelectionChanges,
        NoticedRepeatedKind
    }

    public static class GirlSituations
    {
        public static GirlSituation Noticed(SignalKind kind)
        {
            switch (kind)
            {
                case SignalKind.CardCount: return GirlSituation.NoticedCardCount;
                case SignalKind.DecisionTime: return GirlSituation.NoticedDecisionTime;
                case SignalKind.SelectionChanges: return GirlSituation.NoticedSelectionChanges;
                default: return GirlSituation.NoticedRepeatedKind;
            }
        }
    }

    public sealed class GirlBrainSettings
    {
        private readonly Dictionary<CardKind, double> cardWeights = new Dictionary<CardKind, double>();
        private double[] cardCountWeights = Array.Empty<double>();

        public double BelieveChance { get; set; }
        public double EmptyKindBelieveChance { get; set; }
        public double ImpossibleBelieveChance { get; set; }
        public double KindCountMaxShift { get; set; }
        public int ProfileWindow { get; set; }
        public double ProfileMaxShift { get; set; }
        public double CautionShift { get; set; }
        public double ConfidenceShift { get; set; }
        public int MoodDuration { get; set; }
        public double MaxTrustShift { get; set; }
        public double SignalMaxShift { get; set; } = 0.3d;
        public double NotableSignalShift { get; set; } = 0.12d;
        public bool IsReadingSignals { get; set; } = true;
        public DifficultyTable Difficulty { get; set; } = new DifficultyTable();

        public IReadOnlyList<double> CardCountWeights
        {
            get => cardCountWeights;
            set
            {
                if (value == null)
                {
                    cardCountWeights = Array.Empty<double>();
                    return;
                }
                cardCountWeights = new double[value.Count];
                for (int i = 0; i < value.Count; i++)
                {
                    cardCountWeights[i] = Math.Max(0d, value[i]);
                }
            }
        }

        public void SetCardWeight(CardKind kind, double weight)
        {
            cardWeights[kind] = Math.Max(0d, weight);
        }

        public double GetCardWeight(CardKind kind)
        {
            return cardWeights.TryGetValue(kind, out double weight) ? weight : 1d;
        }
    }

    public sealed class GirlBrain
    {
        private readonly GirlBrainSettings settings;
        private readonly GirlPlayChooser chooser;
        private readonly PlayerReadModel readModel = new PlayerReadModel();
        private readonly Queue<bool> playerHonesty = new Queue<bool>();
        private double moodShift;
        private int moodTurnsLeft;
        private Verdict? lastVerdict;
        private int streak;

        public GirlBrain(GirlBrainSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            chooser = new GirlPlayChooser(settings);
        }

        public GirlBrainSettings Settings => settings;

        public PlayerReadModel ReadModel => readModel;

        public GirlDecision LastDecision { get; private set; }

        public double CurrentMoodShift => moodTurnsLeft > 0 && settings.MoodDuration > 0 ? moodShift * moodTurnsLeft / settings.MoodDuration : 0d;

        public double CurrentProfileShift
        {
            get
            {
                if (playerHonesty.Count == 0)
                {
                    return 0d;
                }
                int lies = 0;
                foreach (bool wasHonest in playerHonesty)
                {
                    if (!wasHonest)
                    {
                        lies++;
                    }
                }
                double lieRate = (double)lies / playerHonesty.Count;
                return settings.ProfileMaxShift * (1d - 2d * lieRate);
            }
        }

        public static bool IsImpossible(PublicState state, Claim claim)
        {
            return claim.Count > state.UnknownTrueCards(claim.Kind);
        }

        public static bool NeedsChameleon(PublicState state, Claim claim)
        {
            return claim.Count > state.UnknownCopies(claim.Kind);
        }

        public DifficultyProfile GetProfile(PublicState state)
        {
            DifficultyTable table = settings.Difficulty;
            return table != null ? table.Get(state != null ? state.MatchRound : 1) : DifficultyProfile.Default;
        }

        public double EvaluateBelieveChance(PublicState state, Claim claim, PlayerSignals signals = null)
        {
            return Evaluate(state, claim, signals).Chance;
        }

        public BelieveBreakdown Evaluate(PublicState state, Claim claim, PlayerSignals signals = null)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }
            DifficultyProfile profile = GetProfile(state);
            double counting = profile.CardCountingWeight;
            BelieveBreakdown breakdown = new BelieveBreakdown(settings.BelieveChance);
            double chance = breakdown.Chance;
            chance = breakdown.Apply(DecisionFactor.CardCounting, chance + counting * KindShift(state, claim.Kind));
            chance = breakdown.Apply(DecisionFactor.PlayerHistory, chance + profile.PlayerProfileWeight * CurrentProfileShift);
            chance = breakdown.Apply(DecisionFactor.Mood, chance + CurrentMoodShift);
            int extra = Math.Max(0, claim.Count - 1);
            chance = breakdown.Apply(DecisionFactor.ClaimSize, chance * Math.Pow(profile.MultiCardDistrustMultiplier, extra));
            chance = ApplySignals(breakdown, chance, profile, signals);
            chance = breakdown.Apply(DecisionFactor.Trust, Clamp01(chance + TrustMeter.Shift(state.Trust, settings.MaxTrustShift)));
            chance = ApplyImpossibleClaim(breakdown, chance, state, claim, counting);
            breakdown.Apply(DecisionFactor.Trust, Clamp01(chance));
            return breakdown;
        }

        public Verdict DecideBelieve(PublicState state, Claim claim, PlayerSignals signals, IRandom random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            DifficultyProfile profile = GetProfile(state);
            BelieveBreakdown breakdown = Evaluate(state, claim, signals);
            Verdict verdict = GirlPlayChooser.Roll(breakdown.Chance, random) ? Verdict.Believe : Verdict.Disbelieve;
            bool wasFlipped = false;
            if (profile.MaxSameDecisionStreak > 0 && lastVerdict == verdict && streak >= profile.MaxSameDecisionStreak)
            {
                Verdict other = verdict == Verdict.Believe ? Verdict.Disbelieve : Verdict.Believe;
                bool contradictsEvidence = other == Verdict.Believe && NeedsChameleon(state, claim);
                if (!contradictsEvidence)
                {
                    verdict = other;
                    wasFlipped = true;
                }
            }
            if (lastVerdict == verdict)
            {
                streak++;
            }
            else
            {
                streak = 1;
                lastVerdict = verdict;
            }
            if (moodTurnsLeft > 0)
            {
                moodTurnsLeft--;
            }
            LastDecision = new GirlDecision(verdict, breakdown, wasFlipped, NoticedSignal(breakdown, verdict, wasFlipped));
            return verdict;
        }

        public void ObserveRound(PublicRound round, PlayerSignals signals = null)
        {
            if (round == null || !round.WasRevealed || !round.ClaimWasTrue.HasValue)
            {
                return;
            }
            bool isClaimTrue = round.ClaimWasTrue.Value;
            if (round.Claimant == PlayerId.Human)
            {
                readModel.Observe(signals, !isClaimTrue);
                playerHonesty.Enqueue(isClaimTrue);
                while (playerHonesty.Count > Math.Max(0, settings.ProfileWindow))
                {
                    playerHonesty.Dequeue();
                }
                SetMood(isClaimTrue ? -settings.CautionShift : settings.ConfidenceShift);
            }
            else if (!isClaimTrue)
            {
                SetMood(-settings.CautionShift);
            }
        }

        public PlayDecision ChoosePlay(PublicState state, IRandom random)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            return chooser.Choose(state, GetProfile(state).LieChance, random);
        }

        private double ApplySignals(BelieveBreakdown breakdown, double chance, DifficultyProfile profile, PlayerSignals signals)
        {
            if (!settings.IsReadingSignals || signals == null)
            {
                return chance;
            }
            foreach (SignalKind kind in PlayerSignals.Kinds)
            {
                double weight = profile.Signals.Get(kind);
                if (weight <= 0d)
                {
                    continue;
                }
                SignalReading reading = readModel.Read(kind, signals);
                chance = breakdown.Apply(DecisionFactors.FromSignal(kind), chance - weight * reading.Evidence * settings.SignalMaxShift);
            }
            return chance;
        }

        private double ApplyImpossibleClaim(BelieveBreakdown breakdown, double chance, PublicState state, Claim claim, double counting)
        {
            if (IsImpossible(state, claim))
            {
                return breakdown.Apply(DecisionFactor.CardCounting, Lerp(chance, Clamp01(settings.ImpossibleBelieveChance), counting));
            }
            if (NeedsChameleon(state, claim))
            {
                int needed = claim.Count - state.UnknownCopies(claim.Kind);
                double share = Math.Min(1d, (double)needed / Math.Max(1, state.UnknownChameleons));
                return breakdown.Apply(DecisionFactor.CardCounting, Lerp(chance, Clamp01(settings.EmptyKindBelieveChance), counting * share));
            }
            return chance;
        }

        private SignalKind? NoticedSignal(BelieveBreakdown breakdown, Verdict verdict, bool wasFlipped)
        {
            if (wasFlipped || verdict != Verdict.Disbelieve)
            {
                return null;
            }
            FactorShift dominant = breakdown.Dominant;
            if (dominant.Shift > -settings.NotableSignalShift || !DecisionFactors.TryGetSignal(dominant.Factor, out SignalKind kind))
            {
                return null;
            }
            return kind;
        }

        private void SetMood(double shift)
        {
            moodShift = shift;
            moodTurnsLeft = Math.Max(0, settings.MoodDuration);
        }

        private double KindShift(PublicState state, CardKind kind)
        {
            int total = state.CopiesPerKind + state.ChameleonCopies;
            if (total <= 0)
            {
                return 0d;
            }
            double ratio = Math.Min(1d, (double)state.UnknownTrueCards(kind) / total);
            return settings.KindCountMaxShift * (2d * ratio - 1d);
        }

        private static double Lerp(double from, double to, double t)
        {
            return from + (to - from) * Clamp01(t);
        }

        private static double Clamp01(double value)
        {
            if (double.IsNaN(value))
            {
                return 0d;
            }
            return Math.Min(1d, Math.Max(0d, value));
        }
    }
}
