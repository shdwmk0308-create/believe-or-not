using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LieGame.EditorTools
{
    public static class WebGLBuildTool
    {
        public const int Width = 1280;
        public const int Height = 806;
        public const string OutputFolder = "Builds/WebGL";
        private const string ProductName = "Верю — не верю";

        [MenuItem("Верю-Не верю/Сборка/Собрать WebGL")]
        public static void BuildWebGL()
        {
            ApplySettings();
            SceneTools.ApplyBuildSettings();
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ToolPaths.MenuScene, ToolPaths.GameScene },
                locationPathName = OutputFolder,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"WebGLBuildTool: {summary.result}, {summary.totalErrors} errors, {summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime}");
            if (Application.isBatchMode && summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Верю-Не верю/Сборка/Настройки WebGL")]
        public static void ApplySettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.WebGL.template = "APPLICATION:Default";
            PlayerSettings.defaultWebScreenWidth = Width;
            PlayerSettings.defaultWebScreenHeight = Height;
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            EditorUserBuildSettings.development = false;
            AssetDatabase.SaveAssets();
            Debug.Log($"WebGLBuildTool: player settings for WebGL applied, canvas {Width}x{Height}");
        }
    }
}
