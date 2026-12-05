using System.Collections.Generic;
using LieGame.Game;
using UnityEditor;
using UnityEngine;

namespace LieGame.EditorTools
{
    public static class PlaceholderAudit
    {
        public const string Flag = "isPlaceholder";

        public static IEnumerable<SerializedProperty> Texts(SerializedObject serialized)
        {
            SerializedProperty property = serialized.GetIterator();
            while (property.Next(true))
            {
                if (!property.isArray && property.type == nameof(LocalizedText) && property.FindPropertyRelative(Flag) != null)
                {
                    yield return property.Copy();
                }
            }
        }

        public static string RecordKey(string propertyPath)
        {
            const string marker = ".Array.data[";
            int start = propertyPath.IndexOf(marker, System.StringComparison.Ordinal);
            if (start < 0)
            {
                return propertyPath;
            }
            int end = propertyPath.IndexOf(']', start);
            return end < 0 ? propertyPath : propertyPath.Substring(0, end + 1);
        }

        public static bool IsPlaceholder(SerializedProperty text)
        {
            SerializedProperty flag = text.FindPropertyRelative(Flag);
            return flag != null && flag.boolValue;
        }

        public static int CountRecords(Object asset, bool isPlaceholdersOnly)
        {
            if (asset == null)
            {
                return 0;
            }
            SerializedObject serialized = new SerializedObject(asset);
            HashSet<string> records = new HashSet<string>();
            foreach (SerializedProperty text in Texts(serialized))
            {
                if (!isPlaceholdersOnly || IsPlaceholder(text))
                {
                    records.Add(RecordKey(text.propertyPath));
                }
            }
            return records.Count;
        }

        public static bool RecordHasPlaceholder(SerializedProperty record)
        {
            if (record == null)
            {
                return false;
            }
            if (record.type == nameof(LocalizedText))
            {
                return IsPlaceholder(record);
            }
            SerializedProperty end = record.GetEndProperty();
            SerializedProperty current = record.Copy();
            while (current.Next(true) && !SerializedProperty.EqualContents(current, end))
            {
                if (!current.isArray && current.type == nameof(LocalizedText) && IsPlaceholder(current))
                {
                    return true;
                }
            }
            return false;
        }

        public static void ClearFlag(SerializedProperty textChild)
        {
            string path = textChild.propertyPath;
            int dot = path.LastIndexOf('.');
            if (dot < 0)
            {
                return;
            }
            SerializedProperty flag = textChild.serializedObject.FindProperty(path.Substring(0, dot) + "." + Flag);
            if (flag != null)
            {
                flag.boolValue = false;
            }
        }
    }
}
