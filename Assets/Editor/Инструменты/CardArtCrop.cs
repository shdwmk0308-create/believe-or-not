using System.IO;
using UnityEditor;
using UnityEngine;

namespace LieGame.EditorTools
{
    public static class CardArtCrop
    {
        private const byte SolidAlpha = 200;
        private const byte ClearAlpha = 10;
        private const int Margin = 3;
        private const float RunShare = 0.5f;

        public static void Build(string sourcePath, string targetPath)
        {
            Texture2D source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            source.LoadImage(File.ReadAllBytes(sourcePath));
            Color32[] pixels = source.GetPixels32();
            RectInt area = FindArtArea(pixels, source.width, source.height);
            Texture2D result = new Texture2D(area.width, area.height, TextureFormat.RGBA32, false);
            result.SetPixels32(Crop(pixels, source.width, area));
            result.Apply();
            File.WriteAllBytes(targetPath, result.EncodeToPNG());
            Object.DestroyImmediate(result);
            Object.DestroyImmediate(source);
            AssetDatabase.ImportAsset(targetPath, ImportAssetOptions.ForceUpdate);
            Debug.Log($"CardArtCrop: {targetPath} {area.width}x{area.height} cut from {sourcePath}");
        }

        private static RectInt FindArtArea(Color32[] pixels, int width, int height)
        {
            int[] columns = new int[width];
            int[] rows = new int[height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (pixels[y * width + x].a >= SolidAlpha)
                    {
                        columns[x]++;
                        rows[y]++;
                    }
                }
            }
            Vector2Int columnRun = LongestRun(columns);
            Vector2Int rowRun = LongestRun(rows);
            int minX = Mathf.Max(0, columnRun.x - Margin);
            int maxX = Mathf.Min(width - 1, columnRun.y + Margin);
            int minY = Mathf.Max(0, rowRun.x - Margin);
            int maxY = Mathf.Min(height - 1, rowRun.y + Margin);
            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        private static Color32[] Crop(Color32[] pixels, int width, RectInt area)
        {
            Color32[] cropped = new Color32[area.width * area.height];
            for (int y = 0; y < area.height; y++)
            {
                for (int x = 0; x < area.width; x++)
                {
                    Color32 pixel = pixels[(y + area.y) * width + x + area.x];
                    cropped[y * area.width + x] = pixel.a < ClearAlpha ? new Color32(0, 0, 0, 0) : pixel;
                }
            }
            return cropped;
        }

        private static Vector2Int LongestRun(int[] counts)
        {
            int max = 0;
            foreach (int count in counts)
            {
                max = Mathf.Max(max, count);
            }
            float threshold = max * RunShare;
            int bestStart = 0;
            int bestEnd = counts.Length - 1;
            int bestLength = 0;
            int start = -1;
            for (int i = 0; i <= counts.Length; i++)
            {
                bool isInside = i < counts.Length && counts[i] >= threshold;
                if (isInside && start < 0)
                {
                    start = i;
                }
                if (!isInside && start >= 0)
                {
                    if (i - start > bestLength)
                    {
                        bestLength = i - start;
                        bestStart = start;
                        bestEnd = i - 1;
                    }
                    start = -1;
                }
            }
            return new Vector2Int(bestStart, bestEnd);
        }
    }
}
