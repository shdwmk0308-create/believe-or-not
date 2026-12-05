using System.Collections.Generic;
using LieGame.Game;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LieGame.EditorTools
{
    public static class GameSceneTool
    {
        private static readonly string[,] StaticLabels =
        {
            { "Интерфейс/ПанельЗаявления/Заголовок", UiTextIds.ClaimTitle },
            { "Интерфейс/ПанельЗаявления/КнопкаНазад/Текст", UiTextIds.BackButton },
            { "Интерфейс/ПанельВердикта/Заголовок", UiTextIds.VerdictTitle },
            { "Интерфейс/ПанельВыбора/КнопкаВыложить/Текст", UiTextIds.PlayButton },
            { "Интерфейс/ПанельВыбора/КнопкаОтменитьВыбор/Текст", UiTextIds.CancelSelectionButton },
            { "Интерфейс/ПанельВопросаИгрока/Заголовок", UiTextIds.PlayerQuestionTitle },
            { "Интерфейс/ПанельВопросаДевушки/Заголовок", UiTextIds.GirlQuestionTitle },
            { "Интерфейс/ПолоскаЗдоровьяИгрока/Подпись", UiTextIds.PlayerName },
            { "Интерфейс/ПолоскаЗдоровьяДевушки/Подпись", UiTextIds.GirlName },
            { "Интерфейс/ИндикаторРаундов/ПобедыИгрока/Подпись", UiTextIds.PlayerName },
            { "Интерфейс/ИндикаторРаундов/ПобедыДевушки/Подпись", UiTextIds.GirlName },
            { "Интерфейс/ЭкранПоражения/КнопкаЗаново/Текст", UiTextIds.RestartButton }
        };

        public static readonly string[] Generated =
        {
            "Интерфейс/ИндикаторДоверия",
            "Интерфейс/ИтогРаунда",
            "Интерфейс/Пауза",
            "Интерфейс/Разговор",
            "Интерфейс/Эпилог",
            SceneGroups.Room,
            SceneGroups.Bars
        };

        public static void Apply()
        {
            Scene scene = EditorSceneManager.OpenScene(ToolPaths.GameScene, OpenSceneMode.Single);
            int removed = SceneEdit.RemoveMissingScripts(scene);
            TMP_FontAsset font = SceneEdit.Asset<TMP_FontAsset>(ToolPaths.Font);
            Material outline = SceneEdit.Asset<Material>(ToolPaths.FontOutline);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                FontTool.ApplyFont(root, font, outline);
            }
            DialogueHub hub = EnsureHub(scene);
            RoomTool.EnsureRoom(scene);
            ViewTool.Apply(scene);
            UiStyle style = UiStyle.FromGameScene(scene);
            ApplyStaticLabels(scene, hub);
            GameObject ui = SceneEdit.Find(scene, "Интерфейс");
            EnsureClaimButtons(scene, ui);
            TrustIndicatorView trust = EnsureTrustIndicator(ui, hub, style);
            RoundSummaryView summary = EnsureRoundSummary(ui, hub, style);
            EnsureMenuButton(scene, "Интерфейс/ЭкранПоражения", hub);
            DialogueBox dialogueBox = ScenarioSceneTool.EnsureDialogueBox(ui, style);
            SceneLoader loader = MenuBuild.Loader(ui);
            SceneEdit.Value(loader, "menuSceneIndex", 0);
            SceneEdit.Value(loader, "gameSceneIndex", 1);
            EnsurePause(scene, ui, hub, style, loader);
            loader.transform.SetAsLastSibling();
            GameObject pauseRoot = SceneEdit.Child(ui, "Пауза");
            summary.transform.SetSiblingIndex(pauseRoot.transform.GetSiblingIndex());
            EpilogueScreen epilogue = ScenarioSceneTool.EnsureEpilogue(ui, hub, style);
            epilogue.transform.SetSiblingIndex(pauseRoot.transform.GetSiblingIndex());
            GameController controller = WireController(scene, hub, loader, trust, summary, dialogueBox, epilogue);
            WireSound(scene, controller, dialogueBox);
            Palette palette = PaletteTool.EnsurePalette();
            int painted = PaletteTool.ApplyToScene(scene, palette);
            SceneGroups.SortRoots(scene);
            SceneEdit.Save(scene);
            FontTool.ApplyFontToPrefab(ToolPaths.CardPrefab, font, outline);
            PaletteTool.ApplyToPrefab(ToolPaths.CardPrefab, palette);
            Debug.Log($"GameSceneTool: palette applied to {painted} UI elements");
            Debug.Log($"GameSceneTool: scene '{scene.name}' updated, missing scripts removed: {removed}");
        }

        public static DialogueHub EnsureHub(Scene scene)
        {
            GameObject gameObject = SceneEdit.Root(scene, "Диалоги", out _);
            gameObject.transform.SetSiblingIndex(0);
            DialogueHub hub = SceneEdit.Get<DialogueHub>(gameObject);
            SceneEdit.Ref(hub, "language", SceneEdit.Asset<GameLanguage>(ToolPaths.Language));
            SceneEdit.Ref(hub, "character", SceneEdit.Asset<GirlCharacter>(ToolPaths.Character));
            SceneEdit.Ref(hub, "playerQuestions", SceneEdit.Asset<PlayerQuestionBank>(ToolPaths.PlayerQuestions));
            SceneEdit.Ref(hub, "girlQuestions", SceneEdit.Asset<GirlQuestionBank>(ToolPaths.GirlQuestions));
            SceneEdit.Ref(hub, "story", SceneEdit.Asset<StoryFragments>(ToolPaths.Story));
            SceneEdit.Ref(hub, "scenario", SceneEdit.Asset<Scenario>(ToolPaths.Scenario));
            SceneEdit.Ref(hub, "texts", SceneEdit.Asset<UiTexts>(ToolPaths.Texts));
            return hub;
        }

        private static void EnsureClaimButtons(Scene scene, GameObject ui)
        {
            GameSettings settings = SceneEdit.Asset<GameSettings>(ToolPaths.Settings);
            GameUI gameUi = ui.GetComponentInChildren<GameUI>(true);
            GameObject grid = SceneEdit.Find(scene, "Интерфейс/ПанельЗаявления/СеткаКнопок");
            if (settings == null || gameUi == null || grid == null)
            {
                Debug.LogError("GameSceneTool: claim buttons need НастройкиИгры, GameUI and СеткаКнопок");
                return;
            }
            List<Transform> old = new List<Transform>();
            foreach (Transform child in grid.transform)
            {
                if (child.name.StartsWith("Кнопка"))
                {
                    old.Add(child);
                }
            }
            if (old.Count == 0)
            {
                Debug.LogError("GameSceneTool: СеткаКнопок has no button to copy");
                return;
            }
            List<CardData> animals = new List<CardData>();
            List<GameObject> buttons = new List<GameObject>();
            foreach (CardData card in settings.Animals)
            {
                if (card == null)
                {
                    continue;
                }
                string name = "Кнопка" + card.name;
                GameObject button = SceneEdit.Child(grid, name);
                if (button == null)
                {
                    button = Object.Instantiate(old[0].gameObject, grid.transform);
                    button.name = name;
                    Undo.RegisterCreatedObjectUndo(button, "Claim button");
                    Debug.Log("GameSceneTool: created " + name);
                }
                button.transform.SetSiblingIndex(buttons.Count);
                animals.Add(card);
                buttons.Add(button);
            }
            foreach (Transform child in old)
            {
                if (!buttons.Contains(child.gameObject))
                {
                    Debug.Log("GameSceneTool: removed " + child.name);
                    Undo.DestroyObjectImmediate(child.gameObject);
                }
            }
            SerializedObject serialized = new SerializedObject(gameUi);
            SerializedProperty list = serialized.FindProperty("claimButtons");
            list.arraySize = buttons.Count;
            for (int i = 0; i < buttons.Count; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("kind").intValue = (int)animals[i].Kind;
                element.FindPropertyRelative("button").objectReferenceValue = buttons[i].GetComponent<Button>();
                element.FindPropertyRelative("label").objectReferenceValue = buttons[i].GetComponentInChildren<TMP_Text>(true);
            }
            if (serialized.ApplyModifiedProperties())
            {
                EditorUtility.SetDirty(gameUi);
            }
        }

        private static void ApplyStaticLabels(Scene scene, DialogueHub hub)
        {
            for (int i = 0; i < StaticLabels.GetLength(0); i++)
            {
                GameObject labelObject = SceneEdit.Find(scene, StaticLabels[i, 0]);
                if (labelObject == null)
                {
                    Debug.LogWarning("GameSceneTool: label object not found " + StaticLabels[i, 0]);
                    continue;
                }
                SceneEdit.Label(labelObject, StaticLabels[i, 1], hub);
            }
        }

        private static GameController WireController(Scene scene, DialogueHub hub, SceneLoader loader, TrustIndicatorView trust, RoundSummaryView summary, DialogueBox dialogueBox, EpilogueScreen epilogue)
        {
            GameObject girlObject = SceneEdit.Find(scene, "Девушка");
            GirlTellsView tellsView = SceneEdit.Get<GirlTellsView>(girlObject);
            SceneEdit.Ref(tellsView, "girl", girlObject.GetComponent<GirlController>());
            GameController controller = SceneEdit.Find(scene, SceneGroups.Game).GetComponent<GameController>();
            SceneEdit.Ref(controller, "dialogues", hub);
            SceneEdit.Ref(controller, "sceneLoader", loader);
            SceneEdit.Ref(controller, "trustIndicator", trust);
            SceneEdit.Ref(controller, "roundSummary", summary);
            SceneEdit.Ref(controller, "tellsView", tellsView);
            SceneEdit.Ref(controller, "dialogueBox", dialogueBox);
            SceneEdit.Ref(controller, "epilogue", epilogue);
            EffectsDirector effects = SceneEdit.Find(scene, SceneGroups.Effects).GetComponent<EffectsDirector>();
            SceneEdit.Ref(effects, "trustIndicator", trust);
            return controller;
        }

        private static void WireSound(Scene scene, GameController controller, DialogueBox dialogueBox)
        {
            GameObject girlObject = SceneEdit.Find(scene, "Девушка");
            GameObject soundObject = SceneEdit.Find(scene, "Звук");
            SoundDirector sound = SceneEdit.Get<SoundDirector>(soundObject);
            SceneEdit.Ref(sound, "controller", controller);
            SceneEdit.Ref(sound, "table", SceneEdit.Find(scene, "Стол").GetComponent<TableController>());
            SceneEdit.Ref(sound, "girl", girlObject.GetComponent<GirlController>());
            SceneEdit.Ref(sound, "dialogueBox", dialogueBox);
            SceneEdit.Ref(sound, "playerHealth", SceneEdit.Find(scene, "Интерфейс/ПолоскаЗдоровьяИгрока").GetComponent<HealthBarView>());
            SceneEdit.Ref(sound, "audioManager", soundObject.GetComponent<AudioManager>());
        }

        private static TrustIndicatorView EnsureTrustIndicator(GameObject ui, DialogueHub hub, UiStyle style)
        {
            GameObject root = SceneEdit.EnsureChild(ui, "ИндикаторДоверия", out bool wasCreated);
            Vector2 topLeft = new Vector2(0f, 1f);
            if (wasCreated)
            {
                SceneEdit.Rect(root, topLeft, topLeft, topLeft, new Vector2(30f, -112f), new Vector2(420f, 70f));
                GameObject girlBar = SceneEdit.Child(ui, "ПолоскаЗдоровьяДевушки");
                if (girlBar != null)
                {
                    root.transform.SetSiblingIndex(girlBar.transform.GetSiblingIndex() + 1);
                }
            }
            GameObject icon = EnsureTrustIcon(root, topLeft);
            GameObject bar = EnsureTrustBar(root, topLeft, out GameObject fill);
            GameObject label = SceneEdit.EnsureChild(root, "Подпись", out bool wasLabelCreated);
            if (wasLabelCreated)
            {
                SceneEdit.Rect(label, topLeft, topLeft, topLeft, new Vector2(54f, -36f), new Vector2(300f, 32f));
                UiBuild.CreateText(label, style, 24f, TextAlignmentOptions.MidlineLeft);
            }
            SceneEdit.Label(label, UiTextIds.TrustLabel, hub);
            TrustIndicatorView view = SceneEdit.Get<TrustIndicatorView>(root);
            SceneEdit.Ref(view, "fill", fill.GetComponent<RectTransform>());
            SceneEdit.Ref(view, "fillImage", fill.GetComponent<Image>());
            SceneEdit.Ref(view, "icon", icon.GetComponent<RectTransform>());
            SceneEdit.Ref(view, "popupAnchor", bar.GetComponent<RectTransform>());
            return view;
        }

        private static GameObject EnsureTrustIcon(GameObject root, Vector2 topLeft)
        {
            GameObject icon = SceneEdit.EnsureChild(root, "Значок", out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Rect(icon, topLeft, topLeft, topLeft, new Vector2(0f, -2f), new Vector2(42f, 42f));
                Image image = SceneEdit.Get<Image>(icon);
                image.sprite = SceneEdit.Asset<Sprite>(ToolPaths.TrustIcon);
                image.color = new Color(1f, 0.55f, 0.7f, 1f);
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            return icon;
        }

        private static GameObject EnsureTrustBar(GameObject root, Vector2 topLeft, out GameObject fill)
        {
            GameObject bar = SceneEdit.EnsureChild(root, "Полоска", out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Rect(bar, topLeft, Vector2.one, topLeft, new Vector2(54f, -11f), new Vector2(-54f, 22f));
                Image image = SceneEdit.Get<Image>(bar);
                image.color = new Color(0f, 0f, 0f, 0.55f);
                image.raycastTarget = false;
            }
            fill = SceneEdit.EnsureChild(bar, "Заливка", out bool wasFillCreated);
            if (wasFillCreated)
            {
                SceneEdit.Stretch(fill, 3f);
                Image image = SceneEdit.Get<Image>(fill);
                image.color = new Color(0.85f, 0.75f, 0.85f, 1f);
                image.raycastTarget = false;
            }
            return bar;
        }

        private static RoundSummaryView EnsureRoundSummary(GameObject ui, DialogueHub hub, UiStyle style)
        {
            GameObject root = SceneEdit.EnsureChild(ui, "ИтогРаунда", out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Stretch(root);
            }
            CanvasGroup group = SceneEdit.Get<CanvasGroup>(root);
            if (wasCreated)
            {
                MenuBuild.Hide(group);
            }
            GameObject backdrop = SceneEdit.EnsureChild(root, "Затемнение", out bool wasBackdropCreated);
            if (wasBackdropCreated)
            {
                SceneEdit.Stretch(backdrop);
                Image image = SceneEdit.Get<Image>(backdrop);
                image.color = new Color(0f, 0f, 0f, 0.55f);
            }
            GameObject panel = SceneEdit.EnsureChild(root, "Панель", out bool wasPanelCreated);
            if (wasPanelCreated)
            {
                SceneEdit.Rect(panel, MenuBuild.Center, MenuBuild.Center, MenuBuild.Center, Vector2.zero, new Vector2(900f, 560f));
                UiBuild.CreatePanel(panel, style);
            }
            TMP_Text title = MenuBuild.Title(panel, UiTextIds.SummaryTitle, hub, style);
            TMP_Text[] lines = new TMP_Text[4];
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i] = MenuBuild.Caption(panel, "Строка" + (i + 1), null, hub, style, new Vector2(0f, 130f - i * 74f), new Vector2(800f, 66f), 36f, TextAlignmentOptions.MidlineLeft);
            }
            GameObject next = MenuBuild.MakeButton(panel, "КнопкаДальше", UiTextIds.NextButton, hub, style, new Vector2(0f, -210f), new Vector2(320f, 80f), 38f);
            RoundSummaryView view = SceneEdit.Get<RoundSummaryView>(root);
            SceneEdit.Ref(view, "group", group);
            SceneEdit.Ref(view, "title", title);
            SceneEdit.Refs(view, "lines", lines);
            SceneEdit.Ref(view, "continueButton", next.GetComponent<Button>());
            return view;
        }

        private static void EnsureMenuButton(Scene scene, string screenPath, DialogueHub hub)
        {
            GameObject screen = SceneEdit.Find(scene, screenPath);
            GameObject restart = SceneEdit.Child(screen, "КнопкаЗаново");
            GameObject menu = SceneEdit.Child(screen, "КнопкаВМеню");
            if (menu == null)
            {
                menu = Object.Instantiate(restart, screen.transform);
                menu.name = "КнопкаВМеню";
                Undo.RegisterCreatedObjectUndo(menu, "Menu button");
                RectTransform restartRect = restart.GetComponent<RectTransform>();
                Undo.RecordObject(restartRect, "Move restart");
                Vector2 position = restartRect.anchoredPosition;
                restartRect.anchoredPosition = new Vector2(position.x - 210f, position.y);
                menu.GetComponent<RectTransform>().anchoredPosition = new Vector2(position.x + 210f, position.y);
            }
            SceneEdit.Label(SceneEdit.Child(menu, "Текст"), UiTextIds.ToMenuButton, hub);
            ButtonFeedback feedback = menu.GetComponent<ButtonFeedback>();
            SceneEdit.Ref(feedback, "button", menu.GetComponent<Button>(), true);
            SceneEdit.Ref(feedback, "group", menu.GetComponent<CanvasGroup>(), true);
            MatchEndScreen end = screen.GetComponent<MatchEndScreen>();
            SceneEdit.Ref(end, "menuButton", menu.GetComponent<Button>());
        }

        private static void EnsurePause(Scene scene, GameObject ui, DialogueHub hub, UiStyle style, SceneLoader loader)
        {
            GameObject pauseButton = EnsurePauseButton(ui, hub, style);
            GameObject pause = SceneEdit.EnsureChild(ui, "Пауза", out bool wasPauseCreated);
            if (wasPauseCreated)
            {
                SceneEdit.Stretch(pause);
            }
            MenuBuild.OwnLayer(pause, ViewTool.PauseOrder);
            GameObject backdrop = EnsurePauseBackdrop(pause);
            GameObject panel = MenuBuild.BuildPanel(pause, "ПанельПаузы", new Vector2(560f, 620f), style, out _);
            MenuBuild.Title(panel, UiTextIds.PauseTitle, hub, style);
            Vector2 size = new Vector2(440f, 80f);
            GameObject resume = MenuBuild.MakeButton(panel, "КнопкаПродолжить", UiTextIds.PauseContinue, hub, style, new Vector2(0f, 120f), size, 40f);
            GameObject language = MenuBuild.MakeButton(panel, "КнопкаЯзык", UiTextIds.MenuLanguage, hub, style, new Vector2(0f, 20f), size, 40f);
            GameObject settings = MenuBuild.MakeButton(panel, "КнопкаНастройки", UiTextIds.MenuSettings, hub, style, new Vector2(0f, -80f), size, 40f);
            GameObject menu = MenuBuild.MakeButton(panel, "КнопкаВМеню", UiTextIds.PauseToMenu, hub, style, new Vector2(0f, -180f), size, 40f);
            MenuPanel pausePanel = MenuBuild.BuildMenuPanel(panel, resume.GetComponent<Button>(), null);
            LanguagePanel languagePanel = MenuBuild.BuildLanguagePanel(pause, hub, SceneEdit.Asset<GameLanguage>(ToolPaths.Language), style);
            SettingsPanel settingsPanel = MenuBuild.BuildSettingsPanel(pause, hub, SceneEdit.Asset<EffectsSettings>(ToolPaths.Effects), style);
            ConfirmDialog confirm = MenuBuild.BuildConfirmDialog(pause, hub, style);
            PauseMenu pauseMenu = SceneEdit.Get<PauseMenu>(pause);
            SceneEdit.Ref(pauseMenu, "pauseButton", pauseButton.GetComponent<Button>());
            SceneEdit.Ref(pauseMenu, "hitStop", SceneEdit.Find(scene, SceneGroups.Effects).GetComponent<HitStop>());
            SceneEdit.Ref(pauseMenu, "table", SceneEdit.Find(scene, "Стол").GetComponent<TableController>());
            SceneEdit.Ref(pauseMenu, "sceneLoader", loader);
            SceneEdit.Ref(pauseMenu, "audioManager", SceneEdit.Find(scene, "Звук").GetComponent<AudioManager>());
            SceneEdit.Ref(pauseMenu, "backdrop", backdrop.GetComponent<CanvasGroup>());
            SceneEdit.Ref(pauseMenu, "pausePanel", pausePanel);
            SceneEdit.Ref(pauseMenu, "continueButton", resume.GetComponent<Button>());
            SceneEdit.Ref(pauseMenu, "languageButton", language.GetComponent<Button>());
            SceneEdit.Ref(pauseMenu, "settingsButton", settings.GetComponent<Button>());
            SceneEdit.Ref(pauseMenu, "menuButton", menu.GetComponent<Button>());
            SceneEdit.Ref(pauseMenu, "languagePanel", languagePanel);
            SceneEdit.Ref(pauseMenu, "settingsPanel", settingsPanel);
            SceneEdit.Ref(pauseMenu, "confirmDialog", confirm);
            GameObject fade = SceneEdit.Child(ui, "ЗатемнениеЭкрана");
            if (fade != null)
            {
                pause.transform.SetSiblingIndex(fade.transform.GetSiblingIndex() + 1);
            }
        }

        private static GameObject EnsurePauseButton(GameObject ui, DialogueHub hub, UiStyle style)
        {
            bool didButtonExist = SceneEdit.Child(ui, "КнопкаПауза") != null;
            GameObject pauseButton = UiBuild.CreateButton(ui, "КнопкаПауза", UiTextIds.PauseButton, hub, style, new Vector2(190f, 64f), 32f);
            if (didButtonExist)
            {
                return pauseButton;
            }
            Vector2 topRight = Vector2.one;
            SceneEdit.Rect(pauseButton, topRight, topRight, topRight, new Vector2(-370f, -24f), new Vector2(190f, 64f));
            GameObject rounds = SceneEdit.Child(ui, "ИндикаторРаундов");
            if (rounds != null)
            {
                pauseButton.transform.SetSiblingIndex(rounds.transform.GetSiblingIndex() + 1);
            }
            return pauseButton;
        }

        private static GameObject EnsurePauseBackdrop(GameObject pause)
        {
            GameObject backdrop = SceneEdit.EnsureChild(pause, "Затемнение", out bool wasCreated);
            if (wasCreated)
            {
                SceneEdit.Stretch(backdrop);
                Image image = SceneEdit.Get<Image>(backdrop);
                image.color = new Color(0f, 0f, 0f, 0.65f);
                MenuBuild.Hide(SceneEdit.Get<CanvasGroup>(backdrop));
            }
            return backdrop;
        }
    }
}
