using System.Collections.Generic;
using LieGame.Game;
using UnityEditor;
using UnityEngine;

namespace LieGame.EditorTools
{
    public enum DialogueTab
    {
        Lines,
        PlayerQuestions,
        GirlQuestions,
        Story,
        Interface,
        Scenario
    }

    public sealed class DialogueProblem
    {
        public DialogueTab Tab;
        public string Group;
        public int Index;
        public string Text;
    }

    public sealed class DialogueProblems
    {
        private const int MaxShown = 40;

        private readonly List<DialogueProblem> problems = new List<DialogueProblem>();
        private bool wasChecked;

        public void Check(DialogueHub hub)
        {
            problems.Clear();
            Add(DialogueTab.Lines, hub.Character.CollectIssues());
            Add(DialogueTab.PlayerQuestions, hub.PlayerQuestions.CollectIssues());
            Add(DialogueTab.GirlQuestions, hub.GirlQuestions.CollectIssues());
            Add(DialogueTab.Story, hub.Story.CollectIssues());
            Add(DialogueTab.Interface, hub.Texts.CollectIssues());
            Add(DialogueTab.Scenario, hub.Scenario.CollectIssues());
            wasChecked = true;
        }

        public DialogueProblem Draw(string[] tabNames)
        {
            if (!wasChecked)
            {
                return null;
            }
            if (problems.Count == 0)
            {
                EditorGUILayout.HelpBox("Проблем не найдено.", MessageType.Info);
                return null;
            }
            EditorGUILayout.HelpBox($"Проблем: {problems.Count}. Нажмите на строку, чтобы перейти к записи.", MessageType.Warning);
            DialogueProblem clicked = null;
            int shown = Mathf.Min(problems.Count, MaxShown);
            for (int i = 0; i < shown; i++)
            {
                DialogueProblem problem = problems[i];
                if (GUILayout.Button($"{tabNames[(int)problem.Tab]} → {problem.Text}", EditorStyles.miniButtonLeft))
                {
                    clicked = problem;
                }
            }
            if (problems.Count > shown)
            {
                EditorGUILayout.LabelField($"…и ещё {problems.Count - shown}");
            }
            return clicked;
        }

        private void Add(DialogueTab owner, List<TextIssue> issues)
        {
            for (int i = 0; i < issues.Count; i++)
            {
                TextIssue issue = issues[i];
                string group = owner == DialogueTab.Interface ? UiTexts.Group : issue.Group;
                problems.Add(new DialogueProblem { Tab = owner, Group = group, Index = issue.Index, Text = issue.ToString() });
            }
        }
    }
}
