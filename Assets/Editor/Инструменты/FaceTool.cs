using System.IO;
using LieGame.Game;
using UnityEditor;
using UnityEngine;

namespace LieGame.EditorTools
{
    public static class FaceTool
    {
        public const string Source = "Assets/девушка2лицо.png";
        public const string SourceFolder = ToolPaths.GirlSprites + "/Исходники";
        public const string KeptSource = SourceFolder + "/Девушка_Встревоженная_Исходник.png";
        public const string Worried = ToolPaths.GirlSprites + "/Девушка_Встревоженная.png";
        private const float Scale = 0.85f;
        private const byte SolidAlpha = 250;
        private const int Margin = 12;
        private const int WorriedFromPlayerWins = 1;

        public static void Apply()
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(Worried) == null)
            {
                string source = File.Exists(Source) ? Source : File.Exists(KeptSource) ? KeptSource : null;
                if (source == null)
                {
                    return;
                }
                Build(source);
            }
            CopySpriteImport(ToolPaths.GirlSprite, Worried);
            if (File.Exists(Source) && !File.Exists(KeptSource))
            {
                AssetTool.EnsureFolder(SourceFolder);
                string error = AssetDatabase.MoveAsset(Source, KeptSource);
                if (!string.IsNullOrEmpty(error))
                {
                    Debug.LogWarning("FaceTool: " + error);
                }
            }
            AssignStage();
        }

        private static void Build(string sourcePath)
        {
            Texture2D source = Load(sourcePath);
            Texture2D main = Load(ToolPaths.GirlSprite);
            Bounds(source, out int sourceMinX, out int sourceMaxX, out int sourceMinY, out int sourceMaxY);
            Bounds(main, out int mainMinX, out int mainMaxX, out int mainMinY, out int _);
            float sourceCenter = (sourceMinX + sourceMaxX + 1) * 0.5f;
            float targetCenter = (mainMinX + mainMaxX + 1) * 0.5f;
            Color32[] pixels = source.GetPixels32();
            int sourceWidth = source.width;
            int sourceHeight = source.height;
            int width = main.width;
            int height = main.height;
            Color32[] result = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float sourceY = sourceMinY + (y + 0.5f - mainMinY) / Scale - 0.5f;
                for (int x = 0; x < width; x++)
                {
                    float sourceX = sourceCenter + (x + 0.5f - targetCenter) / Scale - 0.5f;
                    if (sourceX < sourceMinX - Margin || sourceX > sourceMaxX + Margin || sourceY < sourceMinY - Margin || sourceY > sourceMaxY + Margin)
                    {
                        continue;
                    }
                    result[y * width + x] = Sample(pixels, sourceWidth, sourceHeight, sourceX, sourceY);
                }
            }
            Texture2D output = new Texture2D(width, height, TextureFormat.RGBA32, false);
            output.SetPixels32(result);
            output.Apply();
            AssetTool.EnsureFolder(ToolPaths.GirlSprites);
            File.WriteAllBytes(Worried, output.EncodeToPNG());
            Object.DestroyImmediate(output);
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(main);
            AssetDatabase.ImportAsset(Worried, ImportAssetOptions.ForceUpdate);
            Debug.Log($"FaceTool: {Worried} made from {sourcePath}, figure scaled by {Scale} and aligned with {ToolPaths.GirlSprite}");
        }

        private static Texture2D Load(string path)
        {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(path));
            return texture;
        }

        private static void Bounds(Texture2D texture, out int minX, out int maxX, out int minY, out int maxY)
        {
            Color32[] pixels = texture.GetPixels32();
            int width = texture.width;
            int height = texture.height;
            minX = width;
            minY = height;
            maxX = -1;
            maxY = -1;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (pixels[y * width + x].a < SolidAlpha)
                    {
                        continue;
                    }
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }

        private static Color32 Sample(Color32[] pixels, int width, int height, float x, float y)
        {
            int left = Mathf.FloorToInt(x);
            int bottom = Mathf.FloorToInt(y);
            float fractionX = x - left;
            float fractionY = y - bottom;
            float red = 0f;
            float green = 0f;
            float blue = 0f;
            float alphaSum = 0f;
            for (int j = 0; j < 2; j++)
            {
                for (int i = 0; i < 2; i++)
                {
                    int pixelX = Mathf.Clamp(left + i, 0, width - 1);
                    int pixelY = Mathf.Clamp(bottom + j, 0, height - 1);
                    float weight = (i == 0 ? 1f - fractionX : fractionX) * (j == 0 ? 1f - fractionY : fractionY);
                    Color32 pixel = pixels[pixelY * width + pixelX];
                    float alpha = pixel.a * weight;
                    red += pixel.r * alpha;
                    green += pixel.g * alpha;
                    blue += pixel.b * alpha;
                    alphaSum += alpha;
                }
            }
            if (alphaSum <= 0.001f)
            {
                return new Color32(0, 0, 0, 0);
            }
            return new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(red / alphaSum), 0, 255), (byte)Mathf.Clamp(Mathf.RoundToInt(green / alphaSum), 0, 255), (byte)Mathf.Clamp(Mathf.RoundToInt(blue / alphaSum), 0, 255), (byte)Mathf.Clamp(Mathf.RoundToInt(alphaSum), 0, 255));
        }

        private static void CopySpriteImport(string fromPath, string toPath)
        {
            TextureImporter from = AssetImporter.GetAtPath(fromPath) as TextureImporter;
            TextureImporter to = AssetImporter.GetAtPath(toPath) as TextureImporter;
            if (from == null || to == null)
            {
                return;
            }
            TextureImporterSettings wanted = new TextureImporterSettings();
            from.ReadTextureSettings(wanted);
            TextureImporterSettings current = new TextureImporterSettings();
            to.ReadTextureSettings(current);
            if (to.textureType == TextureImporterType.Sprite && current.spriteAlignment == wanted.spriteAlignment
                && Mathf.Approximately(current.spritePixelsPerUnit, wanted.spritePixelsPerUnit) && to.maxTextureSize == from.maxTextureSize
                && to.textureCompression == from.textureCompression)
            {
                return;
            }
            to.SetTextureSettings(wanted);
            to.maxTextureSize = from.maxTextureSize;
            to.textureCompression = from.textureCompression;
            to.SaveAndReimport();
            Debug.Log("FaceTool: import settings copied from " + fromPath + " to " + toPath);
        }

        private static void AssignStage()
        {
            GirlCharacter character = AssetDatabase.LoadAssetAtPath<GirlCharacter>(ToolPaths.Character);
            Sprite worried = AssetDatabase.LoadAssetAtPath<Sprite>(Worried);
            if (character == null || worried == null)
            {
                return;
            }
            SerializedObject serialized = new SerializedObject(character);
            SerializedProperty stages = serialized.FindProperty("faceStages");
            if (stages == null || stages.arraySize > 0)
            {
                return;
            }
            Undo.RecordObject(character, "Face stages");
            stages.arraySize = 1;
            SerializedProperty stage = stages.GetArrayElementAtIndex(0);
            stage.FindPropertyRelative("fromPlayerWins").intValue = WorriedFromPlayerWins;
            stage.FindPropertyRelative("eyesOpen").objectReferenceValue = worried;
            stage.FindPropertyRelative("eyesClosed").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(character);
            Debug.Log("FaceTool: worried face set as the face stage from the first player round win");
        }
    }
}
