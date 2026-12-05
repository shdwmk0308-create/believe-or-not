using System;
using LieGame.Core;
using LieGame.Game;
using UnityEditor;

namespace LieGame.EditorTools
{
    public static class DialogueSearch
    {
        public static int Draw(DialogueFields fields, string[] tabNames, SerializedObject character, SerializedObject players, SerializedObject girls, SerializedObject story, SerializedObject texts, SerializedObject scenario, string query)
        {
            int found = 0;
            found += SearchCharacter(fields, tabNames[0], character, query);
            found += SearchPlayerQuestions(fields, tabNames[1], players, query);
            found += SearchGirlQuestions(fields, tabNames[2], girls, query);
            SerializedProperty fragments = story.FindProperty("fragments");
            for (int i = 0; i < fragments.arraySize; i++)
            {
                found += fields.SearchItem(tabNames[3] + " #" + i, fragments.GetArrayElementAtIndex(i), query);
            }
            found += SearchTexts(fields, tabNames[4], texts, query);
            found += SearchScenario(fields, tabNames[5], scenario, query);
            return found;
        }

        private static int SearchCharacter(DialogueFields fields, string tabName, SerializedObject character, string query)
        {
            int found = 0;
            foreach (GirlSituation situation in GirlCharacter.Situations)
            {
                SerializedProperty lines = character.FindProperty(GirlCharacter.Key(situation) + ".lines");
                for (int i = 0; lines != null && i < lines.arraySize; i++)
                {
                    found += fields.SearchItem(tabName + " → " + situation + " #" + i, lines.GetArrayElementAtIndex(i), query);
                }
            }
            return found;
        }

        private static int SearchPlayerQuestions(DialogueFields fields, string tabName, SerializedObject players, string query)
        {
            int found = 0;
            SerializedProperty playerItems = players.FindProperty("items");
            for (int i = 0; i < playerItems.arraySize; i++)
            {
                SerializedProperty item = playerItems.GetArrayElementAtIndex(i);
                found += fields.SearchItem($"{tabName} #{i} text", item.FindPropertyRelative("text"), query);
                found += fields.SearchItem($"{tabName} #{i} answer", item.FindPropertyRelative("answer"), query);
            }
            return found;
        }

        private static int SearchGirlQuestions(DialogueFields fields, string tabName, SerializedObject girls, string query)
        {
            int found = 0;
            SerializedProperty girlItems = girls.FindProperty("items");
            for (int i = 0; i < girlItems.arraySize; i++)
            {
                SerializedProperty item = girlItems.GetArrayElementAtIndex(i);
                found += fields.SearchItem($"{tabName} #{i} text", item.FindPropertyRelative("text"), query);
                SerializedProperty options = item.FindPropertyRelative("options");
                for (int j = 0; j < options.arraySize; j++)
                {
                    found += fields.SearchItem($"{tabName} #{i} option {j}", options.GetArrayElementAtIndex(j), query);
                }
                found += fields.SearchItem($"{tabName} #{i} comment", item.FindPropertyRelative("comment"), query);
            }
            return found;
        }

        private static int SearchTexts(DialogueFields fields, string tabName, SerializedObject texts, string query)
        {
            int found = 0;
            SerializedProperty items = texts.FindProperty("items");
            for (int i = 0; i < items.arraySize; i++)
            {
                SerializedProperty item = items.GetArrayElementAtIndex(i);
                string id = item.FindPropertyRelative("id").stringValue;
                bool isIdMatch = id.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                found += fields.SearchItem(tabName + " → " + id, item.FindPropertyRelative("text"), isIdMatch ? string.Empty : query);
            }
            return found;
        }

        private static int SearchScenario(DialogueFields fields, string tabName, SerializedObject scenario, string query)
        {
            int found = 0;
            foreach (string group in new[] { Scenario.IntroGroup, Scenario.RemarksGroup, Scenario.LateGroup, Scenario.FinaleGroup })
            {
                SerializedProperty lines = scenario.FindProperty(group);
                for (int i = 0; lines != null && i < lines.arraySize; i++)
                {
                    found += fields.SearchItem($"{tabName} → {group} #{i}", lines.GetArrayElementAtIndex(i).FindPropertyRelative("text"), query);
                }
            }
            return found;
        }
    }
}
