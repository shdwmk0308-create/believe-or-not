using LieGame.Game;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LieGame.EditorTools
{
    public sealed class UiStyle
    {
        public Sprite ButtonSprite;
        public Image.Type ButtonType;
        public Color ButtonColor = Color.white;
        public ColorBlock ButtonColors = ColorBlock.defaultColorBlock;
        public Sprite PanelSprite;
        public Image.Type PanelType;
        public Color PanelColor = new Color(0f, 0f, 0f, 0.8f);
        public TMP_FontAsset Font;
        public Material FontMaterial;
        public Material OutlineMaterial;
        public Color TextColor = Color.white;
        public Color ButtonTextColor = Color.black;
        public float ButtonFontSize = 40f;
        public Sprite Knob;
        public Sprite Checkmark;

        public static UiStyle FromGameScene(Scene game)
        {
            UiStyle style = new UiStyle();
            style.ReadButton(SceneEdit.Find(game, "Интерфейс/ЭкранПоражения/КнопкаЗаново"));
            style.ReadPanel(SceneEdit.Find(game, "Интерфейс/ПанельВердикта"));
            style.Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ToolPaths.Font);
            style.FontMaterial = style.Font != null ? style.Font.material : null;
            style.OutlineMaterial = AssetDatabase.LoadAssetAtPath<Material>(ToolPaths.FontOutline);
            style.Knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            style.Checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
            if (style.ButtonSprite == null)
            {
                style.ButtonSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                style.ButtonType = Image.Type.Sliced;
            }
            if (style.PanelSprite == null)
            {
                style.PanelSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
                style.PanelType = Image.Type.Sliced;
            }
            Palette palette = PaletteTool.EnsurePalette();
            style.ButtonColor = palette.Get(PaletteRole.Text);
            style.ButtonTextColor = palette.Get(PaletteRole.Background);
            style.PanelColor = palette.Get(PaletteRole.Background, 0.94f);
            style.TextColor = palette.Get(PaletteRole.Text);
            return style;
        }

        private void ReadButton(GameObject button)
        {
            if (button == null)
            {
                return;
            }
            Image image = button.GetComponent<Image>();
            ButtonSprite = image.sprite;
            ButtonType = image.type;
            ButtonColor = image.color;
            ButtonColors = button.GetComponent<Button>().colors;
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                ButtonTextColor = text.color;
                ButtonFontSize = text.fontSize;
            }
        }

        private void ReadPanel(GameObject panel)
        {
            if (panel == null)
            {
                return;
            }
            Image image = panel.GetComponent<Image>();
            PanelSprite = image.sprite;
            PanelType = image.type;
            PanelColor = new Color(image.color.r, image.color.g, image.color.b, Mathf.Max(image.color.a, 0.94f));
            TMP_Text title = panel.GetComponentInChildren<TMP_Text>(true);
            if (title != null)
            {
                TextColor = new Color(title.color.r, title.color.g, title.color.b, 1f);
            }
        }
    }
}
