using System.IO;
using LieGame.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LieGame.EditorTools
{
    public static class RoomTool
    {
        public const float RoomPixelsPerUnit = 72f;
        public const float RoomBottom = -ViewTool.HalfHeight;
        private const float SlotY = -1.58f;
        private const float SlotScale = 0.85f;
        private const float SlotSpacing = 1.75f * SlotScale;

        public static void RelayoutRoom()
        {
            Scene scene = EditorSceneManager.OpenScene(ToolPaths.GameScene, OpenSceneMode.Single);
            ApplyLayout(scene);
            SceneEdit.Save(scene);
            Debug.Log("RoomTool: girl, hands, table slots, deck and discard pile placed for the room background");
        }

        public static void EnsureRoom(Scene scene)
        {
            GameObject room = SceneEdit.EnsurePath(scene, SceneGroups.Room, out bool wasCreated);
            GameObject girlBody = SceneEdit.Find(scene, SceneGroups.Girl + "/Тело");
            SpriteRenderer template = girlBody != null ? girlBody.GetComponent<SpriteRenderer>() : null;
            Layer(room, "Фон", ToolPaths.RoomBackground, -30, template, out _);
            Layer(room, "СтолСпереди", ToolPaths.RoomTable, -5, template, out _);
            if (!wasCreated)
            {
                return;
            }
            Undo.RecordObject(room.transform, "Room");
            room.transform.position = new Vector3(0f, RoomBottom, 0f);
            ApplyLayout(scene);
            Debug.Log("RoomTool: room created");
        }

        public static void ApplyLayout(Scene scene)
        {
            Place(scene, "Девушка/Тело", new Vector3(0f, -6.75f, 0f), 1.453f);
            Place(scene, "Стол/РукаДевушки", new Vector3(0f, -2.68f, 0f), 0.45f);
            Place(scene, "Стол/РукаИгрока", new Vector3(0f, -4.08f, 0f), 0.85f);
            for (int i = 0; i < 4; i++)
            {
                Place(scene, "Стол/МестоКарты_" + (i + 1), new Vector3((i - 1.5f) * SlotSpacing, SlotY, 0f), SlotScale);
            }
            Place(scene, "Стол/ЗонаВыкладки", new Vector3(0f, SlotY, 0f), 1f);
            GameObject zone = SceneEdit.Find(scene, "Стол/ЗонаВыкладки");
            if (zone != null)
            {
                SceneEdit.Value(zone.GetComponent<TableDropZone>(), "size", new Vector2(8.2f, 2.4f));
            }
            Place(scene, "Стол/ПодписьЗаявления", new Vector3(0f, -0.43f, 0f), -1f);
            Place(scene, "Стол/Колода", new Vector3(-7.1f, -3.28f, 0f), 0.85f);
            Place(scene, "Стол/МестоСброса", new Vector3(-5.45f, -3.28f, 0f), 0.85f);
        }

        public static GameObject Layer(GameObject room, string name, string spritePath, int order, SpriteRenderer template, out bool wasCreated)
        {
            GameObject gameObject = SceneEdit.EnsureChild(room, name, out wasCreated);
            SpriteRenderer renderer = SceneEdit.Get<SpriteRenderer>(gameObject);
            if (!wasCreated && renderer.sprite != null)
            {
                return gameObject;
            }
            Undo.RecordObject(renderer, "Room layer");
            renderer.sprite = SceneEdit.Asset<Sprite>(spritePath);
            if (wasCreated)
            {
                renderer.sortingOrder = order;
                if (template != null)
                {
                    renderer.sharedMaterial = template.sharedMaterial;
                    renderer.sortingLayerID = template.sortingLayerID;
                }
            }
            EditorUtility.SetDirty(renderer);
            return gameObject;
        }

        public static void EnsureRoomSprites()
        {
            if (!File.Exists(ToolPaths.RoomBackground))
            {
                Debug.LogWarning("AssetTool: room background not found: " + ToolPaths.RoomBackground);
                return;
            }
            ImportRoomSprite(ToolPaths.RoomBackground);
            if (!File.Exists(ToolPaths.RoomTable))
            {
                Texture2D source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                source.LoadImage(File.ReadAllBytes(ToolPaths.RoomBackground));
                int height = TableStripHeight(source);
                Texture2D strip = new Texture2D(source.width, height, TextureFormat.RGBA32, false);
                strip.SetPixels(source.GetPixels(0, 0, source.width, height));
                strip.Apply();
                File.WriteAllBytes(ToolPaths.RoomTable, strip.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(strip);
                UnityEngine.Object.DestroyImmediate(source);
                AssetDatabase.ImportAsset(ToolPaths.RoomTable);
                Debug.Log($"AssetTool: table strip {height}px cut from the room background");
            }
            ImportRoomSprite(ToolPaths.RoomTable);
        }

        private static void Place(Scene scene, string path, Vector3 position, float scale)
        {
            GameObject gameObject = SceneEdit.Find(scene, path);
            if (gameObject == null)
            {
                Debug.LogWarning("RoomTool: object not found " + path);
                return;
            }
            Undo.RecordObject(gameObject.transform, "Room layout");
            gameObject.transform.localPosition = position;
            if (scale > 0f)
            {
                gameObject.transform.localScale = new Vector3(scale, scale, 1f);
            }
            EditorUtility.SetDirty(gameObject.transform);
        }

        private static int TableStripHeight(Texture2D texture)
        {
            int width = texture.width;
            int height = texture.height;
            Color[] pixels = texture.GetPixels();
            int from = width * 3 / 10;
            int to = width * 7 / 10;
            int top = -1;
            for (int y = 0; y < height / 2; y++)
            {
                int table = 0;
                for (int x = from; x < to; x++)
                {
                    Color pixel = pixels[y * width + x];
                    if (pixel.r - pixel.b > 0.2f)
                    {
                        table++;
                    }
                }
                if (table < (to - from) * 0.8f)
                {
                    top = y;
                    break;
                }
            }
            if (top < height / 10)
            {
                return Mathf.RoundToInt(height * 0.226f);
            }
            return Mathf.Min(height, top + 2);
        }

        private static void ImportRoomSprite(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return;
            }
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool isReady = importer.textureType == TextureImporterType.Sprite
                && importer.spriteImportMode == SpriteImportMode.Single
                && Mathf.Approximately(importer.spritePixelsPerUnit, RoomPixelsPerUnit)
                && settings.spriteAlignment == (int)SpriteAlignment.BottomCenter
                && !importer.mipmapEnabled
                && importer.textureCompression == TextureImporterCompression.Uncompressed
                && importer.maxTextureSize >= 2048;
            if (isReady)
            {
                return;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = RoomPixelsPerUnit;
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            Debug.Log("AssetTool: room sprite import settings applied to " + path);
        }
    }
}
