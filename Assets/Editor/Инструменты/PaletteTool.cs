using LieGame.Game;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LieGame.EditorTools
{
    public static class PaletteTool
    {
        public static Palette EnsurePalette()
        {
            Palette palette = AssetDatabase.LoadAssetAtPath<Palette>(ToolPaths.Palette);
            if (palette != null)
            {
                return palette;
            }
            palette = ScriptableObject.CreateInstance<Palette>();
            palette.Set(PaletteRole.Background, new Color(0.07f, 0.065f, 0.09f, 1f));
            palette.Set(PaletteRole.Table, new Color(0.24f, 0.16f, 0.12f, 1f));
            palette.Set(PaletteRole.Gold, new Color(0.96f, 0.78f, 0.38f, 1f));
            palette.Set(PaletteRole.Red, new Color(0.86f, 0.3f, 0.28f, 1f));
            palette.Set(PaletteRole.Teal, new Color(0.35f, 0.76f, 0.7f, 1f));
            palette.Set(PaletteRole.Text, new Color(0.97f, 0.94f, 0.88f, 1f));
            palette.Set(PaletteRole.TextSecondary, new Color(0.62f, 0.57f, 0.58f, 1f));
            AssetDatabase.CreateAsset(palette, ToolPaths.Palette);
            Debug.Log("Created " + ToolPaths.Palette);
            return palette;
        }

        public static int ApplyToScene(Scene scene, Palette palette)
        {
            int painted = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
                {
                    if (IsUi(graphic) && Paint(graphic, palette))
                    {
                        painted++;
                    }
                }
                ApplyToComponents(root, palette);
            }
            return painted;
        }

        public static void ApplyToPrefab(string path, Palette palette)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            ApplyToComponents(root, palette);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static bool IsUi(Graphic graphic)
        {
            return graphic.GetComponentInParent<Canvas>(true) != null;
        }

        private static bool IsArt(Graphic graphic)
        {
            if (graphic is TMP_Text)
            {
                return false;
            }
            Image image = graphic as Image;
            if (image == null || image.sprite == null)
            {
                return false;
            }
            string path = AssetDatabase.GetAssetPath(image.sprite);
            bool isBuiltIn = string.IsNullOrEmpty(path) || path.StartsWith("Resources/");
            Color color = graphic.color;
            return !isBuiltIn && color.r > 0.99f && color.g > 0.99f && color.b > 0.99f;
        }

        private static bool Paint(Graphic graphic, Palette palette)
        {
            PaletteColor marker = graphic.GetComponent<PaletteColor>();
            if (marker == null)
            {
                if (IsArt(graphic))
                {
                    return false;
                }
                marker = Undo.AddComponent<PaletteColor>(graphic.gameObject);
                marker.SetRole(palette.Nearest(graphic.color));
                EditorUtility.SetDirty(marker);
            }
            Color target = palette.Get(marker.Role, graphic.color.a);
            if (graphic.color == target)
            {
                return false;
            }
            Undo.RecordObject(graphic, "Palette");
            graphic.color = target;
            EditorUtility.SetDirty(graphic);
            return true;
        }

        private static void ApplyToComponents(GameObject root, Palette palette)
        {
            ColorsAll<HealthBarView>(root, palette, ("flashColor", PaletteRole.Text, 0.85f), ("healthyColor", PaletteRole.Teal, 1f), ("warningColor", PaletteRole.Gold, 1f), ("dangerColor", PaletteRole.Red, 1f));
            ColorsAll<TrustIndicatorView>(root, palette, ("lowColor", PaletteRole.TextSecondary, 1f), ("neutralColor", PaletteRole.Text, 1f), ("highColor", PaletteRole.Gold, 1f));
            ColorsAll<RoundIndicatorView>(root, palette, ("wonColor", PaletteRole.Gold, 1f), ("emptyColor", PaletteRole.Text, 0.25f));
            ColorsAll<DamagePopupView>(root, palette, ("damageColor", PaletteRole.Gold, 1f), ("criticalColor", PaletteRole.Red, 1f), ("healColor", PaletteRole.Teal, 1f), ("trustUpColor", PaletteRole.Gold, 1f), ("trustDownColor", PaletteRole.TextSecondary, 1f));
            ColorsAll<GirlQuestionPanel>(root, palette, ("correctColor", PaletteRole.Teal, 1f), ("wrongColor", PaletteRole.Red, 1f), ("healTextColor", PaletteRole.Teal, 1f), ("damageTextColor", PaletteRole.Red, 1f));
            ColorsAll<MemoriesPanel>(root, palette, ("unlockedColor", PaletteRole.Text, 1f), ("lockedColor", PaletteRole.TextSecondary, 0.6f));
            ColorsAll<UiSparkles>(root, palette, ("color", PaletteRole.Gold, 1f));
            ColorsAll<ButtonFeedback>(root, palette, ("hoverTint", PaletteRole.Gold, 1f));
            foreach (CardView view in root.GetComponentsInChildren<CardView>(true))
            {
                Color red = palette.Get(PaletteRole.Red);
                Colors(view, palette, ("selectedColor", PaletteRole.Teal, 1f), ("matchColor", PaletteRole.Teal, 1f), ("mismatchColor", PaletteRole.Red, 1f));
                SerializedObject serialized = new SerializedObject(view);
                SerializedProperty tint = serialized.FindProperty("mismatchTint");
                if (tint != null)
                {
                    tint.colorValue = Color.Lerp(Color.white, red, 0.5f);
                    serialized.ApplyModifiedProperties();
                }
            }
        }

        private static void ColorsAll<T>(GameObject root, Palette palette, params (string field, PaletteRole role, float alpha)[] fields) where T : Component
        {
            foreach (T view in root.GetComponentsInChildren<T>(true))
            {
                Colors(view, palette, fields);
            }
        }

        private static void Colors(Object target, Palette palette, params (string field, PaletteRole role, float alpha)[] fields)
        {
            SerializedObject serialized = new SerializedObject(target);
            foreach ((string field, PaletteRole role, float alpha) in fields)
            {
                SerializedProperty property = serialized.FindProperty(field);
                if (property == null)
                {
                    Debug.LogWarning($"PaletteTool: {target.GetType().Name} has no color field '{field}'");
                    continue;
                }
                property.colorValue = palette.Get(role, alpha);
            }
            if (serialized.ApplyModifiedProperties())
            {
                EditorUtility.SetDirty(target);
            }
        }
    }
}
