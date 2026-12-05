using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    [Serializable]
    public struct LocalizedText
    {
        [SerializeField, TextArea(1, 6)] private string ru;
        [SerializeField, TextArea(1, 6)] private string en;
        [Tooltip("Текст-заготовка, написанный не автором. Снимается сам, когда текст правят.")]
        [SerializeField] private bool isPlaceholder;

        public LocalizedText(string ru, string en, bool isPlaceholder = false)
        {
            this.ru = ru;
            this.en = en;
            this.isPlaceholder = isPlaceholder;
        }

        public string Ru => ru ?? string.Empty;
        public string En => en ?? string.Empty;
        public bool IsEmpty => string.IsNullOrWhiteSpace(ru) && string.IsNullOrWhiteSpace(en);
        public bool IsPlaceholder => isPlaceholder;

        public string this[Language language] => language == Language.English ? En : Ru;

        public string Get(Language language)
        {
            return Languages.Pick(ru, en, language, out _);
        }

        public string Get(Language language, UnityEngine.Object owner, string entry)
        {
            string value = Languages.Pick(ru, en, language, out bool hasFallenBack);
            if (hasFallenBack)
            {
                MissingTranslations.Report(owner, entry, language);
            }
            return value;
        }
    }

    public static class MissingTranslations
    {
        private static readonly HashSet<string> reported = new HashSet<string>();

        public static void Report(UnityEngine.Object owner, string entry, Language language)
        {
            string assetName = owner != null ? owner.name : "?";
            if (!reported.Add(assetName + "|" + entry + "|" + language))
            {
                return;
            }
            Debug.LogWarning($"'{assetName}' -> '{entry}': no {Languages.Code(language)} text, showing the other language", owner);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            reported.Clear();
        }
    }

    public static class LocalizedChecks
    {
        public static void Check(List<TextIssue> issues, string group, int index, LocalizedText text, int expectedPlaceholders)
        {
            bool isRuEmpty = string.IsNullOrWhiteSpace(text.Ru);
            bool isEnEmpty = string.IsNullOrWhiteSpace(text.En);
            if (isRuEmpty)
            {
                issues.Add(new TextIssue(group, index, TextIssueKind.Empty, "ru is empty"));
            }
            if (isEnEmpty)
            {
                issues.Add(new TextIssue(group, index, isRuEmpty ? TextIssueKind.Empty : TextIssueKind.MissingTranslation, "en is empty (no translation)"));
            }
            int ru = TextBank.CountPlaceholders(text.Ru);
            int en = TextBank.CountPlaceholders(text.En);
            if (!isRuEmpty && !isEnEmpty && ru != en)
            {
                issues.Add(new TextIssue(group, index, TextIssueKind.Placeholders, $"placeholders differ: ru {ru}, en {en}"));
            }
            if (expectedPlaceholders >= 0)
            {
                CheckFormat(issues, group, index, text.Ru, "ru", isRuEmpty, expectedPlaceholders);
                CheckFormat(issues, group, index, text.En, "en", isEnEmpty, expectedPlaceholders);
            }
        }

        public static List<string> ToStrings(List<TextIssue> issues)
        {
            List<string> result = new List<string>(issues.Count);
            for (int i = 0; i < issues.Count; i++)
            {
                result.Add(issues[i].ToString());
            }
            return result;
        }

        private static void CheckFormat(List<TextIssue> issues, string group, int index, string value, string code, bool isEmpty, int expected)
        {
            if (isEmpty)
            {
                return;
            }
            if (!TextBank.IsValidFormat(value, expected))
            {
                issues.Add(new TextIssue(group, index, TextIssueKind.Placeholders, $"{code} uses placeholders beyond {{{expected - 1}}}"));
            }
            else if (TextBank.CountPlaceholders(value) < expected)
            {
                issues.Add(new TextIssue(group, index, TextIssueKind.Placeholders, $"{code} expected {expected} placeholder(s)"));
            }
        }
    }

    public enum TextIssueKind
    {
        Empty,
        MissingTranslation,
        Placeholders,
        Duplicate,
        Structure
    }

    public readonly struct TextIssue
    {
        public TextIssue(string group, int index, TextIssueKind kind, string message)
        {
            Group = group ?? string.Empty;
            Index = index;
            Kind = kind;
            Message = message ?? string.Empty;
        }

        public string Group { get; }
        public int Index { get; }
        public TextIssueKind Kind { get; }
        public string Message { get; }

        public override string ToString()
        {
            return Index >= 0 ? $"{Group} {Index}: {Message}" : $"{Group}: {Message}";
        }
    }
}
