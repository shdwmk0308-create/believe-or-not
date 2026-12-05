using LieGame.Game;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.EditorTools
{
    public static class UiBuild
    {
        public static TMP_Text CreateText(GameObject gameObject, UiStyle style, float size, TextAlignmentOptions alignment, bool hasOutline = false)
        {
            TextMeshProUGUI text = SceneEdit.Get<TextMeshProUGUI>(gameObject);
            Undo.RecordObject(text, "Text");
            text.font = style.Font;
            text.fontSharedMaterial = hasOutline && style.OutlineMaterial != null ? style.OutlineMaterial : style.FontMaterial;
            text.fontSize = size;
            text.color = style.TextColor;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            EditorUtility.SetDirty(text);
            return text;
        }

        public static Image CreatePanel(GameObject gameObject, UiStyle style)
        {
            Image image = SceneEdit.Get<Image>(gameObject);
            Undo.RecordObject(image, "Panel");
            image.sprite = style.PanelSprite;
            image.type = style.PanelType;
            image.color = style.PanelColor;
            EditorUtility.SetDirty(image);
            return image;
        }

        public static GameObject CreateButton(GameObject parent, string name, string textId, DialogueHub hub, UiStyle style, Vector2 size, float fontSize = -1f)
        {
            GameObject gameObject = SceneEdit.EnsureChild(parent, name, out bool wasCreated);
            Image image = SceneEdit.Get<Image>(gameObject);
            Button button = SceneEdit.Get<Button>(gameObject);
            CanvasGroup group = SceneEdit.Get<CanvasGroup>(gameObject);
            ButtonFeedback feedback = SceneEdit.Get<ButtonFeedback>(gameObject);
            if (wasCreated)
            {
                image.sprite = style.ButtonSprite;
                image.type = style.ButtonType;
                image.color = style.ButtonColor;
                button.colors = style.ButtonColors;
                button.targetGraphic = image;
                gameObject.GetComponent<RectTransform>().sizeDelta = size;
            }
            SceneEdit.Ref(feedback, "button", button);
            SceneEdit.Ref(feedback, "group", group);
            GameObject label = SceneEdit.EnsureChild(gameObject, "Текст", out bool wasLabelCreated);
            if (wasLabelCreated)
            {
                SceneEdit.Stretch(label, 8f);
                CreateText(label, style, fontSize > 0f ? fontSize : style.ButtonFontSize, TextAlignmentOptions.Center);
                TMP_Text labelText = label.GetComponent<TMP_Text>();
                labelText.enableAutoSizing = true;
                labelText.fontSizeMin = 18f;
                labelText.fontSizeMax = fontSize > 0f ? fontSize : style.ButtonFontSize;
                labelText.color = style.ButtonTextColor;
            }
            if (!string.IsNullOrEmpty(textId))
            {
                SceneEdit.Label(label, textId, hub);
            }
            return gameObject;
        }

        public static GameObject CreateSlider(GameObject parent, string name, Vector2 size)
        {
            GameObject existing = SceneEdit.Child(parent, name);
            if (existing != null)
            {
                return existing;
            }
            GameObject slider = DefaultControls.CreateSlider(Resources());
            Undo.RegisterCreatedObjectUndo(slider, "Slider");
            slider.name = name;
            slider.transform.SetParent(parent.transform, false);
            slider.GetComponent<RectTransform>().sizeDelta = size;
            Image fill = slider.transform.Find("Fill Area/Fill").GetComponent<Image>();
            fill.color = new Color(0.95f, 0.65f, 0.75f, 1f);
            Image background = slider.transform.Find("Background").GetComponent<Image>();
            background.color = new Color(1f, 1f, 1f, 0.25f);
            return slider;
        }

        public static GameObject CreateToggle(GameObject parent, string name)
        {
            GameObject existing = SceneEdit.Child(parent, name);
            if (existing != null)
            {
                return existing;
            }
            GameObject toggle = DefaultControls.CreateToggle(Resources());
            Undo.RegisterCreatedObjectUndo(toggle, "Toggle");
            toggle.name = name;
            toggle.transform.SetParent(parent.transform, false);
            Transform legacyLabel = toggle.transform.Find("Label");
            if (legacyLabel != null)
            {
                Object.DestroyImmediate(legacyLabel.gameObject);
            }
            RectTransform rect = toggle.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(48f, 48f);
            RectTransform background = (RectTransform)toggle.transform.Find("Background");
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = Vector2.zero;
            background.offsetMax = Vector2.zero;
            RectTransform check = (RectTransform)background.Find("Checkmark");
            check.anchorMin = Vector2.zero;
            check.anchorMax = Vector2.one;
            check.offsetMin = new Vector2(4f, 4f);
            check.offsetMax = new Vector2(-4f, -4f);
            check.GetComponent<Image>().color = new Color(0.95f, 0.65f, 0.75f, 1f);
            return toggle;
        }

        public static GameObject CreateScrollbar(GameObject parent, string name)
        {
            GameObject existing = SceneEdit.Child(parent, name);
            if (existing != null)
            {
                return existing;
            }
            GameObject bar = DefaultControls.CreateScrollbar(Resources());
            Undo.RegisterCreatedObjectUndo(bar, "Scrollbar");
            bar.name = name;
            bar.transform.SetParent(parent.transform, false);
            UnityEngine.UI.Scrollbar scrollbar = bar.GetComponent<UnityEngine.UI.Scrollbar>();
            scrollbar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
            bar.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            return bar;
        }

        private static DefaultControls.Resources Resources()
        {
            return new DefaultControls.Resources
            {
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
                knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
                checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
                dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
                mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd")
            };
        }
    }
}
