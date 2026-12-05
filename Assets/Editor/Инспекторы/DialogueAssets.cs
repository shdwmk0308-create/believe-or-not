using System.Collections.Generic;
using System.IO;
using System.Text;
using LieGame.Game;
using UnityEditor;
using UnityEngine;

namespace LieGame.EditorTools
{
    public static class DialogueAssets
    {
        public static void Export(DialogueHub hub)
        {
            Write(hub.Character.SourceJson, hub.Character.ToJson());
            Write(hub.PlayerQuestions.SourceJson, hub.PlayerQuestions.ToJson());
            Write(hub.GirlQuestions.SourceJson, hub.GirlQuestions.ToJson());
            Write(hub.Story.SourceJson, hub.Story.ToJson());
            Write(hub.Texts.SourceJson, hub.Texts.ToJson());
            if (hub.Scenario != null)
            {
                Write(hub.Scenario.SourceJson, hub.Scenario.ToJson());
            }
            AssetDatabase.Refresh();
            Debug.Log("Dialogue texts exported to their source JSON files");
        }

        public static bool Import(DialogueHub hub)
        {
            if (!EditorUtility.DisplayDialog("Заполнить из JSON", "Все тексты в шести ассетах будут перезаписаны содержимым их JSON-файлов. Продолжить?", "Заполнить", "Отмена"))
            {
                return false;
            }
            Object[] assets = { hub.Character, hub.PlayerQuestions, hub.GirlQuestions, hub.Story, hub.Texts, hub.Scenario };
            Undo.RecordObjects(assets, "Заполнить из JSON");
            hub.Character.FillFromSource();
            hub.PlayerQuestions.FillFromSource();
            hub.GirlQuestions.FillFromSource();
            hub.Story.FillFromSource();
            hub.Texts.FillFromSource();
            hub.Scenario.FillFromSource();
            foreach (Object asset in assets)
            {
                EditorUtility.SetDirty(asset);
            }
            return true;
        }

        public static void CountTexts(IEnumerable<SerializedObject> objects, out int placeholders, out int missing, out int empty)
        {
            placeholders = 0;
            missing = 0;
            empty = 0;
            foreach (SerializedObject serialized in objects)
            {
                serialized.Update();
                HashSet<string> records = new HashSet<string>();
                foreach (SerializedProperty property in PlaceholderAudit.Texts(serialized))
                {
                    string ru = property.FindPropertyRelative("ru").stringValue;
                    string en = property.FindPropertyRelative("en").stringValue;
                    if (string.IsNullOrWhiteSpace(ru) && string.IsNullOrWhiteSpace(en))
                    {
                        empty++;
                    }
                    else if (string.IsNullOrWhiteSpace(ru) || string.IsNullOrWhiteSpace(en))
                    {
                        missing++;
                    }
                    if (PlaceholderAudit.IsPlaceholder(property))
                    {
                        records.Add(PlaceholderAudit.RecordKey(property.propertyPath));
                    }
                }
                placeholders += records.Count;
            }
        }

        private static void Write(TextAsset source, string json)
        {
            if (source == null)
            {
                Debug.LogWarning("Source JSON is not assigned, nothing exported");
                return;
            }
            File.WriteAllText(AssetDatabase.GetAssetPath(source), json, new UTF8Encoding(false));
        }
    }
}
