using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    [CreateAssetMenu(fileName = "ИсторияИгрока", menuName = "Верю-Не верю/История игрока")]
    public sealed class StoryFragments : ScriptableObject
    {
        [Tooltip("JSON-исходник: {\"items\":[{\"ru\":\"...\",\"en\":\"...\"}]}. Пункт меню «Заполнить из JSON» перезаписывает список.")]
        [SerializeField] private TextAsset sourceJson;
        [Tooltip("Эпилог по абзацам: после финала экран темнеет и абзацы появляются по одному. Открытые абзацы видны в меню «Воспоминания».")]
        [SerializeField] private List<LocalizedText> fragments = new List<LocalizedText>();

        public const string Group = "fragment";

        public int Count => fragments != null ? fragments.Count : 0;

        public TextAsset SourceJson => sourceJson;

        private void OnValidate()
        {
            AssetProblems.Report(this, CollectProblems());
        }

        public string ToJson()
        {
            return JsonItems<LocalizedText>.ToJson(fragments);
        }

        public string Get(int index, Language language)
        {
            if (index < 0 || index >= Count)
            {
                return string.Empty;
            }
            return fragments[index].Get(language, this, Group + " " + index);
        }

        public int FillFromJson(string json)
        {
            fragments = JsonItems<LocalizedText>.Parse(json, this);
            AssetProblems.MarkDirty(this);
            return fragments.Count;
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
            if (Count < 1)
            {
                issues.Add(new TextIssue(Group, -1, TextIssueKind.Structure, "needs at least 1 fragment"));
            }
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < Count; i++)
            {
                LocalizedChecks.Check(issues, Group, i, fragments[i], -1);
                if (!string.IsNullOrWhiteSpace(fragments[i].Ru) && !seen.Add(fragments[i].Ru.Trim()))
                {
                    issues.Add(new TextIssue(Group, i, TextIssueKind.Duplicate, "is a duplicate"));
                }
            }
            return issues;
        }

        public List<string> CollectProblems()
        {
            return LocalizedChecks.ToStrings(CollectIssues());
        }
    }
}
