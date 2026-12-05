using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace LieGame.EditorTools
{
    public static class FontTool
    {
        public const string FontCharacters = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюяABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?…—–-+−×«»“”„\"'’()[]{}/\\%#№@&*=<>_~|^$€";

        public static void EnsureFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ToolPaths.Font);
            if (font == null)
            {
                font = CreateFont();
            }
            if (AssetDatabase.LoadAssetAtPath<Material>(ToolPaths.FontOutline) == null)
            {
                CreateOutline(font);
            }
            TMP_Settings settings = Resources.Load<TMP_Settings>("TMP Settings");
            if (settings != null)
            {
                SceneEdit.Ref(settings, "m_defaultFontAsset", font, true);
            }
        }

        public static void ApplyFont(GameObject root, TMP_FontAsset font, Material outline)
        {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                Material current = text.fontSharedMaterial;
                bool wasOutline = current != null && (current.name.Contains("Outline") || current.name.Contains("Контур"));
                if (text.font == font && text.fontSharedMaterial == (wasOutline ? outline : font.material))
                {
                    continue;
                }
                Undo.RecordObject(text, "Font");
                text.font = font;
                text.fontSharedMaterial = wasOutline && outline != null ? outline : font.material;
                EditorUtility.SetDirty(text);
            }
        }

        public static void ApplyFontToPrefab(string path, TMP_FontAsset font, Material outline)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            ApplyFont(root, font, outline);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static TMP_FontAsset CreateFont()
        {
            Font source = SceneEdit.Asset<Font>(ToolPaths.SourceFont);
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            font.name = "Основной SDF";
            AssetDatabase.CreateAsset(font, ToolPaths.Font);
            font.atlasTextures[0].name = "Основной SDF Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            font.material.name = "Основной SDF Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            font.TryAddCharacters(FontCharacters, out string missing);
            if (!string.IsNullOrEmpty(missing))
            {
                Debug.LogWarning("Font is missing characters: " + missing);
            }
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            Debug.Log("Created font " + ToolPaths.Font);
            return font;
        }

        private static void CreateOutline(TMP_FontAsset font)
        {
            Material outline = new Material(font.material);
            Material reference = AssetDatabase.LoadAssetAtPath<Material>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Outline.mat");
            outline.EnableKeyword("OUTLINE_ON");
            outline.SetFloat("_OutlineWidth", reference != null ? reference.GetFloat("_OutlineWidth") : 0.1f);
            outline.SetColor("_OutlineColor", reference != null ? reference.GetColor("_OutlineColor") : Color.black);
            outline.SetFloat("_FaceDilate", reference != null ? reference.GetFloat("_FaceDilate") : 0.1f);
            outline.name = "Основной SDF - Контур";
            AssetDatabase.CreateAsset(outline, ToolPaths.FontOutline);
            Debug.Log("Created " + ToolPaths.FontOutline);
        }
    }
}
