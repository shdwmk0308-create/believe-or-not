using System.Collections.Generic;
using System.IO;
using LieGame.Core;
using LieGame.Game;
using UnityEditor;
using UnityEngine;

namespace LieGame.EditorTools
{
    public static class CardArtTool
    {
        public const string Folder = "Assets/Спрайты/Карты";
        public const string SourceFolder = Folder + "/Исходники";
        public const string Back = Folder + "/Карта_Рубашка.png";
        public const string SizeReference = Folder + "/Карта_Подложка.png";
        private const string BackKey = "Рубашка";
        private const int MaxTextureSize = 2048;
        private static readonly string[] BackStems = { "задник", "рубашк" };

        private static readonly Dictionary<string, string[]> AnimalStems = new Dictionary<string, string[]>
        {
            { "Лиса", new[] { "лис" } },
            { "Заяц", new[] { "заяц", "зайц", "зайч" } },
            { "Сова", new[] { "сов" } },
            { "Кот", new[] { "кот", "кош" } },
            { "Медведь", new[] { "медвед" } },
            { "Хамелеон", new[] { "хамелеон" } },
            { "Пума", new[] { "пум" } }
        };

        public static void Apply()
        {
            AssetTool.EnsureFolder(Folder);
            AssetTool.EnsureFolder(SourceFolder);
            Sprite reference = AssetDatabase.LoadAssetAtPath<Sprite>(SizeReference);
            if (reference == null)
            {
                Debug.LogError("CardArtTool: size reference not found " + SizeReference);
                return;
            }
            EnsureCard("Пума", CardKind.Puma, "Пума", "Puma", new Color(0.93f, 0.86f, 0.8f));
            HashSet<string> fresh = new HashSet<string>();
            foreach (KeyValuePair<string, string> source in FindDroppedSources())
            {
                string target = source.Key == BackKey ? Back : ArtPath(source.Key);
                CardArtCrop.Build(source.Value, target);
                Keep(source.Value, KeptSourcePath(source.Key));
                fresh.Add(source.Key);
            }
            RebuildMissing(BackKey, Back);
            foreach (string animal in AnimalStems.Keys)
            {
                RebuildMissing(animal, ArtPath(animal));
            }
            ConfigureImport(Back, reference);
            foreach (string animal in AnimalStems.Keys)
            {
                ConfigureImport(ArtPath(animal), reference);
            }
            AssignCardData(fresh);
            AssignDeck();
            UpdatePrefab();
        }

        private static void EnsureCard(string assetName, CardKind kind, string ru, string en, Color background)
        {
            string path = ToolPaths.Cards + "/" + assetName + ".asset";
            if (AssetDatabase.LoadAssetAtPath<CardData>(path) != null)
            {
                return;
            }
            CardData card = ScriptableObject.CreateInstance<CardData>();
            AssetDatabase.CreateAsset(card, path);
            SerializedObject serialized = new SerializedObject(card);
            serialized.FindProperty("kind").intValue = (int)kind;
            serialized.FindProperty("displayName.ru").stringValue = ru;
            serialized.FindProperty("displayName.en").stringValue = en;
            serialized.FindProperty("displayName.isPlaceholder").boolValue = true;
            serialized.FindProperty("backgroundColor").colorValue = background;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(card);
            Debug.Log("CardArtTool: created " + path);
        }

        private static void AssignDeck()
        {
            List<CardData> animals = new List<CardData>();
            CardData chameleon = null;
            foreach (string guid in AssetDatabase.FindAssets("t:CardData", new[] { ToolPaths.Cards }))
            {
                CardData card = AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(guid));
                SceneEdit.ClearMissing(card, "faceSprite");
                if (card.Kind == CardKind.Chameleon)
                {
                    chameleon = card;
                }
                else
                {
                    animals.Add(card);
                }
            }
            animals.Sort((a, b) => a.Kind.CompareTo(b.Kind));
            GameSettings settings = SceneEdit.Asset<GameSettings>(ToolPaths.Settings);
            if (settings == null)
            {
                return;
            }
            SceneEdit.Refs(settings, "animals", animals.ConvertAll(card => (Object)card));
            SceneEdit.Ref(settings, "chameleon", chameleon);
        }

        public static bool IsDroppedSource(string path)
        {
            if (Path.GetExtension(path).ToLowerInvariant() != ".png" || Path.GetDirectoryName(path).Replace('\\', '/') != "Assets")
            {
                return false;
            }
            string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            return Matches(name, BackStems) || name.StartsWith("карт");
        }

        private static string ArtPath(string animal)
        {
            return Folder + "/Карта_" + animal + ".png";
        }

        private static string KeptSourcePath(string key)
        {
            return SourceFolder + "/Карта_" + key + "_Исходник.png";
        }

        private static Dictionary<string, string> FindDroppedSources()
        {
            Dictionary<string, string> result = new Dictionary<string, string>();
            foreach (string file in Directory.GetFiles("Assets"))
            {
                string path = "Assets/" + Path.GetFileName(file);
                if (!IsDroppedSource(path))
                {
                    continue;
                }
                string name = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                if (Matches(name, BackStems))
                {
                    result[BackKey] = path;
                    continue;
                }
                string stripped = name.Replace("карта", string.Empty).Replace("верюневерю", string.Empty);
                string animal = null;
                foreach (KeyValuePair<string, string[]> pair in AnimalStems)
                {
                    if (Matches(stripped, pair.Value))
                    {
                        animal = pair.Key;
                        break;
                    }
                }
                if (animal == null)
                {
                    Debug.LogWarning("CardArtTool: no card for the animal in " + path + ", add it to AnimalStems or a new CardKind");
                    continue;
                }
                result[animal] = path;
            }
            return result;
        }

        private static bool Matches(string name, string[] stems)
        {
            foreach (string stem in stems)
            {
                if (name.Contains(stem))
                {
                    return true;
                }
            }
            return false;
        }

        private static void RebuildMissing(string key, string target)
        {
            string kept = KeptSourcePath(key);
            if (!File.Exists(target) && File.Exists(kept))
            {
                CardArtCrop.Build(kept, target);
            }
        }

        private static void Keep(string sourcePath, string keptPath)
        {
            if (File.Exists(keptPath))
            {
                AssetDatabase.DeleteAsset(keptPath);
            }
            string error = AssetDatabase.MoveAsset(sourcePath, keptPath);
            if (!string.IsNullOrEmpty(error))
            {
                Debug.LogWarning("CardArtTool: " + error);
            }
        }

        private static void ConfigureImport(string path, Sprite reference)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return;
            }
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            Vector2 size = reference.bounds.size;
            float pixelsPerUnit = Mathf.Max(width / size.x, height / size.y);
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (IsImportReady(importer, settings, pixelsPerUnit))
            {
                return;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = MaxTextureSize;
            importer.SaveAndReimport();
            Debug.Log($"CardArtTool: import settings applied to {path}, {pixelsPerUnit:0.##} px per unit");
        }

        private static bool IsImportReady(TextureImporter importer, TextureImporterSettings settings, float pixelsPerUnit)
        {
            return importer.textureType == TextureImporterType.Sprite
                && importer.spriteImportMode == SpriteImportMode.Single
                && Mathf.Abs(importer.spritePixelsPerUnit - pixelsPerUnit) < 0.01f
                && settings.spriteAlignment == (int)SpriteAlignment.Center
                && importer.alphaIsTransparency
                && importer.mipmapEnabled
                && importer.filterMode == FilterMode.Trilinear
                && importer.wrapMode == TextureWrapMode.Clamp
                && importer.textureCompression == TextureImporterCompression.CompressedHQ
                && importer.maxTextureSize >= MaxTextureSize;
        }

        private static void AssignCardData(HashSet<string> fresh)
        {
            foreach (string animal in AnimalStems.Keys)
            {
                CardData card = AssetDatabase.LoadAssetAtPath<CardData>(ToolPaths.Cards + "/" + animal + ".asset");
                Sprite art = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath(animal));
                if (card == null || art == null)
                {
                    continue;
                }
                SerializedObject serialized = new SerializedObject(card);
                SerializedProperty property = serialized.FindProperty("cardArt");
                if (property.objectReferenceValue != null && !fresh.Contains(animal))
                {
                    continue;
                }
                if (property.objectReferenceValue == art)
                {
                    continue;
                }
                Undo.RecordObject(card, "Card art");
                property.objectReferenceValue = art;
                serialized.ApplyModifiedProperties();
                EditorUtility.SetDirty(card);
                Debug.Log($"CardArtTool: {animal} uses {ArtPath(animal)}");
            }
        }

        private static void UpdatePrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(ToolPaths.CardPrefab);
            bool changed = EnsureArtRenderer(root);
            Transform image = root.transform.Find("Визуал/Лицо/Изображение");
            changed |= image != null && SceneEdit.ClearMissing(image.GetComponent<SpriteRenderer>(), "m_Sprite");
            Sprite back = AssetDatabase.LoadAssetAtPath<Sprite>(Back);
            Transform backObject = root.transform.Find("Визуал/Рубашка");
            SpriteRenderer backRenderer = backObject != null ? backObject.GetComponent<SpriteRenderer>() : null;
            if (back != null && backRenderer != null && backRenderer.sprite == null)
            {
                backRenderer.sprite = back;
                changed = true;
            }
            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, ToolPaths.CardPrefab);
                Debug.Log("CardArtTool: card prefab updated");
            }
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static bool EnsureArtRenderer(GameObject root)
        {
            CardView view = root.GetComponent<CardView>();
            Transform face = root.transform.Find("Визуал/Лицо");
            Transform image = face != null ? face.Find("Изображение") : null;
            if (view == null || face == null || image == null)
            {
                Debug.LogError("CardArtTool: card prefab has no Визуал/Лицо/Изображение");
                return false;
            }
            bool changed = false;
            GameObject artObject = SceneEdit.EnsureChild(face.gameObject, "Рисунок", out bool wasCreated);
            SpriteRenderer art = artObject.GetComponent<SpriteRenderer>();
            if (art == null)
            {
                art = artObject.AddComponent<SpriteRenderer>();
                wasCreated = true;
            }
            if (wasCreated)
            {
                SpriteRenderer imageRenderer = image.GetComponent<SpriteRenderer>();
                artObject.transform.localPosition = Vector3.zero;
                artObject.transform.localRotation = Quaternion.identity;
                artObject.transform.localScale = Vector3.one;
                artObject.transform.SetSiblingIndex(image.GetSiblingIndex() + 1);
                art.sharedMaterial = imageRenderer.sharedMaterial;
                art.sortingLayerID = imageRenderer.sortingLayerID;
                art.sortingOrder = imageRenderer.sortingOrder;
                art.enabled = false;
                changed = true;
            }
            SerializedObject serialized = new SerializedObject(view);
            SerializedProperty property = serialized.FindProperty("artRenderer");
            if (property.objectReferenceValue != art)
            {
                property.objectReferenceValue = art;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
            return changed;
        }
    }
}
