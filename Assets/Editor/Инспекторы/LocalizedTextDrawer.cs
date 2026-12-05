using LieGame.Game;
using UnityEditor;
using UnityEngine;

namespace LieGame.EditorTools
{
    [CustomPropertyDrawer(typeof(LocalizedText))]
    public sealed class LocalizedTextDrawer : PropertyDrawer
    {
        private static readonly Color PlaceholderColor = new Color(0.7f, 0.5f, 1f, 0.12f);

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float line = EditorGUIUtility.singleLineHeight;
            return line * 3f + Area(property, "ru") + Area(property, "en") + 6f;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            float line = EditorGUIUtility.singleLineHeight;
            SerializedProperty flag = property.FindPropertyRelative(PlaceholderAudit.Flag);
            if (flag != null && flag.boolValue && Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(position, PlaceholderColor);
            }
            Rect row = new Rect(position.x, position.y, position.width, line);
            EditorGUI.LabelField(row, label, EditorStyles.boldLabel);
            if (flag != null)
            {
                Rect toggle = new Rect(position.xMax - 110f, position.y, 110f, line);
                flag.boolValue = EditorGUI.ToggleLeft(toggle, "Заготовка", flag.boolValue);
            }
            float y = position.y + line + 2f;
            y = Field(position, property, "ru", "RU", y);
            Field(position, property, "en", "EN", y);
            EditorGUI.EndProperty();
        }

        private static float Field(Rect position, SerializedProperty property, string name, string caption, float y)
        {
            SerializedProperty text = property.FindPropertyRelative(name);
            float line = EditorGUIUtility.singleLineHeight;
            EditorGUI.LabelField(new Rect(position.x, y, position.width, line), caption, EditorStyles.miniLabel);
            y += line;
            float height = Area(property, name);
            EditorGUI.BeginChangeCheck();
            string value = EditorGUI.TextArea(new Rect(position.x, y, position.width, height), text.stringValue, EditorStyles.textArea);
            if (EditorGUI.EndChangeCheck())
            {
                text.stringValue = value;
                PlaceholderAudit.ClearFlag(text);
            }
            return y + height + 2f;
        }

        private static float Area(SerializedProperty property, string name)
        {
            SerializedProperty text = property.FindPropertyRelative(name);
            string value = text != null ? text.stringValue : string.Empty;
            float width = Mathf.Max(200f, EditorGUIUtility.currentViewWidth - 60f);
            return Mathf.Max(EditorGUIUtility.singleLineHeight + 4f, EditorStyles.textArea.CalcHeight(new GUIContent(string.IsNullOrEmpty(value) ? " " : value), width));
        }
    }
}
