using LieGame.Game;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.EditorTools
{
    public static class MenuBuild
    {
        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 Top = new Vector2(0.5f, 1f);

        public static GameObject BuildPanel(GameObject parent, string name, Vector2 size, UiStyle style, out bool wasCreated)
        {
            GameObject panel = SceneEdit.EnsureChild(parent, name, out wasCreated);
            if (wasCreated)
            {
                SceneEdit.Rect(panel, Center, Center, Center, Vector2.zero, size);
                UiBuild.CreatePanel(panel, style);
                CanvasGroup group = SceneEdit.Get<CanvasGroup>(panel);
                Hide(group);
            }
            SceneEdit.Get<CanvasGroup>(panel);
            return panel;
        }

        public static void Hide(CanvasGroup group)
        {
            Undo.RecordObject(group, "Hide");
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        public static MenuPanel BuildMenuPanel(GameObject panel, Selectable first, Button back)
        {
            MenuPanel menu = SceneEdit.Get<MenuPanel>(panel);
            SceneEdit.Ref(menu, "group", panel.GetComponent<CanvasGroup>());
            SceneEdit.Ref(menu, "firstSelected", first);
            if (back != null)
            {
                SceneEdit.Ref(menu, "backButton", back);
            }
            SceneEdit.Ref(menu, "content", panel.GetComponent<RectTransform>());
            return menu;
        }

        public static TMP_Text Title(GameObject panel, string id, DialogueHub hub, UiStyle style, float y = -46f, float size = 56f)
        {
            GameObject title = SceneEdit.EnsureChild(panel, "Заголовок", out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Rect(title, Top, Top, Center, new Vector2(0f, y), new Vector2(-60f, 80f));
                RectTransform rect = title.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                UiBuild.CreateText(title, style, size, TextAlignmentOptions.Center, true);
            }
            SceneEdit.Label(title, id, hub);
            return title.GetComponent<TMP_Text>();
        }

        public static GameObject MakeButton(GameObject parent, string name, string id, DialogueHub hub, UiStyle style, Vector2 position, Vector2 size, float fontSize = -1f)
        {
            bool didExist = SceneEdit.Child(parent, name) != null;
            GameObject button = UiBuild.CreateButton(parent, name, id, hub, style, size, fontSize);
            if (!didExist)
            {
                SceneEdit.Rect(button, Center, Center, Center, position, size);
            }
            return button;
        }

        public static TMP_Text Caption(GameObject parent, string name, string id, DialogueHub hub, UiStyle style, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
        {
            GameObject gameObject = SceneEdit.EnsureChild(parent, name, out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Rect(gameObject, Center, Center, Center, position, size);
                UiBuild.CreateText(gameObject, style, fontSize, alignment);
            }
            if (!string.IsNullOrEmpty(id))
            {
                SceneEdit.Label(gameObject, id, hub);
            }
            return gameObject.GetComponent<TMP_Text>();
        }

        public static LanguagePanel BuildLanguagePanel(GameObject parent, DialogueHub hub, GameLanguage language, UiStyle style)
        {
            GameObject panel = BuildPanel(parent, "ПанельЯзыка", new Vector2(760f, 480f), style, out _);
            Title(panel, UiTextIds.LanguageTitle, hub, style);
            GameObject russian = MakeButton(panel, "КнопкаРусский", UiTextIds.LanguageRussian, hub, style, new Vector2(0f, 60f), new Vector2(560f, 110f), 50f);
            GameObject english = MakeButton(panel, "КнопкаEnglish", UiTextIds.LanguageEnglish, hub, style, new Vector2(0f, -70f), new Vector2(560f, 110f), 50f);
            GameObject back = MakeButton(panel, "КнопкаНазад", UiTextIds.BackButton, hub, style, new Vector2(0f, -185f), new Vector2(300f, 70f), 34f);
            MenuPanel menu = BuildMenuPanel(panel, russian.GetComponent<Button>(), back.GetComponent<Button>());
            LanguagePanel languagePanel = SceneEdit.Get<LanguagePanel>(panel);
            SceneEdit.Ref(languagePanel, "panel", menu);
            SceneEdit.Ref(languagePanel, "language", language);
            SceneEdit.Ref(languagePanel, "russianButton", russian.GetComponent<Button>());
            SceneEdit.Ref(languagePanel, "englishButton", english.GetComponent<Button>());
            SceneEdit.Ref(languagePanel, "russianFeedback", russian.GetComponent<ButtonFeedback>());
            SceneEdit.Ref(languagePanel, "englishFeedback", english.GetComponent<ButtonFeedback>());
            return languagePanel;
        }

        public static SettingsPanel BuildSettingsPanel(GameObject parent, DialogueHub hub, EffectsSettings effects, UiStyle style)
        {
            GameObject panel = BuildPanel(parent, "ПанельНастроек", new Vector2(880f, 640f), style, out _);
            Title(panel, UiTextIds.SettingsTitle, hub, style);
            bool wasSoundRemoved = RemoveSfxRow(panel);
            Slider music = SliderRow(panel, "СтрокаМузыка", UiTextIds.SettingsMusic, hub, style, 130f, 1f);
            Toggle flashes = ToggleRow(panel, "СтрокаВспышки", UiTextIds.SettingsReduceFlashes, hub, style, 30f);
            Slider shake = SliderRow(panel, "СтрокаТряска", UiTextIds.SettingsShake, hub, style, -70f, 2f);
            if (wasSoundRemoved)
            {
                MoveRow(music, 130f);
                MoveRow(flashes, 30f);
                MoveRow(shake, -70f);
            }
            GameObject back = MakeButton(panel, "КнопкаНазад", UiTextIds.BackButton, hub, style, new Vector2(0f, -245f), new Vector2(300f, 70f), 34f);
            MenuPanel menu = BuildMenuPanel(panel, music, back.GetComponent<Button>());
            SettingsPanel settings = SceneEdit.Get<SettingsPanel>(panel);
            SceneEdit.Ref(settings, "panel", menu);
            SceneEdit.Ref(settings, "effects", effects);
            SceneEdit.Ref(settings, "musicSlider", music);
            SceneEdit.Ref(settings, "reduceFlashesToggle", flashes);
            SceneEdit.Ref(settings, "shakeSlider", shake);
            return settings;
        }

        public static ConfirmDialog BuildConfirmDialog(GameObject parent, DialogueHub hub, UiStyle style)
        {
            GameObject panel = BuildPanel(parent, "Подтверждение", new Vector2(820f, 400f), style, out _);
            Caption(panel, "Текст", UiTextIds.ConfirmToMenu, hub, style, new Vector2(0f, 60f), new Vector2(720f, 190f), 38f, TextAlignmentOptions.Center);
            GameObject no = MakeButton(panel, "КнопкаНет", UiTextIds.ConfirmNo, hub, style, new Vector2(-180f, -120f), new Vector2(300f, 84f), 40f);
            GameObject yes = MakeButton(panel, "КнопкаДа", UiTextIds.ConfirmYes, hub, style, new Vector2(180f, -120f), new Vector2(300f, 84f), 40f);
            MenuPanel menu = BuildMenuPanel(panel, no.GetComponent<Button>(), null);
            ConfirmDialog dialog = SceneEdit.Get<ConfirmDialog>(panel);
            SceneEdit.Ref(dialog, "panel", menu);
            SceneEdit.Ref(dialog, "yesButton", yes.GetComponent<Button>());
            SceneEdit.Ref(dialog, "noButton", no.GetComponent<Button>());
            return dialog;
        }

        public static SceneLoader Loader(GameObject canvas)
        {
            GameObject fade = SceneEdit.EnsureChild(canvas, "ЗатемнениеПерехода", out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Stretch(fade);
                Image image = SceneEdit.Get<Image>(fade);
                image.color = Color.black;
                image.raycastTarget = true;
                Hide(SceneEdit.Get<CanvasGroup>(fade));
            }
            SceneLoader loader = SceneEdit.Get<SceneLoader>(fade);
            SceneEdit.Ref(loader, "fade", SceneEdit.Get<CanvasGroup>(fade));
            fade.transform.SetAsLastSibling();
            OwnLayer(fade, ViewTool.TransitionOrder);
            return loader;
        }

        public static void OwnLayer(GameObject gameObject, int sortingOrder)
        {
            Canvas canvas = SceneEdit.Get<Canvas>(gameObject);
            Undo.RecordObject(canvas, "Sorting");
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;
            EditorUtility.SetDirty(canvas);
            SceneEdit.Get<GraphicRaycaster>(gameObject);
        }

        private static bool RemoveSfxRow(GameObject panel)
        {
            GameObject row = SceneEdit.Child(panel, "СтрокаЭффекты");
            if (row == null)
            {
                return false;
            }
            Undo.DestroyObjectImmediate(row);
            Debug.Log("MenuBuild: effects volume row removed from " + panel.name);
            return true;
        }

        private static void MoveRow(Component control, float y)
        {
            RectTransform row = control.transform.parent as RectTransform;
            if (row == null)
            {
                return;
            }
            Undo.RecordObject(row, "Settings row");
            row.anchoredPosition = new Vector2(row.anchoredPosition.x, y);
            EditorUtility.SetDirty(row);
        }

        private static GameObject Row(GameObject panel, string name, string id, DialogueHub hub, UiStyle style, float y)
        {
            GameObject row = SceneEdit.EnsureChild(panel, name, out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Rect(row, Center, Center, Center, new Vector2(0f, y), new Vector2(780f, 70f));
            }
            GameObject label = SceneEdit.EnsureChild(row, "Подпись", out bool wasLabelCreated);
            if (wasLabelCreated)
            {
                SceneEdit.Rect(label, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(380f, 64f));
                UiBuild.CreateText(label, style, 34f, TextAlignmentOptions.MidlineLeft);
            }
            SceneEdit.Label(label, id, hub);
            return row;
        }

        private static Slider SliderRow(GameObject panel, string name, string id, DialogueHub hub, UiStyle style, float y, float max)
        {
            GameObject row = Row(panel, name, id, hub, style, y);
            bool didExist = SceneEdit.Child(row, "Ползунок") != null;
            GameObject slider = UiBuild.CreateSlider(row, "Ползунок", new Vector2(360f, 30f));
            if (!didExist)
            {
                SceneEdit.Rect(slider, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(360f, 30f));
                Slider component = slider.GetComponent<Slider>();
                component.minValue = 0f;
                component.maxValue = max;
                component.value = max * 0.5f;
            }
            return slider.GetComponent<Slider>();
        }

        private static Toggle ToggleRow(GameObject panel, string name, string id, DialogueHub hub, UiStyle style, float y)
        {
            GameObject row = Row(panel, name, id, hub, style, y);
            bool didExist = SceneEdit.Child(row, "Переключатель") != null;
            GameObject toggle = UiBuild.CreateToggle(row, "Переключатель");
            if (!didExist)
            {
                SceneEdit.Rect(toggle, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(52f, 52f));
            }
            return toggle.GetComponent<Toggle>();
        }
    }
}
