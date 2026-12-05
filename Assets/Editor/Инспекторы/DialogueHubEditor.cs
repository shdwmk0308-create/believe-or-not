using System;
using System.Collections.Generic;
using LieGame.Core;
using LieGame.Game;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace LieGame.EditorTools
{
    [CustomEditor(typeof(DialogueHub))]
    public sealed class DialogueHubEditor : Editor
    {
        private static readonly string[] TabNames = { "Реплики девушки", "Вопросы игрока", "Вопросы девушки", "Эпилог", "Интерфейс", "Сценарий" };
        private static readonly string[] ColumnNames = { "RU", "EN", "RU | EN" };
        private static readonly Color FocusColor = new Color(0.3f, 0.7f, 1f, 0.25f);

        private readonly DialogueFields fields = new DialogueFields();
        private readonly Dictionary<string, ReorderableList> lists = new Dictionary<string, ReorderableList>();
        private readonly Dictionary<string, bool> foldouts = new Dictionary<string, bool>();
        private readonly Dictionary<string, float> positions = new Dictionary<string, float>();
        private readonly DialogueProblems problems = new DialogueProblems();
        private DialogueTab tab;
        private string search = string.Empty;
        private Vector2 scroll;
        private float viewHeight = 620f;
        private string focusKey;
        private bool shouldScrollToFocus;

        private SerializedObject characterObject;
        private SerializedObject playerObject;
        private SerializedObject girlObject;
        private SerializedObject storyObject;
        private SerializedObject textsObject;
        private SerializedObject scenarioObject;

        private DialogueHub Hub => (DialogueHub)target;
        private SerializedObject[] Objects => new[] { characterObject, playerObject, girlObject, storyObject, textsObject, scenarioObject };

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.LabelField("Ссылки на ассеты", EditorStyles.boldLabel);
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();
            if (!Bind())
            {
                EditorGUILayout.HelpBox("Назначьте все ассеты выше, чтобы редактировать тексты.", MessageType.Info);
                return;
            }
            EditorGUILayout.Space(8f);
            DrawSummary();
            EditorGUILayout.Space(4f);
            DrawToolbar();
            ScrollToFocus();
            foreach (SerializedObject serialized in Objects)
            {
                serialized.Update();
            }
            DrawScrollArea();
            foreach (SerializedObject serialized in Objects)
            {
                Apply(serialized);
            }
        }

        private void DrawToolbar()
        {
            tab = (DialogueTab)GUILayout.Toolbar((int)tab, TabNames);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Язык правки", GUILayout.Width(90f));
            fields.Columns = (DialogueColumns)GUILayout.Toolbar((int)fields.Columns, ColumnNames, GUILayout.Width(220f));
            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField("Высота", GUILayout.Width(50f));
            viewHeight = EditorGUILayout.Slider(viewHeight, 300f, 1600f, GUILayout.Width(180f));
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            search = EditorGUILayout.TextField("Поиск по всем вкладкам", search);
            fields.ShowsPlaceholdersOnly = EditorGUILayout.ToggleLeft("Показать только заготовки", fields.ShowsPlaceholdersOnly, GUILayout.Width(190f));
            EditorGUILayout.EndHorizontal();
        }

        private void ScrollToFocus()
        {
            if (shouldScrollToFocus && Event.current.type == EventType.Repaint && focusKey != null && positions.TryGetValue(focusKey, out float y))
            {
                scroll.y = Mathf.Max(0f, y - 30f);
                shouldScrollToFocus = false;
                Repaint();
            }
        }

        private void DrawScrollArea()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.Height(viewHeight));
            if (!string.IsNullOrWhiteSpace(search))
            {
                if (DialogueSearch.Draw(fields, TabNames, characterObject, playerObject, girlObject, storyObject, textsObject, scenarioObject, search.Trim()) == 0)
                {
                    EditorGUILayout.HelpBox("Ничего не найдено.", MessageType.Info);
                }
            }
            else
            {
                DrawTab();
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawTab()
        {
            switch (tab)
            {
                case DialogueTab.Lines:
                    DrawLines();
                    break;
                case DialogueTab.PlayerQuestions:
                    List(playerObject, "items", "Вопросы игрока", DialogueTab.PlayerQuestions, PlayerQuestionBank.Group, fields.PlayerHeight, fields.DrawPlayer).DoLayoutList();
                    break;
                case DialogueTab.GirlQuestions:
                    List(girlObject, "items", "Вопросы девушки", DialogueTab.GirlQuestions, GirlQuestionBank.Group, fields.GirlHeight, fields.DrawGirl).DoLayoutList();
                    break;
                case DialogueTab.Story:
                    EditorGUILayout.HelpBox("Абзацы эпилога: после финала экран темнеет, и они появляются по одному. В меню «Воспоминания» видны открытые абзацы.", MessageType.None);
                    List(storyObject, "fragments", "Абзацы эпилога", DialogueTab.Story, StoryFragments.Group, fields.StoryHeight, fields.DrawStory).DoLayoutList();
                    break;
                case DialogueTab.Scenario:
                    EditorGUILayout.HelpBox("Шансы реплик, ожидание нажатия и раунд, с которого открываются личные вопросы, — в самом ассете «Сценарий».", MessageType.None);
                    List(scenarioObject, "intro", "Вступление", DialogueTab.Scenario, Scenario.IntroGroup, fields.ScriptHeight, fields.DrawScript).DoLayoutList();
                    List(scenarioObject, "remarks", "Короткие реплики между ходами", DialogueTab.Scenario, Scenario.RemarksGroup, fields.ScriptHeight, fields.DrawScript).DoLayoutList();
                    List(scenarioObject, "lateRemarks", "Поздняя игра (по порядку)", DialogueTab.Scenario, Scenario.LateGroup, fields.ScriptHeight, fields.DrawScript).DoLayoutList();
                    List(scenarioObject, "finale", "Финал", DialogueTab.Scenario, Scenario.FinaleGroup, fields.ScriptHeight, fields.DrawScript).DoLayoutList();
                    break;
                case DialogueTab.Interface:
                    List(textsObject, "items", "Тексты интерфейса", DialogueTab.Interface, UiTexts.Group, fields.UiHeight, fields.DrawUi).DoLayoutList();
                    break;
            }
        }

        private bool Bind()
        {
            DialogueHub hub = Hub;
            if (hub.Character == null || hub.PlayerQuestions == null || hub.GirlQuestions == null || hub.Story == null || hub.Texts == null || hub.Scenario == null)
            {
                return false;
            }
            characterObject = Rebind(characterObject, hub.Character);
            playerObject = Rebind(playerObject, hub.PlayerQuestions);
            girlObject = Rebind(girlObject, hub.GirlQuestions);
            storyObject = Rebind(storyObject, hub.Story);
            textsObject = Rebind(textsObject, hub.Texts);
            scenarioObject = Rebind(scenarioObject, hub.Scenario);
            return true;
        }

        private SerializedObject Rebind(SerializedObject current, UnityEngine.Object asset)
        {
            if (current != null && current.targetObject == asset)
            {
                return current;
            }
            lists.Clear();
            return new SerializedObject(asset);
        }

        private static void Apply(SerializedObject serialized)
        {
            if (serialized.hasModifiedProperties)
            {
                serialized.ApplyModifiedProperties();
                EditorUtility.SetDirty(serialized.targetObject);
            }
        }

        private void DrawSummary()
        {
            DialogueAssets.CountTexts(Objects, out int placeholders, out int missing, out int empty);
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            GUILayout.Label($"Заготовок: {placeholders}", EditorStyles.boldLabel, GUILayout.Width(120f));
            GUILayout.Label($"Без перевода: {missing}", EditorStyles.boldLabel, GUILayout.Width(130f));
            GUILayout.Label($"Пустых: {empty}", EditorStyles.boldLabel, GUILayout.Width(90f));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Проверить", GUILayout.Width(100f)))
            {
                problems.Check(Hub);
            }
            if (GUILayout.Button("Выгрузить в JSON", GUILayout.Width(130f)))
            {
                DialogueAssets.Export(Hub);
            }
            if (GUILayout.Button("Заполнить из JSON", GUILayout.Width(140f)) && DialogueAssets.Import(Hub))
            {
                lists.Clear();
            }
            EditorGUILayout.EndHorizontal();
            DrawProblems();
        }

        private void DrawProblems()
        {
            DialogueProblem clicked = problems.Draw(TabNames);
            if (clicked != null)
            {
                Focus(clicked);
            }
        }

        private void Focus(DialogueProblem problem)
        {
            search = string.Empty;
            fields.ShowsPlaceholdersOnly = false;
            tab = problem.Tab;
            if (problem.Tab == DialogueTab.Lines)
            {
                foldouts[problem.Group] = true;
            }
            focusKey = Key(problem.Tab, problem.Group, Math.Max(0, problem.Index));
            shouldScrollToFocus = true;
            GUI.FocusControl(null);
            Repaint();
        }

        private void DrawLines()
        {
            foreach (GirlSituation situation in GirlCharacter.Situations)
            {
                string key = GirlCharacter.Key(situation);
                SerializedProperty set = characterObject.FindProperty(key);
                if (set == null)
                {
                    continue;
                }
                SerializedProperty lines = set.FindPropertyRelative("lines");
                int placeholders = 0;
                for (int i = 0; i < lines.arraySize; i++)
                {
                    if (PlaceholderAudit.IsPlaceholder(lines.GetArrayElementAtIndex(i)))
                    {
                        placeholders++;
                    }
                }
                if (fields.ShowsPlaceholdersOnly && placeholders == 0)
                {
                    continue;
                }
                string group = situation.ToString();
                foldouts.TryGetValue(group, out bool open);
                string counter = placeholders > 0 ? $"{lines.arraySize}, заготовок {placeholders}" : lines.arraySize.ToString();
                open = EditorGUILayout.Foldout(open, $"{group} ({counter})", true, EditorStyles.foldoutHeader);
                foldouts[group] = open;
                if (!open)
                {
                    continue;
                }
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(set.FindPropertyRelative("expression"), new GUIContent("Выражение"));
                EditorGUI.indentLevel--;
                List(characterObject, key + ".lines", group, DialogueTab.Lines, group, fields.StoryHeight, fields.DrawStory).DoLayoutList();
                EditorGUILayout.Space(6f);
            }
        }

        private ReorderableList List(SerializedObject serialized, string path, string title, DialogueTab owner, string group, Func<SerializedProperty, float> height, Action<Rect, SerializedProperty, string> draw)
        {
            string listKey = owner + "|" + path;
            if (lists.TryGetValue(listKey, out ReorderableList cached) && cached.serializedProperty.serializedObject == serialized)
            {
                return cached;
            }
            SerializedProperty property = serialized.FindProperty(path);
            ReorderableList list = new ReorderableList(serialized, property, true, true, true, true);
            list.drawHeaderCallback = rect => EditorGUI.LabelField(rect, $"{title}: {property.arraySize}");
            list.elementHeightCallback = index =>
            {
                SerializedProperty element = property.GetArrayElementAtIndex(index);
                return fields.Visible(element) ? height(element) + 8f : 0f;
            };
            list.drawElementCallback = (rect, index, active, focused) =>
            {
                SerializedProperty element = property.GetArrayElementAtIndex(index);
                if (!fields.Visible(element))
                {
                    return;
                }
                string key = Key(owner, group, index);
                if (Event.current.type == EventType.Repaint)
                {
                    positions[key] = rect.y;
                    if (key == focusKey)
                    {
                        EditorGUI.DrawRect(rect, FocusColor);
                    }
                }
                Rect inner = new Rect(rect.x, rect.y + 4f, rect.width, rect.height - 8f);
                draw(inner, element, $"#{index}");
            };
            lists[listKey] = list;
            return list;
        }

        private static string Key(DialogueTab owner, string group, int index)
        {
            return owner + "|" + group + "|" + index;
        }
    }
}
