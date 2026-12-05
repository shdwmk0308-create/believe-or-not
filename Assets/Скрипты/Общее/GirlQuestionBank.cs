using System;
using System.Collections.Generic;
using UnityEngine;

namespace LieGame.Game
{
    [Serializable]
    public sealed class GirlQuestionEntry
    {
        [Tooltip("Вопрос девушки игроку.")]
        [SerializeField] private LocalizedText text;
        [Tooltip("Ровно 3 варианта ответа.")]
        [SerializeField] private LocalizedText[] options = new LocalizedText[OptionCount];
        [Tooltip("Номер верного варианта (0–2). −1 — верного ответа нет: ни лечения, ни урона, ни изменения доверия.")]
        [SerializeField, Range(NoCorrect, OptionCount - 1)] private int correct;
        [Tooltip("Её реакция после ответа. Можно оставить пустой.")]
        [SerializeField] private LocalizedText comment;
        [Tooltip("Как меняется доверие при верном ответе.")]
        [SerializeField, Range(-50, 50)] private int trustOnCorrect = DefaultTrustOnCorrect;
        [Tooltip("Как меняется доверие при неверном ответе.")]
        [SerializeField, Range(-50, 50)] private int trustOnWrong = DefaultTrustOnWrong;
        [Tooltip("Личный вопрос: открывается позже (раунд — в «Сценарий»), личные она задаёт по порядку списка.")]
        [SerializeField] private bool personal;

        public const int OptionCount = 3;
        public const int DefaultTrustOnCorrect = 12;
        public const int DefaultTrustOnWrong = -15;
        public const int NoCorrect = -1;

        public GirlQuestionEntry()
        {
        }

        public GirlQuestionEntry(LocalizedText text, LocalizedText[] options, int correct, LocalizedText comment, int trustOnCorrect = DefaultTrustOnCorrect, int trustOnWrong = DefaultTrustOnWrong, bool personal = false)
        {
            this.text = text;
            this.options = options;
            this.correct = correct;
            this.comment = comment;
            this.trustOnCorrect = trustOnCorrect;
            this.trustOnWrong = trustOnWrong;
            this.personal = personal;
        }

        public LocalizedText Text => text;

        public IReadOnlyList<LocalizedText> Options => options ?? Array.Empty<LocalizedText>();

        public int Correct => correct;

        public LocalizedText Comment => comment;

        public int TrustOnCorrect => trustOnCorrect;

        public int TrustOnWrong => trustOnWrong;

        public bool IsPersonal => personal;

        public bool HasCorrect => correct >= 0;
    }

    [CreateAssetMenu(fileName = "БанкВопросовДевушки", menuName = "Верю-Не верю/Банк вопросов девушки")]
    public sealed class GirlQuestionBank : ScriptableObject
    {
        [Tooltip("JSON-исходник: {\"items\":[{\"text\":{\"ru\":\"...\",\"en\":\"...\"},\"options\":[...3 шт...],\"correct\":0,\"comment\":{...},\"trustOnCorrect\":12,\"trustOnWrong\":-15,\"personal\":false}]}. Пункт меню «Заполнить из JSON» перезаписывает список.")]
        [SerializeField] private TextAsset sourceJson;
        [Tooltip("Вопросы девушки игроку, когда она поймала его на лжи: ровно 3 варианта, Correct — номер верного (0–2) или −1 без верного, Comment — её реакция (можно пустой), Trust On Correct / Wrong — изменение доверия, Personal — личный.")]
        [SerializeField] private List<GirlQuestionEntry> items = new List<GirlQuestionEntry>();

        public const string Group = "item";

        public IReadOnlyList<GirlQuestionEntry> Items => items;

        public int Count => items != null ? items.Count : 0;

        public TextAsset SourceJson => sourceJson;

        private void OnValidate()
        {
            AssetProblems.Report(this, CollectProblems());
        }

        public List<bool> PersonalFlags()
        {
            List<bool> flags = new List<bool>(Count);
            for (int i = 0; i < Count; i++)
            {
                flags.Add(items[i] != null && items[i].IsPersonal);
            }
            return flags;
        }

        public string ToJson()
        {
            return JsonItems<GirlQuestionEntry>.ToJson(items);
        }

        public int FillFromJson(string json)
        {
            items = JsonItems<GirlQuestionEntry>.Parse(json, this);
            AssetProblems.MarkDirty(this);
            return items.Count;
        }

        [ContextMenu("Заполнить из JSON")]
        public void FillFromSource()
        {
            if (sourceJson == null)
            {
                Debug.LogError($"'{name}': source JSON is not assigned", this);
                return;
            }
            FillFromJson(sourceJson.text);
        }

        public List<TextIssue> CollectIssues()
        {
            List<TextIssue> issues = new List<TextIssue>();
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < Count; i++)
            {
                GirlQuestionEntry entry = items[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.Text.Ru))
                {
                    issues.Add(new TextIssue(Group, i, TextIssueKind.Empty, "empty text"));
                    continue;
                }
                if (!seen.Add(entry.Text.Ru.Trim()))
                {
                    issues.Add(new TextIssue(Group, i, TextIssueKind.Duplicate, "duplicate question"));
                }
                AddTranslationIssues(issues, i, entry.Text, "text");
                CollectOptionIssues(issues, i, entry);
                if (!entry.Comment.IsEmpty)
                {
                    if (string.IsNullOrWhiteSpace(entry.Comment.Ru))
                    {
                        issues.Add(new TextIssue(Group, i, TextIssueKind.Empty, "comment ru is empty"));
                    }
                    AddTranslationIssues(issues, i, entry.Comment, "comment");
                }
            }
            return issues;
        }

        public List<string> CollectProblems()
        {
            return LocalizedChecks.ToStrings(CollectIssues());
        }

        private static void CollectOptionIssues(List<TextIssue> issues, int index, GirlQuestionEntry entry)
        {
            if (entry.Options.Count != GirlQuestionEntry.OptionCount)
            {
                issues.Add(new TextIssue(Group, index, TextIssueKind.Structure, $"needs exactly {GirlQuestionEntry.OptionCount} options, has {entry.Options.Count}"));
            }
            HashSet<string> optionSet = new HashSet<string>();
            for (int optionIndex = 0; optionIndex < entry.Options.Count; optionIndex++)
            {
                LocalizedText option = entry.Options[optionIndex];
                if (string.IsNullOrWhiteSpace(option.Ru))
                {
                    issues.Add(new TextIssue(Group, index, TextIssueKind.Empty, $"option {optionIndex} is empty"));
                    continue;
                }
                if (!optionSet.Add(option.Ru.Trim()))
                {
                    issues.Add(new TextIssue(Group, index, TextIssueKind.Duplicate, $"option {optionIndex} is a duplicate"));
                }
                AddTranslationIssues(issues, index, option, $"option {optionIndex}");
            }
            if (entry.Correct < GirlQuestionEntry.NoCorrect || entry.Correct >= Math.Max(1, entry.Options.Count) || entry.Correct >= GirlQuestionEntry.OptionCount)
            {
                issues.Add(new TextIssue(Group, index, TextIssueKind.Structure, $"correct index {entry.Correct} is out of range"));
            }
        }

        private static void AddTranslationIssues(List<TextIssue> issues, int index, LocalizedText text, string field)
        {
            List<TextIssue> found = new List<TextIssue>();
            LocalizedChecks.Check(found, Group, index, text, -1);
            for (int i = 0; i < found.Count; i++)
            {
                if (found[i].Kind != TextIssueKind.Empty || found[i].Message.StartsWith("en"))
                {
                    issues.Add(new TextIssue(Group, index, found[i].Kind, field + " " + found[i].Message));
                }
            }
        }
    }
}
