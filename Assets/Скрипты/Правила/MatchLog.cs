using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    [Serializable]
    public sealed class TurnLogEntry
    {
        public string time;
        public int round;
        public int turn;
        public string claimant;
        public string[] cards;
        public string claimKind;
        public int claimCount;
        public bool claimTrue;
        public string verdict;
        public bool revealed;
        public float girlBelieveChance = -1f;
        public string girlReason = string.Empty;
        public string[] girlFactors = Array.Empty<string>();
        public string[] tells = Array.Empty<string>();
        public float decisionSeconds = -1f;
        public int selectionChanges = -1;
        public bool repeatedKind;
        public int humanDamage;
        public int girlDamage;
        public int humanHealth;
        public int girlHealth;
        public int trust;
    }

    public sealed class MatchLog
    {
        public const string FolderName = "MatchLogs";

        private readonly string path;

        private MatchLog(string path)
        {
            this.path = path;
        }

        public static string Folder => Path.Combine(Application.persistentDataPath, FolderName);

        public static MatchLog Open()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return null;
#else
            try
            {
                Directory.CreateDirectory(Folder);
                string file = Path.Combine(Folder, "match_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".jsonl");
                File.WriteAllText(file, string.Empty);
                Debug.Log("Match log: " + file);
                return new MatchLog(file);
            }
            catch (IOException exception)
            {
                Debug.LogWarning("Match log is disabled: " + exception.Message);
                return null;
            }
            catch (UnauthorizedAccessException exception)
            {
                Debug.LogWarning("Match log is disabled: " + exception.Message);
                return null;
            }
#endif
        }

        public static TurnLogEntry Describe(GameRules rules, RoundResult result, bool wasLie, GirlDecision decision, PlayerSignals signals, IReadOnlyList<TellDefinition> tells, int humanDamage, int girlDamage)
        {
            TurnLogEntry entry = new TurnLogEntry
            {
                time = DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture),
                round = rules.Match.RoundNumber,
                turn = rules.TurnNumber - 1,
                claimant = result.Claimant.ToString(),
                cards = Names(result.Cards),
                claimKind = result.ClaimedKind.ToString(),
                claimCount = result.Count,
                claimTrue = !wasLie,
                verdict = result.Verdict.ToString(),
                revealed = result.WasRevealed,
                humanDamage = humanDamage,
                girlDamage = girlDamage,
                humanHealth = rules.GetHealth(PlayerId.Human),
                girlHealth = rules.GetHealth(PlayerId.Girl),
                trust = rules.Match.Trust.Value
            };
            AddDecision(entry, decision);
            AddTells(entry, tells);
            AddSignals(entry, signals);
            return entry;
        }

        public void Write(TurnLogEntry entry)
        {
            try
            {
                File.AppendAllText(path, JsonUtility.ToJson(entry) + "\n");
            }
            catch (IOException exception)
            {
                Debug.LogWarning("Match log write failed: " + exception.Message);
            }
        }

        private static string[] Names(IReadOnlyList<CardKind> cards)
        {
            string[] names = new string[cards.Count];
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = cards[i].ToString();
            }
            return names;
        }

        private static void AddDecision(TurnLogEntry entry, GirlDecision decision)
        {
            if (decision == null)
            {
                return;
            }
            entry.girlBelieveChance = (float)decision.Breakdown.Chance;
            entry.girlReason = decision.Reason.ToString();
            List<string> factors = new List<string>();
            foreach (FactorShift factor in decision.Breakdown.Factors)
            {
                factors.Add(factor.Factor + " " + factor.Shift.ToString("+0.000;-0.000", CultureInfo.InvariantCulture));
            }
            entry.girlFactors = factors.ToArray();
        }

        private static void AddTells(TurnLogEntry entry, IReadOnlyList<TellDefinition> tells)
        {
            if (tells == null)
            {
                return;
            }
            string[] ids = new string[tells.Count];
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = tells[i].Id;
            }
            entry.tells = ids;
        }

        private static void AddSignals(TurnLogEntry entry, PlayerSignals signals)
        {
            if (signals == null)
            {
                return;
            }
            entry.decisionSeconds = (float)signals.DecisionSeconds;
            entry.selectionChanges = signals.SelectionChanges;
            entry.repeatedKind = signals.RepeatsRecentKind;
        }
    }
}
