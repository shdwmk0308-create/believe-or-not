using System;
using System.Collections.Generic;
using UnityEngine;

namespace LieGame.Game
{
    [Serializable]
    public sealed class PlayerQuestionEntry
    {
        [Tooltip("Вопрос игрока девушке.")]
        [SerializeField] private LocalizedText text;
        [Tooltip("Её ответ.")]
        [SerializeField] private LocalizedText answer;
        [Tooltip("Личный вопрос: открывается позже (раунд — в «Сценарий»), личные предлагаются по порядку списка.")]
        [SerializeField] private bool personal;

        public PlayerQuestionEntry()
        {
        }

        public PlayerQuestionEntry(LocalizedText text, LocalizedText answer, bool personal = false)
        {
            this.text = text;
            this.answer = answer;
            this.personal = personal;
        }

        public LocalizedText Text => text;
        public LocalizedText Answer => answer;
        public bool IsPersonal => personal;
    }

    [CreateAssetMenu(fileName = "БанкВопросовИгрока", menuName = "Верю-Не верю/Банк вопросов игрока")]
    public sealed class PlayerQuestionBank : ScriptableObject
    {
        [Tooltip("JSON-исходник: {\"items\":[{\"text\":{\"ru\":\"...\",\"en\":\"...\"},\"answer\":{\"ru\":\"...\",\"en\":\"...\"},\"personal\":false}]}. Пункт меню «Заполнить из JSON» перезаписывает список.")]
        [SerializeField] private TextAsset sourceJson;
        [Tooltip("Вопросы, которые игрок задаёт девушке, когда поймал её на лжи, и её ответы.")]
        [SerializeField] private List<PlayerQuestionEntry> items = new List<PlayerQuestionEntry>();

        public const string Group = "item";

        public IReadOnlyList<PlayerQuestionEntry> Items => items;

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
            return JsonItems<PlayerQuestionEntry>.ToJson(items);
        }

        public int FillFromJson(string json)
        {
            items = JsonItems<PlayerQuestionEntry>.Parse(json, this);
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
                PlayerQuestionEntry entry = items[i];
                if (entry == null)
                {
                    issues.Add(new TextIssue(Group, i, TextIssueKind.Empty, "empty text"));
                    continue;
                }
                if (string.IsNullOrWhiteSpace(entry.Text.Ru))
                {
                    issues.Add(new TextIssue(Group, i, TextIssueKind.Empty, "empty text"));
                }
                else if (!seen.Add(entry.Text.Ru.Trim()))
                {
                    issues.Add(new TextIssue(Group, i, TextIssueKind.Duplicate, "duplicate question"));
                }
                if (string.IsNullOrWhiteSpace(entry.Answer.Ru))
                {
                    issues.Add(new TextIssue(Group, i, TextIssueKind.Empty, "empty answer"));
                }
                CheckTranslation(issues, i, entry.Text, "text");
                CheckTranslation(issues, i, entry.Answer, "answer");
            }
            return issues;
        }

        public List<string> CollectProblems()
        {
            return LocalizedChecks.ToStrings(CollectIssues());
        }

        private static void CheckTranslation(List<TextIssue> issues, int index, LocalizedText text, string field)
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
