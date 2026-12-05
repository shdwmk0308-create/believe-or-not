using LieGame.Game;
using UnityEditor;
using UnityEngine;

namespace LieGame.EditorTools
{
    public enum DialogueColumns
    {
        Russian,
        English,
        Both
    }

    public sealed class DialogueFields
    {
        private static readonly Color MissingColor = new Color(1f, 0.85f, 0.3f, 0.18f);
        private static readonly Color EmptyColor = new Color(1f, 0.3f, 0.3f, 0.2f);
        private static readonly Color PlaceholderColor = new Color(0.7f, 0.5f, 1f, 0.14f);
        private static readonly string[] SpeakerNames = { "Она (???)", "Ты", "Без имени" };

        public DialogueColumns Columns { get; set; } = DialogueColumns.Both;

        public bool ShowsPlaceholdersOnly { get; set; }

        public float Width => Mathf.Max(200f, EditorGUIUtility.currentViewWidth - 90f);

        public bool Visible(SerializedProperty element)
        {
            return !ShowsPlaceholdersOnly || PlaceholderAudit.RecordHasPlaceholder(element);
        }

        public float LocalizedHeight(SerializedProperty text, float width)
        {
            string ru = text.FindPropertyRelative("ru").stringValue;
            string en = text.FindPropertyRelative("en").stringValue;
            switch (Columns)
            {
                case DialogueColumns.Russian:
                    return TextHeight(ru, width);
                case DialogueColumns.English:
                    return TextHeight(en, width) + EditorGUIUtility.singleLineHeight;
                default:
                    float half = width * 0.5f - 4f;
                    return Mathf.Max(TextHeight(ru, half), TextHeight(en, half));
            }
        }

        public void DrawLocalized(Rect rect, SerializedProperty text)
        {
            SerializedProperty ru = text.FindPropertyRelative("ru");
            SerializedProperty en = text.FindPropertyRelative("en");
            bool ruEmpty = string.IsNullOrWhiteSpace(ru.stringValue);
            bool enEmpty = string.IsNullOrWhiteSpace(en.stringValue);
            if (Event.current.type == EventType.Repaint)
            {
                if (ruEmpty || enEmpty)
                {
                    EditorGUI.DrawRect(rect, ruEmpty && enEmpty ? EmptyColor : MissingColor);
                }
                else if (PlaceholderAudit.IsPlaceholder(text))
                {
                    EditorGUI.DrawRect(rect, PlaceholderColor);
                }
            }
            switch (Columns)
            {
                case DialogueColumns.Russian:
                    EditText(rect, ru);
                    break;
                case DialogueColumns.English:
                    Rect hint = new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight);
                    EditorGUI.LabelField(hint, "RU: " + ru.stringValue.Replace('\n', ' '), EditorStyles.miniLabel);
                    EditText(new Rect(rect.x, rect.y + hint.height, rect.width, rect.height - hint.height), en);
                    break;
                default:
                    float half = rect.width * 0.5f - 4f;
                    EditText(new Rect(rect.x, rect.y, half, rect.height), ru);
                    EditText(new Rect(rect.x + half + 8f, rect.y, half, rect.height), en);
                    break;
            }
        }

        public float ScriptHeight(SerializedProperty element)
        {
            return EditorGUIUtility.singleLineHeight + 2f + LocalizedHeight(element.FindPropertyRelative("text"), Width);
        }

        public void DrawScript(Rect rect, SerializedProperty element, string label)
        {
            float line = EditorGUIUtility.singleLineHeight;
            SerializedProperty speaker = element.FindPropertyRelative("speaker");
            EditorGUI.LabelField(new Rect(rect.x, rect.y, 40f, line), label, EditorStyles.miniBoldLabel);
            EditorGUI.BeginChangeCheck();
            int value = EditorGUI.Popup(new Rect(rect.x + 44f, rect.y, 150f, line), speaker.enumValueIndex, SpeakerNames);
            if (EditorGUI.EndChangeCheck())
            {
                Object asset = element.serializedObject.targetObject;
                Undo.RecordObject(asset, "Кто говорит");
                speaker.enumValueIndex = value;
                element.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
            EditBool(new Rect(rect.x + 204f, rect.y, 240f, line), element.FindPropertyRelative("withNext"), "Следующая строка сразу за этой");
            SerializedProperty text = element.FindPropertyRelative("text");
            DrawLocalized(new Rect(rect.x, rect.y + line + 2f, rect.width, LocalizedHeight(text, rect.width)), text);
        }

        public float StoryHeight(SerializedProperty element)
        {
            return LocalizedHeight(element, Width);
        }

        public void DrawStory(Rect rect, SerializedProperty element, string label)
        {
            DrawLocalized(rect, element);
        }

        public float PlayerHeight(SerializedProperty element)
        {
            float line = EditorGUIUtility.singleLineHeight;
            return line + LocalizedHeight(element.FindPropertyRelative("text"), Width) + line + LocalizedHeight(element.FindPropertyRelative("answer"), Width) + 4f;
        }

        public void DrawPlayer(Rect rect, SerializedProperty element, string label)
        {
            float line = EditorGUIUtility.singleLineHeight;
            float y = rect.y;
            Header(new Rect(rect.x, y, rect.width, line), label + "  Вопрос", element.FindPropertyRelative("personal"));
            y += line;
            SerializedProperty text = element.FindPropertyRelative("text");
            float height = LocalizedHeight(text, rect.width);
            DrawLocalized(new Rect(rect.x, y, rect.width, height), text);
            y += height;
            EditorGUI.LabelField(new Rect(rect.x, y, rect.width, line), "Ответ", EditorStyles.miniBoldLabel);
            y += line;
            SerializedProperty answer = element.FindPropertyRelative("answer");
            DrawLocalized(new Rect(rect.x, y, rect.width, LocalizedHeight(answer, rect.width)), answer);
        }

        public float GirlHeight(SerializedProperty element)
        {
            float line = EditorGUIUtility.singleLineHeight;
            float width = Width;
            float height = line + LocalizedHeight(element.FindPropertyRelative("text"), width);
            SerializedProperty options = element.FindPropertyRelative("options");
            height += line;
            for (int j = 0; j < options.arraySize; j++)
            {
                height += LocalizedHeight(options.GetArrayElementAtIndex(j), width - 28f) + 2f;
            }
            if (options.arraySize != GirlQuestionEntry.OptionCount)
            {
                height += line + 4f;
            }
            height += line + LocalizedHeight(element.FindPropertyRelative("comment"), width);
            height += line + 6f;
            return height;
        }

        public void DrawGirl(Rect rect, SerializedProperty element, string label)
        {
            float line = EditorGUIUtility.singleLineHeight;
            float y = rect.y;
            Header(new Rect(rect.x, y, rect.width, line), label + "  Вопрос", element.FindPropertyRelative("personal"));
            y += line;
            SerializedProperty text = element.FindPropertyRelative("text");
            float height = LocalizedHeight(text, rect.width);
            DrawLocalized(new Rect(rect.x, y, rect.width, height), text);
            y += height;
            y = DrawGirlOptions(rect, element, y);
            EditorGUI.LabelField(new Rect(rect.x, y, rect.width, line), "Комментарий (можно оставить пустым)", EditorStyles.miniBoldLabel);
            y += line;
            SerializedProperty comment = element.FindPropertyRelative("comment");
            height = LocalizedHeight(comment, rect.width);
            DrawLocalized(new Rect(rect.x, y, rect.width, height), comment);
            y += height + 4f;
            float half = rect.width * 0.5f - 4f;
            EditInt(new Rect(rect.x, y, half, line), element.FindPropertyRelative("trustOnCorrect"), "Доверие: верно");
            EditInt(new Rect(rect.x + half + 8f, y, half, line), element.FindPropertyRelative("trustOnWrong"), "Доверие: неверно");
        }

        public float UiHeight(SerializedProperty element)
        {
            return EditorGUIUtility.singleLineHeight + 2f + LocalizedHeight(element.FindPropertyRelative("text"), Width);
        }

        public void DrawUi(Rect rect, SerializedProperty element, string label)
        {
            float line = EditorGUIUtility.singleLineHeight;
            SerializedProperty id = element.FindPropertyRelative("id");
            EditorGUI.BeginChangeCheck();
            string value = EditorGUI.TextField(new Rect(rect.x, rect.y, rect.width, line), label + "  id", id.stringValue);
            if (EditorGUI.EndChangeCheck())
            {
                Object asset = element.serializedObject.targetObject;
                Undo.RecordObject(asset, "Правка id");
                id.stringValue = value;
                element.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
            SerializedProperty text = element.FindPropertyRelative("text");
            DrawLocalized(new Rect(rect.x, rect.y + line + 2f, rect.width, LocalizedHeight(text, rect.width)), text);
        }

        public int SearchItem(string title, SerializedProperty text, string query)
        {
            if (text == null || (ShowsPlaceholdersOnly && !PlaceholderAudit.IsPlaceholder(text)))
            {
                return 0;
            }
            string ru = text.FindPropertyRelative("ru").stringValue;
            string en = text.FindPropertyRelative("en").stringValue;
            if (!string.IsNullOrEmpty(query) && ru.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) < 0 && en.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) < 0)
            {
                return 0;
            }
            EditorGUILayout.LabelField(title, EditorStyles.miniBoldLabel);
            float width = Width;
            Rect rect = GUILayoutUtility.GetRect(width, LocalizedHeight(text, width));
            DrawLocalized(rect, text);
            EditorGUILayout.Space(4f);
            return 1;
        }

        private static float TextHeight(string text, float width)
        {
            float height = EditorStyles.textArea.CalcHeight(new GUIContent(string.IsNullOrEmpty(text) ? " " : text), width);
            return Mathf.Max(EditorGUIUtility.singleLineHeight + 4f, height);
        }

        private static void EditText(Rect rect, SerializedProperty property)
        {
            EditorGUI.BeginChangeCheck();
            string value = EditorGUI.TextArea(rect, property.stringValue, EditorStyles.textArea);
            if (EditorGUI.EndChangeCheck())
            {
                Object asset = property.serializedObject.targetObject;
                Undo.RecordObject(asset, "Правка текста");
                property.stringValue = value;
                PlaceholderAudit.ClearFlag(property);
                property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
        }

        private static void EditInt(Rect rect, SerializedProperty property, string label)
        {
            EditorGUI.BeginChangeCheck();
            int value = EditorGUI.IntField(rect, label, property.intValue);
            if (EditorGUI.EndChangeCheck())
            {
                Object asset = property.serializedObject.targetObject;
                Undo.RecordObject(asset, "Правка числа");
                property.intValue = value;
                property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
        }

        private static void EditBool(Rect rect, SerializedProperty property, string label)
        {
            EditorGUI.BeginChangeCheck();
            bool value = EditorGUI.ToggleLeft(rect, label, property.boolValue);
            if (EditorGUI.EndChangeCheck())
            {
                Object asset = property.serializedObject.targetObject;
                Undo.RecordObject(asset, "Правка флага");
                property.boolValue = value;
                property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
        }

        private static void SetInt(SerializedProperty property, int value, string undo)
        {
            Object asset = property.serializedObject.targetObject;
            Undo.RecordObject(asset, undo);
            property.intValue = value;
            property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void Header(Rect rect, string title, SerializedProperty personal)
        {
            float line = EditorGUIUtility.singleLineHeight;
            EditorGUI.LabelField(new Rect(rect.x, rect.y, rect.width - 90f, line), title, EditorStyles.miniBoldLabel);
            if (personal != null)
            {
                EditBool(new Rect(rect.xMax - 86f, rect.y, 86f, line), personal, "Личный");
            }
        }

        private float DrawGirlOptions(Rect rect, SerializedProperty element, float y)
        {
            float line = EditorGUIUtility.singleLineHeight;
            SerializedProperty options = element.FindPropertyRelative("options");
            SerializedProperty correct = element.FindPropertyRelative("correct");
            EditorGUI.LabelField(new Rect(rect.x, y, rect.width - 190f, line), "Варианты (переключатель — верный ответ)", EditorStyles.miniBoldLabel);
            bool hasNoCorrect = correct.intValue < 0;
            bool hasNoCorrectNow = EditorGUI.ToggleLeft(new Rect(rect.xMax - 186f, y, 186f, line), "Без верного ответа", hasNoCorrect);
            if (hasNoCorrectNow != hasNoCorrect)
            {
                SetInt(correct, hasNoCorrectNow ? GirlQuestionEntry.NoCorrect : 0, "Верный вариант");
            }
            y += line;
            for (int j = 0; j < options.arraySize; j++)
            {
                SerializedProperty option = options.GetArrayElementAtIndex(j);
                float optionHeight = LocalizedHeight(option, rect.width - 28f);
                bool isCorrect = correct.intValue == j;
                bool isCorrectNow = EditorGUI.Toggle(new Rect(rect.x, y, 24f, line), isCorrect, EditorStyles.radioButton);
                if (isCorrectNow && !isCorrect)
                {
                    SetInt(correct, j, "Верный вариант");
                }
                DrawLocalized(new Rect(rect.x + 28f, y, rect.width - 28f, optionHeight), option);
                y += optionHeight + 2f;
            }
            if (options.arraySize != GirlQuestionEntry.OptionCount)
            {
                if (GUI.Button(new Rect(rect.x, y, 260f, line), $"Сделать {GirlQuestionEntry.OptionCount} варианта"))
                {
                    options.arraySize = GirlQuestionEntry.OptionCount;
                    element.serializedObject.ApplyModifiedProperties();
                }
                y += line + 4f;
            }
            return y;
        }
    }
}
