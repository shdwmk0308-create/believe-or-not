using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LieGame.EditorTools
{
    [InitializeOnLoad]
    public static class StartScene
    {
        static StartScene()
        {
            EditorSceneManager.sceneOpened += (scene, mode) => Apply();
            EditorSceneManager.newSceneCreated += (scene, setup, mode) => Apply();
            EditorSceneManager.activeSceneChangedInEditMode += (previous, next) => Apply();
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode)
                {
                    Apply();
                }
            };
            EditorApplication.delayCall += Apply;
        }

        public static SceneAsset Menu => AssetDatabase.LoadAssetAtPath<SceneAsset>(ToolPaths.MenuScene);

        public static bool ShouldStartFromMenu(string activeScenePath)
        {
            return !Application.isBatchMode
                && !string.IsNullOrEmpty(activeScenePath)
                && activeScenePath.StartsWith(ToolPaths.ScenesFolder);
        }

        public static void Apply()
        {
            if (EditorApplication.isPlaying)
            {
                return;
            }
            Scene active = SceneManager.GetActiveScene();
            SceneAsset target = ShouldStartFromMenu(active.path) ? Menu : null;
            if (EditorSceneManager.playModeStartScene != target)
            {
                EditorSceneManager.playModeStartScene = target;
            }
        }
    }
}
