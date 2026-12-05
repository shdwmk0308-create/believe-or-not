using System.IO;
using LieGame.Game;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LieGame.EditorTools
{
    public static class MenuSceneTool
    {
        private sealed class MainMenuParts
        {
            public MenuPanel Main;
            public Button Play;
            public Button Memories;
            public Button Language;
            public Button Settings;
            public Button Exit;
            public LanguagePanel LanguagePanel;
            public SettingsPanel SettingsPanel;
            public MemoriesPanel MemoriesPanel;
        }

        public static void Apply()
        {
            Scene game = EditorSceneManager.OpenScene(ToolPaths.GameScene, OpenSceneMode.Single);
            SceneEdit.Find(game, SceneGroups.Light).SetActive(false);
            Scene menu = OpenMenuScene();
            UiStyle style = UiStyle.FromGameScene(game);
            DialogueHub hub = GameSceneTool.EnsureHub(menu);
            MenuRoomTool.EnsureCamera(menu);
            MenuRoomTool.EnsureLight(game, menu);
            MenuRoomTool.Clone(game, menu, SceneGroups.EventSystem);
            GameObject sound = MenuRoomTool.Clone(game, menu, SceneGroups.Sound);
            LampFlicker lamp = MenuRoomTool.EnsureRoom(game, menu);
            GameObject canvas = EnsureCanvas(game, menu);
            ViewTool.Apply(menu);
            MainMenuParts parts = EnsureInterface(game, canvas, hub, style);
            SceneLoader loader = MenuBuild.Loader(canvas);
            SceneEdit.Value(loader, "menuSceneIndex", 0);
            SceneEdit.Value(loader, "gameSceneIndex", 1);
            WireController(menu, hub, loader, sound, lamp, parts);
            SceneEdit.RemoveMissingScripts(menu);
            ApplyFont(menu);
            PaletteTool.ApplyToScene(menu, PaletteTool.EnsurePalette());
            SceneGroups.SortRoots(menu);
            SceneEdit.Save(menu);
            EditorSceneManager.CloseScene(game, true);
            Debug.Log("MenuSceneTool: scene saved " + ToolPaths.MenuScene);
        }

        private static Scene OpenMenuScene()
        {
            Scene menu;
            if (File.Exists(ToolPaths.MenuScene))
            {
                menu = EditorSceneManager.OpenScene(ToolPaths.MenuScene, OpenSceneMode.Additive);
            }
            else
            {
                menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                EditorSceneManager.SaveScene(menu, ToolPaths.MenuScene);
            }
            SceneManager.SetActiveScene(menu);
            return menu;
        }

        private static void WireController(Scene menu, DialogueHub hub, SceneLoader loader, GameObject sound, LampFlicker lamp, MainMenuParts parts)
        {
            GameObject controllerObject = SceneEdit.EnsurePath(menu, SceneGroups.Menu, out _);
            MainMenuController controller = SceneEdit.Get<MainMenuController>(controllerObject);
            SceneEdit.Ref(controller, "dialogues", hub, true);
            SceneEdit.Ref(controller, "settings", SceneEdit.Asset<GameSettings>(ToolPaths.Settings));
            SceneEdit.Ref(controller, "sceneLoader", loader, true);
            SceneEdit.Ref(controller, "audioManager", sound.GetComponent<AudioManager>(), true);
            SceneEdit.Ref(controller, "lamp", lamp, true);
            SceneEdit.Ref(controller, "mainButtons", parts.Main, true);
            SceneEdit.Ref(controller, "playButton", parts.Play, true);
            SceneEdit.Ref(controller, "memoriesButton", parts.Memories, true);
            SceneEdit.Ref(controller, "languageButton", parts.Language, true);
            SceneEdit.Ref(controller, "settingsButton", parts.Settings, true);
            SceneEdit.Ref(controller, "exitButton", parts.Exit, true);
            SceneEdit.Ref(controller, "languagePanel", parts.LanguagePanel, true);
            SceneEdit.Ref(controller, "settingsPanel", parts.SettingsPanel, true);
            SceneEdit.Ref(controller, "memoriesPanel", parts.MemoriesPanel, true);
        }

        private static void ApplyFont(Scene menu)
        {
            TMP_FontAsset font = SceneEdit.Asset<TMP_FontAsset>(ToolPaths.Font);
            Material outline = SceneEdit.Asset<Material>(ToolPaths.FontOutline);
            foreach (GameObject root in menu.GetRootGameObjects())
            {
                FontTool.ApplyFont(root, font, outline);
            }
        }

        private static GameObject EnsureCanvas(Scene game, Scene menu)
        {
            GameObject canvas = SceneEdit.Find(menu, "Интерфейс");
            if (canvas != null)
            {
                return canvas;
            }
            canvas = new GameObject("Интерфейс", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(canvas, menu);
            Undo.RegisterCreatedObjectUndo(canvas, "Canvas");
            canvas.layer = 5;
            Canvas component = canvas.AddComponent<Canvas>();
            component.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvas.AddComponent<CanvasScaler>();
            CanvasScaler source = SceneEdit.Find(game, "Интерфейс").GetComponent<CanvasScaler>();
            scaler.uiScaleMode = source.uiScaleMode;
            scaler.referenceResolution = source.referenceResolution;
            scaler.screenMatchMode = source.screenMatchMode;
            scaler.matchWidthOrHeight = source.matchWidthOrHeight;
            canvas.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static MainMenuParts EnsureInterface(Scene game, GameObject canvas, DialogueHub hub, UiStyle style)
        {
            EnsureVignette(game, canvas);
            EnsureLogo(canvas, hub, style);
            GameObject main = SceneEdit.EnsureChild(canvas, "ГлавныеКнопки", out bool wasMainCreated);
            Vector2 right = new Vector2(1f, 0.5f);
            if (wasMainCreated)
            {
                SceneEdit.Rect(main, right, right, right, new Vector2(-150f, -110f), new Vector2(480f, 520f));
                CanvasGroup group = SceneEdit.Get<CanvasGroup>(main);
                MenuBuild.Hide(group);
            }
            SceneEdit.Get<CanvasGroup>(main);
            Vector2 buttonSize = new Vector2(480f, 84f);
            Button play = MenuButton(main, "КнопкаИграть", UiTextIds.MenuPlay, hub, style, 0, buttonSize);
            Button memories = MenuButton(main, "КнопкаВоспоминания", UiTextIds.MenuMemories, hub, style, 1, buttonSize);
            Button language = MenuButton(main, "КнопкаЯзык", UiTextIds.MenuLanguage, hub, style, 2, buttonSize);
            Button settings = MenuButton(main, "КнопкаНастройки", UiTextIds.MenuSettings, hub, style, 3, buttonSize);
            Button exit = MenuButton(main, "КнопкаВыход", UiTextIds.MenuExit, hub, style, 4, buttonSize);
            MenuPanel mainPanel = MenuBuild.BuildMenuPanel(main, play, null);
            MainMenuParts parts = new MainMenuParts
            {
                Main = mainPanel,
                Play = play,
                Memories = memories,
                Language = language,
                Settings = settings,
                Exit = exit,
                LanguagePanel = MenuBuild.BuildLanguagePanel(canvas, hub, SceneEdit.Asset<GameLanguage>(ToolPaths.Language), style),
                SettingsPanel = MenuBuild.BuildSettingsPanel(canvas, hub, SceneEdit.Asset<EffectsSettings>(ToolPaths.Effects), style),
                MemoriesPanel = EnsureMemories(canvas, hub, style)
            };
            return parts;
        }

        private static void EnsureVignette(Scene game, GameObject canvas)
        {
            MenuRoomTool.CloneChild(game, "Интерфейс/Оверлеи/Виньетка", canvas, "Виньетка", out bool wasCreated);
            if (!wasCreated)
            {
                return;
            }
            GameObject vignette = SceneEdit.Child(canvas, "Виньетка");
            vignette.transform.SetAsFirstSibling();
            CanvasGroup group = vignette.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.alpha = 1f;
                group.blocksRaycasts = false;
            }
        }

        private static void EnsureLogo(GameObject canvas, DialogueHub hub, UiStyle style)
        {
            GameObject logo = SceneEdit.EnsureChild(canvas, "Логотип", out bool wasCreated);
            if (wasCreated)
            {
                Vector2 topRight = Vector2.one;
                SceneEdit.Rect(logo, topRight, topRight, topRight, new Vector2(-110f, -90f), new Vector2(1400f, 170f));
                TMP_Text text = UiBuild.CreateText(logo, style, 112f, TextAlignmentOptions.Right, true);
                text.color = new Color(1f, 0.86f, 0.74f, 1f);
                text.fontStyle = FontStyles.Bold;
                text.textWrappingMode = TextWrappingModes.NoWrap;
            }
            SceneEdit.Label(logo, UiTextIds.GameTitle, hub);
        }

        private static Button MenuButton(GameObject parent, string name, string id, DialogueHub hub, UiStyle style, int index, Vector2 size)
        {
            bool didExist = SceneEdit.Child(parent, name) != null;
            GameObject button = UiBuild.CreateButton(parent, name, id, hub, style, size, 46f);
            if (!didExist)
            {
                Vector2 top = new Vector2(0.5f, 1f);
                SceneEdit.Rect(button, top, top, top, new Vector2(0f, -index * (size.y + 18f)), size);
            }
            return button.GetComponent<Button>();
        }

        private static MemoriesPanel EnsureMemories(GameObject canvas, DialogueHub hub, UiStyle style)
        {
            GameObject panel = MenuBuild.BuildPanel(canvas, "ПанельВоспоминаний", new Vector2(1180f, 820f), style, out _);
            MenuBuild.Title(panel, UiTextIds.MemoriesTitle, hub, style);
            GameObject progress = SceneEdit.EnsureChild(panel, "Прогресс", out bool wasProgressCreated);
            Vector2 top = new Vector2(0.5f, 1f);
            if (wasProgressCreated)
            {
                SceneEdit.Rect(progress, top, top, top, new Vector2(0f, -96f), new Vector2(900f, 40f));
                UiBuild.CreateText(progress, style, 28f, TextAlignmentOptions.Center).color = new Color(1f, 1f, 1f, 0.6f);
            }
            GameObject list = SceneEdit.EnsureChild(panel, "Список", out bool wasListCreated);
            if (wasListCreated)
            {
                SceneEdit.Rect(list, MenuBuild.Center, MenuBuild.Center, MenuBuild.Center, new Vector2(0f, -10f), new Vector2(1060f, 560f));
                Image image = SceneEdit.Get<Image>(list);
                image.color = new Color(0f, 0f, 0f, 0.25f);
            }
            ScrollRect scroll = SceneEdit.Get<ScrollRect>(list);
            GameObject viewport = SceneEdit.EnsureChild(list, "Окно", out bool wasViewportCreated);
            if (wasViewportCreated)
            {
                SceneEdit.Rect(viewport, Vector2.zero, Vector2.one, new Vector2(0f, 1f), Vector2.zero, new Vector2(-30f, 0f));
                SceneEdit.Get<RectMask2D>(viewport);
            }
            GameObject content = EnsureMemoriesContent(viewport, top);
            GameObject template = SceneEdit.EnsureChild(content, "ОбразецЗаписи", out bool wasTemplateCreated);
            if (wasTemplateCreated)
            {
                UiBuild.CreateText(template, style, 30f, TextAlignmentOptions.TopLeft);
                template.SetActive(false);
            }
            Scrollbar bar = EnsureMemoriesScroll(scroll, list, viewport, content);
            GameObject back = MenuBuild.MakeButton(panel, "КнопкаНазад", UiTextIds.BackButton, hub, style, new Vector2(0f, -345f), new Vector2(300f, 70f), 34f);
            MenuPanel menu = MenuBuild.BuildMenuPanel(panel, bar, back.GetComponent<Button>());
            MemoriesPanel memories = SceneEdit.Get<MemoriesPanel>(panel);
            SceneEdit.Ref(memories, "panel", menu);
            SceneEdit.Ref(memories, "hub", hub, true);
            SceneEdit.Ref(memories, "content", content.GetComponent<RectTransform>());
            SceneEdit.Ref(memories, "entryTemplate", template.GetComponent<TMP_Text>());
            SceneEdit.Ref(memories, "progressLabel", progress.GetComponent<TMP_Text>());
            SceneEdit.Ref(memories, "scroll", scroll);
            return memories;
        }

        private static GameObject EnsureMemoriesContent(GameObject viewport, Vector2 top)
        {
            GameObject content = SceneEdit.EnsureChild(viewport, "Содержимое", out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Rect(content, new Vector2(0f, 1f), Vector2.one, top, Vector2.zero, new Vector2(0f, 0f));
                VerticalLayoutGroup layout = SceneEdit.Get<VerticalLayoutGroup>(content);
                layout.padding = new RectOffset(24, 24, 20, 20);
                layout.spacing = 22f;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
                ContentSizeFitter fitter = SceneEdit.Get<ContentSizeFitter>(content);
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            return content;
        }

        private static Scrollbar EnsureMemoriesScroll(ScrollRect scroll, GameObject list, GameObject viewport, GameObject content)
        {
            GameObject bar = UiBuild.CreateScrollbar(list, "Полоса");
            RectTransform barRect = bar.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(1f, 0f);
            barRect.anchorMax = Vector2.one;
            barRect.pivot = new Vector2(1f, 1f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(20f, 0f);
            Undo.RecordObject(scroll, "Scroll");
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = content.GetComponent<RectTransform>();
            scroll.verticalScrollbar = bar.GetComponent<Scrollbar>();
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            EditorUtility.SetDirty(scroll);
            return bar.GetComponent<Scrollbar>();
        }
    }
}
