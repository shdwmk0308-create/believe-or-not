using System;
using System.Collections;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    [Serializable]
    public struct RevealTimings
    {
        public float RevealInterval;
        public float RevealPause;
        public float DamagePause;
        public float ResultPause;
    }

    public sealed class RevealFlow
    {
        private readonly Queue<HealthChange> pendingHealth = new Queue<HealthChange>();
        private readonly Queue<TrustChange> pendingTrust = new Queue<TrustChange>();
        private readonly GameRules rules;
        private readonly GirlBrain brain;
        private readonly TableController table;
        private readonly GirlController girl;
        private readonly GameHud hud;
        private readonly QuestionFlow questions;
        private readonly MatchLog log;
        private readonly Func<string, object[], Func<string>> uiText;
        private readonly RevealTimings timings;
        private readonly int strongMomentCards;
        private readonly int notableTrustChange;
        private int trustSinceLine;

        public event Action<HealthChange, int> HealthShown;
        public event Action<RoundResult> RevealResolved;
        public event Action<TrustChange> TrustShown;

        public RevealFlow(GameRules rules, GirlBrain brain, TableController table, GirlController girl, GameHud hud, QuestionFlow questions, MatchLog log, Func<string, object[], Func<string>> uiText, RevealTimings timings, int strongMomentCards, int notableTrustChange)
        {
            this.rules = rules;
            this.brain = brain;
            this.table = table;
            this.girl = girl;
            this.hud = hud;
            this.questions = questions;
            this.log = log;
            this.uiText = uiText;
            this.timings = timings;
            this.strongMomentCards = Mathf.Max(1, strongMomentCards);
            this.notableTrustChange = Mathf.Max(1, notableTrustChange);
            rules.OnHealthChanged += pendingHealth.Enqueue;
            rules.OnTrustChanged += pendingTrust.Enqueue;
        }

        public RoundStats Stats { get; private set; } = new RoundStats();

        public int LastClaimCount { get; set; } = 1;

        public void Detach()
        {
            rules.OnHealthChanged -= pendingHealth.Enqueue;
            rules.OnTrustChanged -= pendingTrust.Enqueue;
        }

        public void StartRound()
        {
            Stats = new RoundStats();
            pendingHealth.Clear();
        }

        public IEnumerator Resolve(Verdict verdict, PlayerSignals signals, GirlDecision decision, List<TellDefinition> tells, bool didGirlLie)
        {
            int humanBefore = rules.GetHealth(PlayerId.Human);
            int girlBefore = rules.GetHealth(PlayerId.Girl);
            RoundResult result = rules.Respond(rules.Responder, verdict);
            bool wasLie = result.Claimant == PlayerId.Girl ? didGirlLie : !CardKinds.IsClaimTrue(result.Cards, result.ClaimedKind);
            brain.ObserveRound(result.ToPublic(), signals);
            if (result.Claimant == PlayerId.Human)
            {
                Stats.RecordPlayerClaim(result, decision);
            }
            else
            {
                Stats.RecordGirlClaim(result, didGirlLie, tells, rules.Match.RoundNumber);
            }
            log?.Write(MatchLog.Describe(rules, result, wasLie, decision, signals, tells, humanBefore - rules.GetHealth(PlayerId.Human), girlBefore - rules.GetHealth(PlayerId.Girl)));
            if (!result.WasRevealed)
            {
                ShowTrustChanges();
                yield break;
            }
            yield return table.RevealTable(result.ClaimedKind, timings.RevealInterval, true);
            yield return new WaitForSeconds(timings.RevealPause);
            RevealResolved?.Invoke(result);
            yield return PlayHealthChanges();
            yield return girl.Say(Reaction(result));
            ShowTrustChanges();
            if (!rules.IsRoundOver && rules.PendingQuestion.HasValue)
            {
                yield return rules.PendingQuestion.Value == PlayerId.Human
                    ? questions.PlayerAsks()
                    : questions.GirlAsks((id, amount) => uiText(id, new object[] { amount }), ShowTrustChanges, PlayHealthChanges);
            }
            yield return SayTrustLine();
            yield return new WaitForSeconds(timings.ResultPause);
            yield return table.ConcealTable(timings.RevealInterval);
        }

        private GirlSituation Reaction(RoundResult result)
        {
            bool isStrong = result.Count >= strongMomentCards;
            bool isLie = result.ClaimWasTrue == false;
            if (result.Claimant == PlayerId.Human)
            {
                return isLie ? (isStrong ? GirlSituation.DealtDamage : GirlSituation.GuessedRight) : (isStrong ? GirlSituation.TookDamage : GirlSituation.GuessedWrong);
            }
            return isLie ? (isStrong ? GirlSituation.TookDamage : GirlSituation.CaughtLying) : GirlSituation.DealtDamage;
        }

        private IEnumerator PlayHealthChanges()
        {
            while (pendingHealth.Count > 0)
            {
                HealthChange change = pendingHealth.Dequeue();
                if (change.Reason == HealthChangeReason.RoundStart)
                {
                    continue;
                }
                hud.ShowHealth(change);
                HealthShown?.Invoke(change, LastClaimCount);
                if (change.Delta != 0)
                {
                    yield return new WaitForSeconds(timings.DamagePause);
                }
            }
        }

        private void ShowTrustChanges()
        {
            while (pendingTrust.Count > 0)
            {
                TrustChange change = pendingTrust.Dequeue();
                hud.ShowTrust(change.NewValue);
                if (change.Reason != TrustChangeReason.Drift)
                {
                    trustSinceLine += change.Delta;
                }
                TrustShown?.Invoke(change);
            }
        }

        private Coroutine SayTrustLine()
        {
            if (!rules.Toggles.Trust || Mathf.Abs(trustSinceLine) < notableTrustChange)
            {
                return null;
            }
            GirlSituation situation = trustSinceLine > 0 ? GirlSituation.TrustUp : GirlSituation.TrustDown;
            trustSinceLine = 0;
            return girl.Say(situation);
        }
    }
}
