using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LieGame.EditorTools
{
    public static class SceneTools
    {
        [MenuItem("Верю-Не верю/Инструменты/Применить всё")]
        public static void ApplyAll()
        {
            AssetTool.Apply();
            GameSceneTool.Apply();
            MenuSceneTool.Apply();
            ApplyBuildSettings();
            AssetDatabase.SaveAssets();
            HierarchyReport.WriteAll();
            SceneValidator.ValidateBuildScenesMenu();
            EditorSceneManager.OpenScene(ToolPaths.GameScene, OpenSceneMode.Single);
            Debug.Log("SceneTools.ApplyAll: done");
        }

        [MenuItem("Верю-Не верю/Инструменты/Пересобрать созданное инструментами")]
        public static void RebuildGenerated()
        {
            UnityEngine.SceneManagement.Scene game = EditorSceneManager.OpenScene(ToolPaths.GameScene, OpenSceneMode.Single);
            foreach (string path in GameSceneTool.Generated)
            {
                GameObject gameObject = SceneEdit.Find(game, path);
                if (gameObject != null)
                {
                    Undo.DestroyObjectImmediate(gameObject);
                }
            }
            SceneEdit.Save(game);
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ToolPaths.MenuScene) != null)
            {
                AssetDatabase.DeleteAsset(ToolPaths.MenuScene);
            }
            ApplyAll();
        }

        [MenuItem("Верю-Не верю/Инструменты/Удалить лишние сцены")]
        public static void RemoveExtraScenes()
        {
            List<string> removed = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path == ToolPaths.MenuScene || path == ToolPaths.GameScene)
                {
                    continue;
                }
                if (AssetDatabase.DeleteAsset(path))
                {
                    removed.Add(path);
                }
            }
            foreach (string guid in AssetDatabase.FindAssets("t:SceneTemplateAsset", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.DeleteAsset(path))
                {
                    removed.Add(path);
                }
            }
            const string templateFolder = "Assets/Settings/Scenes";
            if (AssetDatabase.IsValidFolder(templateFolder) && AssetDatabase.FindAssets(string.Empty, new[] { templateFolder }).Length == 0)
            {
                AssetDatabase.DeleteAsset(templateFolder);
                removed.Add(templateFolder);
            }
            SerializedObject playerSettings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            SerializedProperty template = playerSettings.FindProperty("templateDefaultScene");
            if (template != null && template.stringValue != ToolPaths.MenuScene)
            {
                template.stringValue = ToolPaths.MenuScene;
                playerSettings.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
            ApplyBuildSettings();
            Debug.Log("RemoveExtraScenes: " + (removed.Count == 0 ? "nothing to remove" : string.Join(", ", removed)));
        }

        public static void ApplyBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(ToolPaths.MenuScene, true),
                new EditorBuildSettingsScene(ToolPaths.GameScene, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("Build Settings: 0 = " + ToolPaths.MenuScene + ", 1 = " + ToolPaths.GameScene);
        }
    }
}
