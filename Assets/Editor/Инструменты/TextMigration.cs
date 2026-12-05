using System.Collections.Generic;
using LieGame.Game;
using UnityEditor;
using UnityEngine;

namespace LieGame.EditorTools
{
    public static class TextMigration
    {
        public static void Apply()
        {
            UiTexts texts = AssetDatabase.LoadAssetAtPath<UiTexts>(ToolPaths.Texts);
            if (texts == null)
            {
                return;
            }
            bool changed = false;
            if (texts.SourceJson != null)
            {
                Undo.RecordObject(texts, "UI texts");
                int added = texts.AddMissing(texts.SourceJson.text);
                if (added > 0)
                {
                    EditorUtility.SetDirty(texts);
                    changed = true;
                    Debug.Log($"TextMigration: UI texts +{added}");
                }
            }
            if (changed)
            {
                AssetDatabase.SaveAssets();
                ExportJson();
            }
        }

        public static IEnumerable<Object> TextAssets()
        {
            yield return AssetDatabase.LoadAssetAtPath<GirlCharacter>(ToolPaths.Character);
            yield return AssetDatabase.LoadAssetAtPath<PlayerQuestionBank>(ToolPaths.PlayerQuestions);
            yield return AssetDatabase.LoadAssetAtPath<GirlQuestionBank>(ToolPaths.GirlQuestions);
            yield return AssetDatabase.LoadAssetAtPath<StoryFragments>(ToolPaths.Story);
            yield return AssetDatabase.LoadAssetAtPath<Scenario>(ToolPaths.Scenario);
            yield return AssetDatabase.LoadAssetAtPath<UiTexts>(ToolPaths.Texts);
            foreach (string guid in AssetDatabase.FindAssets("t:CardData", new[] { ToolPaths.Cards }))
            {
                yield return AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        public static int CountPlaceholders(out Dictionary<string, int> perAsset)
        {
            perAsset = new Dictionary<string, int>();
            int total = 0;
            foreach (Object asset in TextAssets())
            {
                if (asset == null)
                {
                    continue;
                }
                int count = PlaceholderAudit.CountRecords(asset, true);
                string key = asset is CardData ? "Карты" : asset.name;
                perAsset.TryGetValue(key, out int previous);
                perAsset[key] = previous + count;
                total += count;
            }
            return total;
        }

        private static void ExportJson()
        {
            GameObject probe = new GameObject("TextMigrationHub");
            probe.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                DialogueHub hub = probe.AddComponent<DialogueHub>();
                SceneEdit.Ref(hub, "character", AssetDatabase.LoadAssetAtPath<GirlCharacter>(ToolPaths.Character));
                SceneEdit.Ref(hub, "playerQuestions", AssetDatabase.LoadAssetAtPath<PlayerQuestionBank>(ToolPaths.PlayerQuestions));
                SceneEdit.Ref(hub, "girlQuestions", AssetDatabase.LoadAssetAtPath<GirlQuestionBank>(ToolPaths.GirlQuestions));
                SceneEdit.Ref(hub, "story", AssetDatabase.LoadAssetAtPath<StoryFragments>(ToolPaths.Story));
                SceneEdit.Ref(hub, "texts", AssetDatabase.LoadAssetAtPath<UiTexts>(ToolPaths.Texts));
                SceneEdit.Ref(hub, "scenario", AssetDatabase.LoadAssetAtPath<Scenario>(ToolPaths.Scenario));
                DialogueAssets.Export(hub);
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }
    }
}
