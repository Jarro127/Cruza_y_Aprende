using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CruzaYAprende.EditorTools
{
    // Arma las escenas de la tarea 4 sin editar YAML a mano. Se puede ejecutar de nuevo.
    public static class Tarea4Setup
    {
        private const string SourceScene = "Assets/Scenes/Test_Sandbox.unity";
        internal const string GameScene = "Assets/Scenes/Game.unity";
        private const string MenuScene = "Assets/Scenes/MainMenu.unity";
        private const string CatalogPath = "Assets/Data/Texts/Texts_esMX.asset";
        private const string SessionPath = "Assets/Data/Session/Session_Default.asset";
        private const string PauseActionPath = "Assets/Data/Grid/Input_Pause.asset";
        internal const string Table = "UIStrings";
        private const string BuildPath = "Builds/Windows/CruzaYAprende.exe";
        private const string CreditsPath = "CREDITS.md";
        private const string TitleFontLicense = "Assets/Art/Fonts/LilitaOne/OFL.txt";

        // Valores iniciales de la tabla es-MX; si la clave ya tiene texto, no se pisa.
        private static readonly string[,] Texts =
        {
            { "hud.lives", "Vidas: {0}" },
            { "game.instructions", "WASD o flechas: una casilla. Cada choque cuesta una vida. Esc: pausa." },
            { "pause.title", "Pausa" },
            { "pause.resume", "Reanudar" },
            { "pause.restart", "Reiniciar" },
            { "menu.play", "Jugar" },
            { "menu.quit", "Salir" },
            { "menu.back", "Volver al menú" }
        };

        [MenuItem("Tools/CruzaYAprende/1. Armar tarea 4")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 4.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(GameScene) && !EditorUtility.DisplayDialog("Armar tarea 4",
                    "Game y MainMenu se volverán a generar desde Test_Sandbox. ¿Continuar?",
                    "Regenerar", "Cancelar")) return;

            AddTexts();

            // "Guardar como" deja intacta la escena de origen.
            Scene game = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(game, GameScene))
                throw new InvalidOperationException("No se pudo crear " + GameScene);

            BuildGameScene(game);
            BuildMenuScene(game);
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScene, true),
                new EditorBuildSettingsScene(GameScene, true)
            };
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            Debug.Log("Tarea 4 armada: MainMenu y Game creadas y agregadas a Build Settings.");
        }

        [MenuItem("Tools/CruzaYAprende/2. Build de Windows")]
        public static void BuildWindows()
        {
            if (!File.Exists(GameScene) || !File.Exists(MenuScene))
            {
                Debug.LogError("Ejecuta primero 'Armar tarea 4'.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Localization carga sus tablas con Addressables: se regeneran para este build.
            UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.BuildPlayerContent(
                out UnityEditor.AddressableAssets.Build.AddressablesPlayerBuildResult content);
            if (!string.IsNullOrEmpty(content.Error))
            {
                Debug.LogError("Falló el contenido Addressables: " + content.Error);
                return;
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MenuScene, GameScene },
                locationPathName = BuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var summary = BuildPipeline.BuildPlayer(options).summary;
            string message = "Build " + summary.result + ": " + summary.totalErrors + " errores, " +
                             summary.totalWarnings + " advertencias. Salida: " + Path.GetFullPath(BuildPath);
            if (summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError(message);
                return;
            }
            // El registro de licencias y límites viaja con la carpeta que se entrega.
            File.Copy(CreditsPath, Path.Combine(Path.GetDirectoryName(BuildPath), CreditsPath), true);
            // La licencia OFL exige que su aviso acompañe a la fuente.
            File.Copy(TitleFontLicense, Path.Combine(Path.GetDirectoryName(BuildPath), "LilitaOne-OFL.txt"), true);
            Debug.Log(message);
        }

        private static void AddTexts()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(Table);
            if (collection == null) throw new InvalidOperationException("No existe la tabla " + Table);
            StringTable table = collection.GetTable("es-MX") as StringTable;
            if (table == null) throw new InvalidOperationException("No existe la tabla es-MX de " + Table);

            var catalog = new SerializedObject(Load<TextCatalogSO>(CatalogPath));
            SerializedProperty entries = catalog.FindProperty("_entries");

            for (int i = 0; i < Texts.GetLength(0); i++)
            {
                string key = Texts[i, 0];
                if (table.GetEntry(key) == null) table.AddEntry(key, Texts[i, 1]);
                if (HasEntry(entries, key)) continue;

                entries.arraySize++;
                SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
                entry.FindPropertyRelative("_key").stringValue = key;
                entry.FindPropertyRelative("_text.m_TableReference.m_TableCollectionName").stringValue = Table;
                entry.FindPropertyRelative("_text.m_TableEntryReference.m_KeyId").longValue = 0;
                entry.FindPropertyRelative("_text.m_TableEntryReference.m_Key").stringValue = key;
            }

            catalog.ApplyModifiedProperties();
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
        }

        private static bool HasEntry(SerializedProperty entries, string key)
        {
            for (int i = 0; i < entries.arraySize; i++)
                if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("_key").stringValue == key) return true;
            return false;
        }

        private static void BuildGameScene(Scene scene)
        {
            ResultPanel result = Find<ResultPanel>(scene);
            HUDController hud = Find<HUDController>(scene);
            GameSession session = Find<GameSession>(scene);
            EventBus events = Find<EventBus>(scene);
            var eventSystem = Find<UnityEngine.EventSystems.EventSystem>(scene);

            Set(result, "_backgroundRestart", null);
            foreach (string name in new[]
                     { "StandaloneSmokeTest", "SandboxInputProbe", "SandboxPoolProbe", "GridObstacle", "Status", "TestButton" })
            {
                GameObject unused = FindObject(scene, name);
                if (unused != null) Object.DestroyImmediate(unused);
            }

            // Panel informativo sin elementos de diagnóstico.
            GameObject panel = RequireObject(scene, "DiagnosticsPanel");
            panel.name = "InfoPanel";
            var panelRect = (RectTransform)panel.transform;
            panelRect.sizeDelta = new Vector2(panelRect.sizeDelta.x, 168f);
            Record(panelRect);
            SetKey(RequireObject(scene, "Title"), "game.title");
            SetKey(RequireObject(scene, "Instructions"), "game.instructions");

            // HUD: etiqueta de vidas bajo el puntaje.
            var score = Get<TMP_Text>(hud, "_scoreLabel");
            var hudRect = (RectTransform)score.transform.parent;
            hudRect.sizeDelta = new Vector2(hudRect.sizeDelta.x, 164f);
            Record(hudRect);
            TMP_Text lives = Object.Instantiate(score, hudRect, false);
            lives.name = "HUDLives";
            lives.text = string.Empty;
            Move(lives.gameObject, new Vector2(24f, -64f));
            var mode = (RectTransform)hudRect.Find("HUDMode");
            mode.anchoredPosition = new Vector2(24f, -120f);
            Record(mode);
            Set(hud, "_livesLabel", lives);

            // Botón de menú en el panel final.
            var retry = Get<Button>(result, "_retry");
            Button resultMenu = CloneButton(retry, retry.transform.parent, "ResultMenuButton", "menu.back");
            Move(resultMenu.gameObject, new Vector2(242f, -322f));
            Set(result, "_menu", resultMenu);

            // El panel de pausa reutiliza el estilo del panel final.
            var resultRoot = Get<GameObject>(result, "_root");
            GameObject pauseRoot = Object.Instantiate(resultRoot, resultRoot.transform.parent, false);
            pauseRoot.name = "PausePanel";
            pauseRoot.transform.SetAsLastSibling();
            Transform card = Child(pauseRoot.transform, "ResultCard");
            Object.DestroyImmediate(Child(card, "ResultScore").gameObject);
            Object.DestroyImmediate(Child(card, "ResultMenuButton").gameObject);
            Transform title = Child(card, "ResultTitle");
            title.name = "PauseTitle";
            SetKey(title.gameObject, "pause.title");

            Button resume = Child(card, "RetryButton").GetComponent<Button>();
            resume.name = "ResumeButton";
            SetKey(resume.GetComponentInChildren<LocalizeStringEvent>(true).gameObject, "pause.resume");
            Move(resume.gameObject, new Vector2(242f, -124f));
            Button restart = CloneButton(resume, card, "RestartButton", "pause.restart");
            Move(restart.gameObject, new Vector2(242f, -212f));
            Button menu = CloneButton(resume, card, "PauseMenuButton", "menu.back");
            Move(menu.gameObject, new Vector2(242f, -300f));
            pauseRoot.SetActive(false);

            PauseController pause = result.gameObject.AddComponent<PauseController>();
            Set(pause, "_session", session);
            Set(pause, "_events", events);
            Set(pause, "_pause", Load<UnityEngine.InputSystem.InputActionReference>(PauseActionPath));
            Set(pause, "_root", pauseRoot);
            Set(pause, "_resume", resume);
            Set(pause, "_restart", restart);
            Set(pause, "_menu", menu);
            Set(pause, "_eventSystem", eventSystem);
        }

        private static void BuildMenuScene(Scene game)
        {
            ResultPanel result = Find<ResultPanel>(game);
            var retry = Get<Button>(result, "_retry");
            GameObject resultTitle = Child(retry.transform.parent, "ResultTitle").gameObject;
            GameObject warning = RequireObject(game, "ReviewWarning");
            var gameEventSystem = Find<UnityEngine.EventSystems.EventSystem>(game);

            Scene menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(menu);

            var cameraObject = new GameObject("MenuCamera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.12f, 0.16f);

            var canvasObject = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform canvas = canvasObject.transform;

            CloneCentered(resultTitle, canvas, "MenuTitle", "game.title", new Vector2(0f, 220f), new Vector2(1500f, 100f));
            CloneCentered(warning, canvas, "MenuReviewWarning", "content.reviewWarning",
                new Vector2(0f, 130f), new Vector2(1500f, 48f));
            Button play = CloneCentered(retry.gameObject, canvas, "PlayButton", "menu.play",
                new Vector2(0f, -20f), new Vector2(376f, 72f)).GetComponent<Button>();
            Button quit = CloneCentered(retry.gameObject, canvas, "QuitButton", "menu.quit",
                new Vector2(0f, -120f), new Vector2(376f, 72f)).GetComponent<Button>();

            GameObject eventObject = Object.Instantiate(gameEventSystem.gameObject);
            eventObject.name = "MenuEventSystem";
            SceneManager.MoveGameObjectToScene(eventObject, menu);

            MainMenuController controller = new GameObject("MainMenu").AddComponent<MainMenuController>();
            Set(controller, "_config", Load<SessionConfigSO>(SessionPath));
            Set(controller, "_play", play);
            Set(controller, "_quit", quit);
            Set(controller, "_eventSystem", eventObject.GetComponent<UnityEngine.EventSystems.EventSystem>());

            EditorSceneManager.SaveScene(menu, MenuScene);
            SceneManager.SetActiveScene(game);
            EditorSceneManager.CloseScene(menu, true);
        }

        private static Button CloneButton(Button source, Transform parent, string name, string key)
        {
            Button clone = Object.Instantiate(source, parent, false);
            clone.name = name;
            SetKey(clone.GetComponentInChildren<LocalizeStringEvent>(true).gameObject, key);
            return clone;
        }

        private static GameObject CloneCentered(GameObject source, Transform parent, string name, string key,
            Vector2 position, Vector2 size)
        {
            GameObject clone = Object.Instantiate(source, parent, false);
            clone.name = name;
            var rect = (RectTransform)clone.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            SetKey(clone.GetComponentInChildren<LocalizeStringEvent>(true).gameObject, key);
            TMP_Text text = clone.GetComponent<TMP_Text>();
            if (text != null) text.alignment = TextAlignmentOptions.Center;
            return clone;
        }

        internal static void SetKey(GameObject target, string key)
        {
            var localize = target.GetComponent<LocalizeStringEvent>();
            if (localize == null) throw new InvalidOperationException("Sin LocalizeStringEvent: " + target.name);
            localize.StringReference.SetReference(Table, key);
            EditorUtility.SetDirty(localize);
            Record(localize);
        }

        internal static void Move(GameObject target, Vector2 position)
        {
            var rect = (RectTransform)target.transform;
            // Las posiciones son de esquina superior izquierda; la tarea 16 centra el pivote de los botones.
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            Record(rect);
        }

        internal static void Record(Object target)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        internal static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null) throw new InvalidOperationException(target.GetType().Name + " sin campo " + field);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedProperties();
            Record(target);
        }

        internal static T Get<T>(Object target, string field) where T : Object
        {
            var value = new SerializedObject(target).FindProperty(field)?.objectReferenceValue as T;
            if (value == null) throw new InvalidOperationException(target.GetType().Name + "." + field + " sin asignar");
            return value;
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("No se encontró " + path);
            return asset;
        }

        internal static T Find<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            throw new InvalidOperationException("La escena no tiene " + typeof(T).Name);
        }

        internal static GameObject FindObject(Scene scene, string name)
        {
            var pending = new Queue<Transform>();
            foreach (GameObject root in scene.GetRootGameObjects()) pending.Enqueue(root.transform);
            while (pending.Count > 0)
            {
                Transform current = pending.Dequeue();
                if (current.name == name) return current.gameObject;
                foreach (Transform child in current) pending.Enqueue(child);
            }
            return null;
        }

        private static GameObject RequireObject(Scene scene, string name)
        {
            GameObject found = FindObject(scene, name);
            if (found == null) throw new InvalidOperationException("No existe el objeto " + name);
            return found;
        }

        internal static Transform Child(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child == null) throw new InvalidOperationException(parent.name + " sin hijo " + name);
            return child;
        }
    }
}
