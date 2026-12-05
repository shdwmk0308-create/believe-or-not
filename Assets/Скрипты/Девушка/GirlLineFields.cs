using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public static class GirlLineFields
    {
        [Serializable]
        private sealed class LinesWrapper
        {
            [SerializeField] public LocalizedText[] lines;
        }

        private static readonly Dictionary<GirlSituation, FieldInfo> fields = new Dictionary<GirlSituation, FieldInfo>();

        public static LineSet Get(GirlCharacter character, GirlSituation situation)
        {
            return (LineSet)Field(situation).GetValue(character);
        }

        public static void Set(GirlCharacter character, GirlSituation situation, LineSet value)
        {
            Field(situation).SetValue(character, value);
        }

        public static List<TextIssue> CollectIssues(GirlCharacter character)
        {
            List<TextIssue> issues = new List<TextIssue>();
            for (int situationIndex = 0; situationIndex < GirlCharacter.Situations.Length; situationIndex++)
            {
                GirlSituation situation = GirlCharacter.Situations[situationIndex];
                string group = situation.ToString();
                IReadOnlyList<LocalizedText> lines = Get(character, situation).Lines;
                if (lines.Count < GirlCharacter.MinLinesPerSituation)
                {
                    issues.Add(new TextIssue(group, -1, TextIssueKind.Structure, $"needs at least {GirlCharacter.MinLinesPerSituation} lines, has {lines.Count}"));
                }
                HashSet<string> seen = new HashSet<string>();
                int expected = situation == GirlSituation.GirlClaim ? 1 : -1;
                for (int i = 0; i < lines.Count; i++)
                {
                    LocalizedChecks.Check(issues, group, i, lines[i], expected);
                    if (!string.IsNullOrWhiteSpace(lines[i].Ru) && !seen.Add(lines[i].Ru.Trim()))
                    {
                        issues.Add(new TextIssue(group, i, TextIssueKind.Duplicate, "is a duplicate"));
                    }
                }
            }
            return issues;
        }

        public static string ToJson(GirlCharacter character)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("{\n");
            for (int i = 0; i < GirlCharacter.Situations.Length; i++)
            {
                GirlSituation situation = GirlCharacter.Situations[i];
                IReadOnlyList<LocalizedText> lines = Get(character, situation).Lines;
                builder.Append("  \"").Append(GirlCharacter.Key(situation)).Append("\": [");
                for (int j = 0; j < lines.Count; j++)
                {
                    builder.Append(j == 0 ? "\n    " : ",\n    ").Append(JsonUtility.ToJson(lines[j]));
                }
                builder.Append(lines.Count > 0 ? "\n  ]" : "]");
                builder.Append(i < GirlCharacter.Situations.Length - 1 ? ",\n" : "\n");
            }
            builder.Append("}\n");
            return builder.ToString();
        }

        public static bool FillFromJson(GirlCharacter character, string json, bool shouldFillOnlyEmpty)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                Debug.LogError($"'{character.name}': JSON is empty", character);
                return false;
            }
            bool hasChanged = false;
            foreach (GirlSituation situation in GirlCharacter.Situations)
            {
                if (shouldFillOnlyEmpty && Get(character, situation).Lines.Count > 0)
                {
                    continue;
                }
                if (!TryExtractArray(json, GirlCharacter.Key(situation), out string array))
                {
                    continue;
                }
                LinesWrapper wrapper;
                try
                {
                    wrapper = JsonUtility.FromJson<LinesWrapper>("{\"lines\":" + array + "}");
                }
                catch (ArgumentException exception)
                {
                    Debug.LogError($"'{character.name}': cannot parse '{GirlCharacter.Key(situation)}': {exception.Message}", character);
                    continue;
                }
                Set(character, situation, Get(character, situation).WithLines(wrapper != null ? wrapper.lines : null));
                hasChanged = true;
            }
            return hasChanged;
        }

        private static FieldInfo Field(GirlSituation situation)
        {
            if (!fields.TryGetValue(situation, out FieldInfo field))
            {
                field = typeof(GirlCharacter).GetField(GirlCharacter.Key(situation), BindingFlags.Instance | BindingFlags.NonPublic);
                if (field == null || field.FieldType != typeof(LineSet))
                {
                    throw new InvalidOperationException($"GirlCharacter has no LineSet field '{GirlCharacter.Key(situation)}'");
                }
                fields[situation] = field;
            }
            return field;
        }

        private static bool TryExtractArray(string json, string key, out string array)
        {
            array = null;
            string marker = "\"" + key + "\"";
            int start = json.IndexOf(marker, StringComparison.Ordinal);
            if (start < 0)
            {
                return false;
            }
            int open = json.IndexOf('[', start + marker.Length);
            int close = open < 0 ? -1 : FindArrayEnd(json, open);
            if (close < 0)
            {
                return false;
            }
            array = json.Substring(open, close - open + 1);
            return true;
        }

        private static int FindArrayEnd(string json, int open)
        {
            int depth = 0;
            bool isInString = false;
            for (int i = open; i < json.Length; i++)
            {
                char character = json[i];
                if (isInString)
                {
                    if (character == '\\')
                    {
                        i++;
                    }
                    else if (character == '"')
                    {
                        isInString = false;
                    }
                    continue;
                }
                if (character == '"')
                {
                    isInString = true;
                }
                else if (character == '[')
                {
                    depth++;
                }
                else if (character == ']' && --depth == 0)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
