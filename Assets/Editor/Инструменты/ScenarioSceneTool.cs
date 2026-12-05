using LieGame.Game;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.EditorTools
{
    public static class ScenarioSceneTool
    {
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);

        public static DialogueBox EnsureDialogueBox(GameObject ui, UiStyle style)
        {
            GameObject root = SceneEdit.EnsureChild(ui, "Разговор", out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Stretch(root);
                GameObject pauseButton = SceneEdit.Child(ui, "КнопкаПауза");
                if (pauseButton != null)
                {
                    root.transform.SetSiblingIndex(pauseButton.transform.GetSiblingIndex());
                }
            }
            CanvasGroup group = SceneEdit.Get<CanvasGroup>(root);
            if (wasCreated)
            {
                MenuBuild.Hide(group);
            }
            Button catcher = Catcher(root);
            GameObject panel = SceneEdit.EnsureChild(root, "Панель", out bool wasPanelCreated);
            if (wasPanelCreated)
            {
                SceneEdit.Rect(panel, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 24f), new Vector2(1000f, 196f));
                Image image = UiBuild.CreatePanel(panel, style);
                image.raycastTarget = true;
            }
            GameObject plate = EnsureNamePlate(panel, style, out TMP_Text speaker);
            TMP_Text text = EnsureDialogueText(panel, style);
            CanvasGroup hint = Hint(panel, new Vector2(1f, 0f), new Vector2(-20f, 16f), 34f);
            DialogueBox box = SceneEdit.Get<DialogueBox>(root);
            SceneEdit.Ref(box, "group", group);
            SceneEdit.Ref(box, "namePlate", plate.GetComponent<CanvasGroup>());
            SceneEdit.Ref(box, "speakerLabel", speaker);
            SceneEdit.Ref(box, "textLabel", text);
            SceneEdit.Ref(box, "continueHint", hint);
            SceneEdit.Ref(box, "clickCatcher", catcher);
            return box;
        }

        public static EpilogueScreen EnsureEpilogue(GameObject ui, DialogueHub hub, UiStyle style)
        {
            GameObject root = SceneEdit.EnsureChild(ui, "Эпилог", out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Stretch(root);
                Image image = SceneEdit.Get<Image>(root);
                image.color = Color.black;
                image.raycastTarget = true;
            }
            CanvasGroup group = SceneEdit.Get<CanvasGroup>(root);
            if (wasCreated)
            {
                MenuBuild.Hide(group);
            }
            Button catcher = Catcher(root);
            GameObject text = SceneEdit.EnsureChild(root, "Текст", out bool wasTextCreated);
            if (wasTextCreated)
            {
                SceneEdit.Rect(text, MenuBuild.Center, MenuBuild.Center, MenuBuild.Center, new Vector2(0f, 60f), new Vector2(1300f, 760f));
                TMP_Text label = UiBuild.CreateText(text, style, 38f, TextAlignmentOptions.TopLeft);
                label.lineSpacing = 12f;
                label.color = new Color(0.86f, 0.86f, 0.9f, 1f);
            }
            CanvasGroup hint = Hint(root, new Vector2(1f, 0f), new Vector2(-70f, 70f), 40f);
            GameObject buttons = EnsureEpilogueButtons(root);
            CanvasGroup buttonsGroup = buttons.GetComponent<CanvasGroup>();
            Vector2 size = new Vector2(380f, 80f);
            GameObject menu = MenuBuild.MakeButton(buttons, "КнопкаВМеню", UiTextIds.ToMenuButton, hub, style, new Vector2(-210f, 0f), size, 38f);
            GameObject restart = MenuBuild.MakeButton(buttons, "КнопкаЗаново", UiTextIds.RestartButton, hub, style, new Vector2(210f, 0f), size, 38f);
            EpilogueScreen screen = SceneEdit.Get<EpilogueScreen>(root);
            SceneEdit.Ref(screen, "group", group);
            SceneEdit.Ref(screen, "textLabel", text.GetComponent<TMP_Text>());
            SceneEdit.Ref(screen, "continueHint", hint);
            SceneEdit.Ref(screen, "clickCatcher", catcher);
            SceneEdit.Ref(screen, "buttonsGroup", buttonsGroup);
            SceneEdit.Ref(screen, "restartButton", restart.GetComponent<Button>());
            SceneEdit.Ref(screen, "menuButton", menu.GetComponent<Button>());
            return screen;
        }

        private static GameObject EnsureNamePlate(GameObject panel, UiStyle style, out TMP_Text speaker)
        {
            GameObject plate = SceneEdit.EnsureChild(panel, "Имя", out bool wasPlateCreated);
            if (wasPlateCreated)
            {
                Vector2 topLeft = new Vector2(0f, 1f);
                SceneEdit.Rect(plate, topLeft, topLeft, Vector2.zero, new Vector2(24f, -6f), new Vector2(240f, 50f));
                UiBuild.CreatePanel(plate, style);
            }
            SceneEdit.Get<CanvasGroup>(plate);
            GameObject speakerObject = SceneEdit.EnsureChild(plate, "Текст", out bool wasSpeakerCreated);
            if (wasSpeakerCreated)
            {
                SceneEdit.Stretch(speakerObject, 6f);
                UiBuild.CreateText(speakerObject, style, 32f, TextAlignmentOptions.Center, true);
            }
            speaker = speakerObject.GetComponent<TMP_Text>();
            return plate;
        }

        private static TMP_Text EnsureDialogueText(GameObject panel, UiStyle style)
        {
            GameObject text = SceneEdit.EnsureChild(panel, "Текст", out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Rect(text, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(-76f, -64f));
                TMP_Text label = UiBuild.CreateText(text, style, 34f, TextAlignmentOptions.TopLeft);
                label.enableAutoSizing = true;
                label.fontSizeMin = 24f;
                label.fontSizeMax = 34f;
            }
            return text.GetComponent<TMP_Text>();
        }

        private static GameObject EnsureEpilogueButtons(GameObject root)
        {
            GameObject buttons = SceneEdit.EnsureChild(root, "Кнопки", out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Rect(buttons, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 70f), new Vector2(900f, 100f));
            }
            CanvasGroup group = SceneEdit.Get<CanvasGroup>(buttons);
            if (wasCreated)
            {
                MenuBuild.Hide(group);
            }
            return buttons;
        }

        private static Button Catcher(GameObject root)
        {
            GameObject gameObject = SceneEdit.EnsureChild(root, "Ловушка", out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Stretch(gameObject);
                gameObject.transform.SetSiblingIndex(0);
                Image image = SceneEdit.Get<Image>(gameObject);
                image.color = new Color(0f, 0f, 0f, 0f);
                image.raycastTarget = true;
            }
            Button button = SceneEdit.Get<Button>(gameObject);
            if (wasCreated)
            {
                button.transition = Selectable.Transition.None;
                Navigation navigation = button.navigation;
                navigation.mode = Navigation.Mode.None;
                button.navigation = navigation;
                button.targetGraphic = gameObject.GetComponent<Image>();
                EditorUtility.SetDirty(button);
            }
            return button;
        }

        private static CanvasGroup Hint(GameObject parent, Vector2 anchor, Vector2 position, float size)
        {
            GameObject gameObject = SceneEdit.EnsureChild(parent, "Дальше", out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Rect(gameObject, anchor, anchor, anchor, position, new Vector2(size, size));
                Image image = SceneEdit.Get<Image>(gameObject);
                image.sprite = SceneEdit.Asset<Sprite>(ToolPaths.ContinueArrow);
                image.color = Color.white;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            CanvasGroup group = SceneEdit.Get<CanvasGroup>(gameObject);
            if (wasCreated)
            {
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
            }
            return group;
        }
    }
}
