using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;
using Ui = CruzaYAprende.EditorTools.Tarea16Setup;

namespace CruzaYAprende.EditorTools
{
    // Arma la práctica guiada: recorrido fijo, interfaz en Game y entrada desde la portada.
    // Va después del menú 22; repetirlo si se repite el 22 o se regenera Game o MainMenu.
    public static class Tarea28Setup
    {
        private const string MenuScene = "Assets/Scenes/MainMenu.unity";
        private const string LanesSource = "Assets/Data/Lanes/Lanes_Default.asset";
        private const string DifficultySource = "Assets/Data/Lanes/Difficulty_Default.asset";
        private const string LanesPath = "Assets/Data/Lanes/Lanes_Tutorial.asset";
        private const string DifficultyPath = "Assets/Data/Lanes/Difficulty_Tutorial.asset";
        private const string DataPath = "Assets/Data/UI/Tutorial_Default.asset";
        private const string BrochurePath = "Assets/Prefabs/UI/Brochure.prefab";
        private const string RuleFolder = "Assets/Data/Rules/";
        private const string RootName = "TutorialUI";
        private const string OfferName = "TutorialOffer";
        private const int EmergencyRow = 14;
        private const int BridgeRow = 9;

        private const LaneType S = LaneType.Safe;
        private const LaneType R = LaneType.Road;
        private const LaneType T = LaneType.Train;

        // Fila 3: calle con cebra. 6: vía. 9-11: avenida con puente. 14: calle con ambulancia.
        private static readonly LaneType[] Layout = { S, S, S, R, S, S, T, S, S, R, R, R, S, S, R, S };

        // Primera fila de la calle y columna de su paso: nunca de frente, para tener que buscarlo.
        private static readonly Vector2Int[] Columns =
            { new Vector2Int(3, 2), new Vector2Int(BridgeRow, -2), new Vector2Int(EmergencyRow, 1) };

        // Fila de la lección, fila de llegada, texto de la tarea y normas.
        private static readonly (int Lesson, int Goal, string Task, string[] Rules)[] Steps =
        {
            (2, 4, "tutorial.task.street", new[] { "R01_Semaforo", "R02_Cebra" }),
            (5, 7, "tutorial.task.rail", new[] { "R06_BarreraTren" }),
            (8, 12, "tutorial.task.bridge", new[] { "R07_PuentePeatonal" }),
            (13, 15, "tutorial.task.ambulance", new[] { "R08_CederPaso" })
        };

        // TODO-REGLA: textos borrador aprobados, sin verificar contra ningún reglamento.
        // Valores iniciales de la tabla es-MX; si la clave ya tiene texto, no se pisa.
        private static readonly string[,] Texts =
        {
            { "menu.tutorial", "Tutorial" },
            { "tutorial.title", "Práctica guiada" },
            {
                "tutorial.controls",
                "Muévete con WASD o las flechas: cada toque avanza una casilla. Con Esc pausas. " +
                "En la práctica no pierdes vidas."
            },
            { "tutorial.start", "Empezar" },
            { "tutorial.next", "Siguiente" },
            { "tutorial.practice", "Practicar" },
            { "tutorial.task.street", "Tu turno: cruza por la cebra y entra solo con el semáforo peatonal en verde." },
            {
                "tutorial.task.rail",
                "Tu turno: cruza con la barrera arriba. Si las luces parpadean o la barrera baja, mejor espera."
            },
            { "tutorial.task.bridge", "Tu turno: busca el puente y cruza la avenida por arriba." },
            {
                "tutorial.task.ambulance",
                "Tu turno: si oyes la sirena, espera. Cruza por la cebra cuando haya pasado y el semáforo siga en verde."
            },
            { "tutorial.success", "¡Bien hecho! Sigue avanzando." },
            { "tutorial.retry", "Inténtalo de nuevo." },
            { "tutorial.crash", "Te alcanzó un vehículo. Inténtalo de nuevo." },
            { "tutorial.done.title", "¡Práctica terminada!" },
            { "tutorial.done", "Ya repasaste las normas del peatón." },
            { "tutorial.play", "Jugar" },
            { "tutorial.toMenu", "Menú" },
            { "tutorial.offer", "¿Es tu primera vez? Puedes hacer antes la práctica guiada." },
            { "tutorial.offer.play", "Jugar ya" }
        };

        private sealed class Templates
        {
            public Ui.Look Look;
            public GameObject Panel;
            public TMP_Text Text, Title;
            public Button Button;
        }

        [MenuItem("Tools/CruzaYAprende/23. Armar tarea 28")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 28.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            for (int i = 0; i < Texts.GetLength(0); i++) Tarea12Setup.AddText(Texts[i, 0], Texts[i, 1]);
            CreateDifficulty();
            CreateLanes();
            CreateData();
            AssetDatabase.SaveAssets();
            CheckLayout();

            // Cada escena se abre antes de cargar assets: abrirla puede descargar los que no estén en uso.
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            BuildGame(game);
            Save(game);

            Scene menu = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            BuildMenu(menu);
            Save(menu);

            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 28 armada: práctica guiada en Game y botón Tutorial en la portada.");
        }

        [MenuItem("Tools/CruzaYAprende/Probar/Olvidar oferta del tutorial")]
        public static void ForgetOffer()
        {
            PlayerPrefs.DeleteKey(MainMenuController.OfferedPrefsKey);
            PlayerPrefs.Save();
            Debug.Log("La práctica se volverá a ofrecer al elegir Peatón.");
        }

        private static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("No se pudo guardar " + scene.path);
        }

        // ---------- Datos ----------

        // Los assets de la práctica se copian una sola vez: después conservan los ajustes a mano.
        private static void CreateDifficulty()
        {
            if (AssetDatabase.LoadAssetAtPath<DifficultySO>(DifficultyPath) != null) return;
            Copy(DifficultySource, DifficultyPath);
            var serialized = new SerializedObject(Load<DifficultySO>(DifficultyPath));
            // Tráfico más suave y verde largo, para que quede tiempo después de la ambulancia.
            SetConstant(serialized, "_speedScale", 0.9f);
            SetConstant(serialized, "_gapScale", 1.3f);
            SetConstant(serialized, "_walkTime", 7f);
            SetConstant(serialized, "_railOpenTime", 6f);
            SetConstant(serialized, "_trainSpeed", 14f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(serialized.targetObject);
        }

        private static void SetConstant(SerializedObject serialized, string field, float value) =>
            Property(serialized, field).animationCurveValue = AnimationCurve.Constant(0f, 100f, value);

        private static void CreateLanes()
        {
            if (AssetDatabase.LoadAssetAtPath<LaneConfigSO>(LanesPath) != null) return;
            Copy(LanesSource, LanesPath);
            var serialized = new SerializedObject(Load<LaneConfigSO>(LanesPath));
            Property(serialized, "_difficulty").objectReferenceValue = Load<DifficultySO>(DifficultyPath);

            SerializedProperty layout = Property(serialized, "_fixedLayout");
            layout.arraySize = Layout.Length;
            for (int i = 0; i < Layout.Length; i++) layout.GetArrayElementAtIndex(i).intValue = (int)Layout[i];

            SerializedProperty columns = Property(serialized, "_fixedColumns");
            columns.arraySize = Columns.Length;
            for (int i = 0; i < Columns.Length; i++)
                columns.GetArrayElementAtIndex(i).vector2IntValue = Columns[i];

            // Solo la última calle tiene ambulancia, y en cada ciclo: la lección siempre se ve.
            Property(serialized, "_emergencyFirstRow").intValue = EmergencyRow;
            Property(serialized, "_emergencyStreetInterval").intValue = 1;
            Property(serialized, "_emergencyCycleInterval").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(serialized.targetObject);
        }

        private static void CreateData()
        {
            if (AssetDatabase.LoadAssetAtPath<TutorialSO>(DataPath) != null) return;
            var data = ScriptableObject.CreateInstance<TutorialSO>();
            var serialized = new SerializedObject(data);
            SerializedProperty steps = Property(serialized, "_steps");
            steps.arraySize = Steps.Length;
            for (int i = 0; i < Steps.Length; i++)
            {
                SerializedProperty step = steps.GetArrayElementAtIndex(i);
                step.FindPropertyRelative("_lessonRow").intValue = Steps[i].Lesson;
                step.FindPropertyRelative("_goalRow").intValue = Steps[i].Goal;
                step.FindPropertyRelative("_taskKey").stringValue = Steps[i].Task;
                SerializedProperty rules = step.FindPropertyRelative("_rules");
                rules.arraySize = Steps[i].Rules.Length;
                for (int j = 0; j < Steps[i].Rules.Length; j++)
                    rules.GetArrayElementAtIndex(j).objectReferenceValue =
                        Load<TrafficRuleSO>(RuleFolder + Steps[i].Rules[j] + ".asset");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(data, DataPath);
        }

        private static void CheckLayout()
        {
            var lanes = Load<LaneConfigSO>(LanesPath);
            var data = Load<TutorialSO>(DataPath);
            lanes.ClearLayout();
            int problems = 0;
            foreach (TutorialSO.Step step in data.Steps)
            {
                bool crossing = false;
                for (int row = step.LessonRow; row <= step.GoalRow; row++)
                    crossing |= lanes.GetLaneType(row) != LaneType.Safe;
                if (lanes.GetLaneType(step.LessonRow) == LaneType.Safe &&
                    lanes.GetLaneType(step.GoalRow) == LaneType.Safe && crossing) continue;
                Debug.LogError($"Parada {step.LessonRow}-{step.GoalRow}: debe ir de pasto a pasto con un cruce.");
                problems++;
            }
            if (!lanes.IsBridgeStreet(BridgeRow)) { Debug.LogError("La avenida no tiene puente."); problems++; }
            if (!lanes.IsEmergencyStreet(EmergencyRow)) { Debug.LogError("Falta la ambulancia."); problems++; }
            if (lanes.IsEmergencyStreet(3) || lanes.IsBridgeStreet(3))
            {
                Debug.LogError("La primera calle debe tener solo cebra y semáforo.");
                problems++;
            }
            Debug.Log($"Recorrido de la práctica revisado: {problems} problema(s).");
        }

        // ---------- Game ----------

        private static void BuildGame(Scene scene)
        {
            LaneGenerator lanes = Shared.Find<LaneGenerator>(scene);
            GameSession session = Shared.Find<GameSession>(scene);
            var player = Shared.Get<GridMovement>(session, "_movement");
            var data = Load<TutorialSO>(DataPath);
            int startRow = Property(new SerializedObject(player), "_initialCell").vector2IntValue.y;
            if (startRow >= data.Steps[0].LessonRow)
                throw new InvalidOperationException("El jugador empieza después de la primera lección.");
            Shared.Set(lanes, "_practiceConfig", Load<LaneConfigSO>(LanesPath));

            // Piezas ya estilizadas de Game, para repetir el estilo de la tarea 16.
            ResultPanel result = Shared.Find<ResultPanel>(scene);
            var oldRoot = Shared.Get<GameObject>(result, "_root");
            Transform oldCard = Shared.Child(oldRoot.transform, "ResultCard");
            var templates = new Templates
            {
                Look = Ui.LoadLook(),
                Panel = oldRoot,
                Text = Shared.Child(oldCard, "ResultScore").GetComponent<TMP_Text>(),
                Title = Shared.Child(oldCard, "ResultTitle").GetComponent<TMP_Text>(),
                Button = Shared.Get<Button>(result, "_retry")
            };

            var pauseRoot = Shared.Get<GameObject>(Shared.Find<PauseController>(scene), "_root");
            var popupRoot = Shared.Get<GameObject>(Shared.Find<InfractionPopup>(scene), "_root");
            Transform canvas = pauseRoot.transform.parent;
            Transform previous = canvas.Find(RootName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);

            RectTransform root = NewRect(canvas, RootName);
            Fill(root);
            // Debajo de la pausa, el mensaje de infracción y el folleto.
            int index = pauseRoot.transform.GetSiblingIndex();
            if (popupRoot.transform.parent == canvas)
                index = Mathf.Min(index, popupRoot.transform.GetSiblingIndex());
            root.SetSiblingIndex(index);

            TutorialController controller = session.GetComponent<TutorialController>();
            if (controller == null) controller = session.gameObject.AddComponent<TutorialController>();

            RectTransform banner = BuildBanner(templates, root, controller);
            BuildLesson(templates, root, controller);
            BuildMessage(templates, root, controller);

            Shared.Set(controller, "_data", data);
            Shared.Set(controller, "_session", session);
            Shared.Set(controller, "_events", Shared.Find<EventBus>(scene));
            Shared.Set(controller, "_player", player);
            Shared.Set(controller, "_texts", Shared.Get<TextCatalogSO>(result, "_texts"));
            Shared.Set(controller, "_eventSystem", Shared.Find<EventSystem>(scene));
            GameObject hearts = Shared.FindObject(scene, "HUDHearts");
            if (hearts == null) throw new InvalidOperationException("Ejecuta antes el menú 12 (tarea 16)");
            SetArray(controller, "_hiddenInPractice", hearts);
            banner.gameObject.SetActive(false);
        }

        private static RectTransform BuildBanner(Templates templates, RectTransform root,
            TutorialController controller)
        {
            RectTransform banner = NewRect(root, "TutorialBanner", typeof(Image));
            banner.anchorMin = banner.anchorMax = banner.pivot = new Vector2(0.5f, 0f);
            banner.anchoredPosition = new Vector2(0f, 32f);
            banner.sizeDelta = new Vector2(1400f, 128f);
            Ui.StylePanel(banner, templates.Look, false);
            banner.GetComponent<Image>().raycastTarget = false;

            TMP_Text label = Label(templates.Text, banner, "BannerText", 36f);
            Fill(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(40f, 12f);
            label.rectTransform.offsetMax = new Vector2(-40f, -12f);

            Shared.Set(controller, "_banner", banner.gameObject);
            Shared.Set(controller, "_bannerLabel", label);
            return banner;
        }

        private static void BuildLesson(Templates templates, RectTransform root, TutorialController controller)
        {
            RectTransform card = NewPanel(templates, root, "LessonPanel", out GameObject panel);
            card.sizeDelta = new Vector2(1640f, 1000f);

            TMP_Text title = Heading(templates, card, "LessonTitle", "tutorial.title", templates.Title.fontSize);
            Place(title.rectTransform, 820f, 24f, 1560f, 76f);

            // La misma ficha que el folleto.
            var brochure = Load<GameObject>(BrochurePath).GetComponent<BrochureScreen>();
            RulePageView source = Shared.Get<RulePageView>(brochure, "_view");
            RulePageView view = Object.Instantiate(source, card, false);
            view.name = "RulePage";
            Place((RectTransform)view.transform, 820f, 108f, 1560f, 704f);

            TMP_Text task = Label(templates.Text, card, "TaskText", 34f);
            task.color = new Color(1f, 0.82f, 0.2f);
            Place(task.rectTransform, 820f, 822f, 1520f, 84f);

            Button button = NewButton(templates.Button, card, "LessonButton", SoundId.ButtonClick);
            Place((RectTransform)button.transform, 820f, 914f, 376f, 72f);

            FitLabel(button);

            Finish(templates, panel, card);
            Shared.Set(controller, "_lessonRoot", panel);
            Shared.Set(controller, "_page", view);
            Shared.Set(controller, "_task", task);
            Shared.Set(controller, "_lessonButton", button);
            Shared.Set(controller, "_lessonButtonLabel", Unlocalize(button));
        }

        private static void BuildMessage(Templates templates, RectTransform root, TutorialController controller)
        {
            RectTransform card = NewPanel(templates, root, "MessagePanel", out GameObject panel);
            card.sizeDelta = new Vector2(1100f, 580f);

            TMP_Text title = Label(templates.Title, card, "MessageTitle", templates.Title.fontSize);
            Place(title.rectTransform, 550f, 40f, 1020f, 90f);

            TMP_Text body = Label(templates.Text, card, "MessageBody", 38f);
            Place(body.rectTransform, 550f, 150f, 960f, 200f);

            Button primary = NewButton(templates.Button, card, "MessageButton", SoundId.ButtonClick);
            Place((RectTransform)primary.transform, 550f, 376f, 376f, 72f);

            Button menu = NewButton(templates.Button, card, "MessageMenuButton", SoundId.ButtonBack);
            Place((RectTransform)menu.transform, 550f, 470f, 376f, 72f);
            SetKey(menu, "tutorial.toMenu");
            FitLabel(primary);
            FitLabel(menu);

            Finish(templates, panel, card);
            Shared.Set(controller, "_messageRoot", panel);
            Shared.Set(controller, "_messageTitle", title);
            Shared.Set(controller, "_messageBody", body);
            Shared.Set(controller, "_messageButton", primary);
            Shared.Set(controller, "_messageButtonLabel", Unlocalize(primary));
            Shared.Set(controller, "_menuButton", menu);
        }

        // Fondo oscuro copiado de la pantalla final, con una tarjeta vacía al centro.
        private static RectTransform NewPanel(Templates templates, RectTransform root, string name,
            out GameObject panel)
        {
            panel = Object.Instantiate(templates.Panel, root, false);
            panel.name = name;
            panel.SetActive(true);
            Fill((RectTransform)panel.transform);
            for (int i = panel.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(panel.transform.GetChild(i).gameObject);
            panel.GetComponent<Image>().raycastTarget = true;

            RectTransform card = NewRect(panel.transform, name + "Card", typeof(Image));
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            return card;
        }

        private static void Finish(Templates templates, GameObject panel, RectTransform card)
        {
            RectTransform shadow = Ui.StylePanel(card, templates.Look, true);
            PopupAnimator animator = panel.GetComponent<PopupAnimator>();
            if (animator == null) throw new InvalidOperationException("Ejecuta antes el menú 12 (tarea 16)");
            SetArray(animator, "_targets", shadow, card);
            panel.SetActive(false);
        }

        // ---------- Portada ----------

        private static void BuildMenu(Scene scene)
        {
            MainMenuController controller = Shared.Find<MainMenuController>(scene);
            var play = Shared.Get<Button>(controller, "_play");
            GameObject brochureObject = Shared.FindObject(scene, "BrochureButton");
            if (brochureObject == null) throw new InvalidOperationException("Ejecuta antes el menú 22 (tarea 27)");
            var brochure = brochureObject.GetComponent<Button>();

            GameObject old = Shared.FindObject(scene, "TutorialButton");
            if (old != null) Object.DestroyImmediate(old);
            Button tutorial = NewButton(brochure, brochure.transform.parent, "TutorialButton", SoundId.ButtonClick);
            SetKey(tutorial, "menu.tutorial");
            tutorial.transform.SetSiblingIndex(brochure.transform.GetSiblingIndex());

            // Tutorial y Folleto comparten fila: el panel de la portada no cambia de alto.
            var playRect = (RectTransform)play.transform;
            var brochureRect = (RectTransform)brochure.transform;
            const float gap = 12f;
            float width = (playRect.sizeDelta.x - gap) * 0.5f;
            float offset = (width + gap) * 0.5f;
            var size = new Vector2(width, playRect.sizeDelta.y);
            float y = brochureRect.anchoredPosition.y;
            Resize(brochureRect, new Vector2(playRect.anchoredPosition.x + offset, y), size);
            Resize((RectTransform)tutorial.transform, new Vector2(playRect.anchoredPosition.x - offset, y), size);
            FitLabel(brochure);
            FitLabel(tutorial);

            BuildOffer(scene, controller, play);
            Shared.Set(controller, "_tutorial", tutorial);
        }

        private static void BuildOffer(Scene scene, MainMenuController controller, Button play)
        {
            Transform canvas = play.GetComponentInParent<Canvas>().rootCanvas.transform;
            Transform previous = canvas.Find(OfferName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            Ui.Look look = Ui.LoadLook();

            RectTransform root = NewRect(canvas, OfferName, typeof(Image), typeof(CanvasGroup),
                typeof(PopupAnimator));
            Fill(root);
            root.SetAsLastSibling();
            root.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

            RectTransform card = NewRect(root, "OfferCard", typeof(Image));
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(900f, 360f);

            TMP_Text label = play.GetComponentInChildren<TMP_Text>(true);
            TMP_Text body = Object.Instantiate(label, card, false);
            body.name = "OfferText";
            Shared.SetKey(body.gameObject, "tutorial.offer");
            Style(body, 40f);
            Place(body.rectTransform, 450f, 44f, 800f, 160f);

            Button practice = NewButton(play, card, "OfferPracticeButton", SoundId.ButtonClick);
            SetKey(practice, "tutorial.practice");
            Place((RectTransform)practice.transform, 250f, 236f, 360f, 72f);
            Button skip = NewButton(play, card, "OfferPlayButton", SoundId.ButtonClick);
            SetKey(skip, "tutorial.offer.play");
            Place((RectTransform)skip.transform, 650f, 236f, 360f, 72f);
            FitLabel(practice);
            FitLabel(skip);
            // El teclado no sale de la pregunta hacia los botones de atrás.
            Link(practice, skip);
            Link(skip, practice);

            RectTransform shadow = Ui.StylePanel(card, look, true);
            PopupAnimator animator = root.GetComponent<PopupAnimator>();
            Shared.Set(animator, "_style", look.Style);
            SetArray(animator, "_targets", shadow, card);
            root.gameObject.SetActive(false);

            Shared.Set(controller, "_offer", root.gameObject);
            Shared.Set(controller, "_offerPractice", practice);
            Shared.Set(controller, "_offerPlay", skip);
        }

        private static void Link(Button button, Button other)
        {
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = other,
                selectOnRight = other,
                selectOnUp = other,
                selectOnDown = other
            };
            EditorUtility.SetDirty(button);
        }

        // ---------- Piezas ----------

        private static Button NewButton(Button source, Transform parent, string name, SoundId click)
        {
            Button button = Object.Instantiate(source, parent, false);
            button.name = name;
            button.gameObject.SetActive(true);
            button.interactable = true;
            UIButtonSound sound = button.GetComponent<UIButtonSound>();
            if (sound == null) sound = button.gameObject.AddComponent<UIButtonSound>();
            var serialized = new SerializedObject(sound);
            Property(serialized, "_click").intValue = (int)click;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        // El texto copiado conserva el ancho del botón original: aquí sigue al tamaño nuevo.
        private static void FitLabel(Button button)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            Fill(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(12f, 4f);
            label.rectTransform.offsetMax = new Vector2(-12f, -4f);
            Style(label, label.enableAutoSizing ? label.fontSizeMax : label.fontSize);
            EditorUtility.SetDirty(label.rectTransform);
            Shared.Record(label.rectTransform);
            Shared.Record(label);
        }

        private static void SetKey(Button button, string key)
        {
            LocalizeStringEvent localized = button.GetComponentInChildren<LocalizeStringEvent>(true);
            if (localized == null) throw new InvalidOperationException(button.name + " no tiene texto");
            Shared.SetKey(localized.gameObject, key);
        }

        // El texto de estos botones cambia según el momento: lo pone el controlador.
        private static TMP_Text Unlocalize(Button button)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            var localize = label.GetComponent<LocalizeStringEvent>();
            if (localize != null) Object.DestroyImmediate(localize);
            label.text = string.Empty;
            EditorUtility.SetDirty(label);
            return label;
        }

        private static TMP_Text Heading(Templates templates, Transform parent, string name, string key, float size)
        {
            TMP_Text label = Object.Instantiate(templates.Title, parent, false);
            label.name = name;
            label.gameObject.SetActive(true);
            Shared.SetKey(label.gameObject, key);
            Style(label, size);
            return label;
        }

        private static TMP_Text Label(TMP_Text source, Transform parent, string name, float size)
        {
            TMP_Text label = Object.Instantiate(source, parent, false);
            label.name = name;
            var localize = label.GetComponent<LocalizeStringEvent>();
            if (localize != null) Object.DestroyImmediate(localize);
            label.gameObject.SetActive(true);
            label.text = string.Empty;
            Style(label, size);
            return label;
        }

        private static void Style(TMP_Text label, float size)
        {
            label.textWrappingMode = TextWrappingModes.Normal;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = size * 0.6f;
            label.raycastTarget = false;
            EditorUtility.SetDirty(label);
        }

        private static RectTransform NewRect(Transform parent, string name, params Type[] components)
        {
            var created = new GameObject(name, typeof(RectTransform));
            created.layer = parent.gameObject.layer;
            created.transform.SetParent(parent, false);
            foreach (Type type in components) created.AddComponent(type);
            return (RectTransform)created.transform;
        }

        private static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        // centerX se mide desde la izquierda del padre y top desde arriba. El pivote central deja
        // que el rebote de los botones crezca desde el medio.
        private static void Place(RectTransform rect, float centerX, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(centerX, -top - height * 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            EditorUtility.SetDirty(rect);
        }

        private static void Resize(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            EditorUtility.SetDirty(rect);
            Shared.Record(rect);
        }

        private static void SetArray(Object target, string field, params Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = Property(serialized, field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Shared.Record(target);
        }

        private static SerializedProperty Property(SerializedObject serialized, string field)
        {
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
                throw new InvalidOperationException(serialized.targetObject.GetType().Name + " sin campo " + field);
            return property;
        }

        private static void Copy(string source, string destination)
        {
            if (!AssetDatabase.CopyAsset(source, destination))
                throw new InvalidOperationException("No se pudo copiar " + source);
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("No se encontró " + path);
            return asset;
        }
    }
}
