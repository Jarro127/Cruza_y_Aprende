using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;
using Ui = CruzaYAprende.EditorTools.Tarea16Setup;

namespace CruzaYAprende.EditorTools
{
    // Arma el folleto: prefab, botones en portada, pausa y pantalla final. Va después del menú 21;
    // repetirlo si se repiten los menús 13, 14, 16 o 21, o se regenera Game o MainMenu.
    public static class Tarea27Setup
    {
        private const string MenuScene = "Assets/Scenes/MainMenu.unity";
        private const string PrefabPath = "Assets/Prefabs/UI/Brochure.prefab";
        private const string ConfigPath = "Assets/Data/UI/Brochure_Default.asset";
        private const string PauseActionPath = "Assets/Data/Grid/Input_Pause.asset";
        private const string RuleFolder = "Assets/Data/Rules/";
        private const string InstanceName = "Brochure";
        private const float CardWidth = 1640f;
        private const float CardHeight = 1000f;
        private const float ButtonRowTop = 892f;
        private const float PauseCardHeight = 734f;
        private const float PauseStep = 88f;

        private static readonly Color Gold = new Color(1f, 0.82f, 0.2f);
        private static readonly Color Inset = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color Good = new Color(0.45f, 0.85f, 0.45f);
        private static readonly Color Bad = new Color(1f, 0.5f, 0.42f);

        private static readonly string[] Pedestrian =
            { "R01_Semaforo", "R02_Cebra", "R06_BarreraTren", "R07_PuentePeatonal", "R08_CederPaso" };
        private static readonly string[] Driver = { "R01_Semaforo", "R04_AltoTotal", "R06_BarreraTren" };

        // Valores iniciales de la tabla es-MX; si la clave ya tiene texto, no se pisa.
        private static readonly string[,] Texts =
        {
            { "menu.brochure", "Folleto" },
            { "brochure.title", "Folleto" },
            { "brochure.section.pedestrian", "Peatón" },
            { "brochure.section.driver", "Conductor" },
            { "brochure.page", "{0} · {1} de {2}" },
            { "brochure.what", "Qué dice" },
            { "brochure.why", "Por qué importa" },
            { "brochure.yes", "Sí: hazlo así" },
            { "brochure.no", "No: error común" },
            { "brochure.tip", "Consejo" },
            { "brochure.previous", "Anterior" },
            { "brochure.index", "Índice" },
            { "brochure.next", "Siguiente" },
            { "brochure.close", "Cerrar" }
        };

        // TODO-REGLA: consejos generales de seguridad vial, sin verificar contra ningún reglamento.
        private static readonly string[,] Tips =
        {
            { "R01_Semaforo", "r01", "Aunque tu señal ya permita avanzar, mira a ambos lados antes de entrar." },
            { "R02_Cebra", "r02", "Antes de pisar la cebra, comprueba que los vehículos se hayan detenido." },
            { "R04_AltoTotal", "r04", "Ya detenido, revisa a ambos lados y vuelve a mirar antes de avanzar." },
            { "R06_BarreraTren", "r06", "Cerca de las vías, guarda el celular y atiende las luces y la campana." },
            { "R07_PuentePeatonal", "r07", "Antes de decidir por dónde cruzar, ubica la entrada del puente." },
            {
                "R08_CederPaso", "r08",
                "Cerca de la calle, baja el volumen de tus audífonos para oír la sirena a tiempo."
            }
        };

        private sealed class Templates
        {
            public Ui.Look Look;
            public GameObject Panel;
            public TMP_Text Text, Title;
            public Button Button;
        }

        [MenuItem("Tools/CruzaYAprende/22. Armar tarea 27")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 27.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            for (int i = 0; i < Texts.GetLength(0); i++) Tarea12Setup.AddText(Texts[i, 0], Texts[i, 1]);
            AddTips();
            CreateConfig();
            AssetDatabase.SaveAssets();

            // Cada escena se abre antes de cargar assets: abrirla puede descargar los que no estén en uso.
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            BuildPrefab(game);
            BuildGame(game);
            Save(game);

            Scene menu = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            BuildMenu(menu);
            Save(menu);

            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 27 armada: folleto en portada, pausa y pantalla final.");
        }

        private static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("No se pudo guardar " + scene.path);
        }

        // ---------- Datos ----------

        private static void AddTips()
        {
            for (int i = 0; i < Tips.GetLength(0); i++)
            {
                string key = "rule." + Tips[i, 1] + ".tip";
                Tarea12Setup.AddText(key, Tips[i, 2]);
                var serialized = new SerializedObject(Load<TrafficRuleSO>(RuleFolder + Tips[i, 0] + ".asset"));
                SerializedProperty entryKey = serialized.FindProperty("_tip.m_TableEntryReference.m_Key");
                SerializedProperty entryId = serialized.FindProperty("_tip.m_TableEntryReference.m_KeyId");
                // Una referencia cambiada a mano se respeta.
                if (!string.IsNullOrEmpty(entryKey.stringValue) || entryId.longValue != 0) continue;
                serialized.FindProperty("_tip.m_TableReference.m_TableCollectionName").stringValue = Shared.Table;
                entryKey.stringValue = key;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(serialized.targetObject);
            }
        }

        // Si el asset ya existe no se pisa: conserva el orden ajustado a mano.
        private static void CreateConfig()
        {
            if (AssetDatabase.LoadAssetAtPath<BrochureConfigSO>(ConfigPath) != null) return;
            var config = ScriptableObject.CreateInstance<BrochureConfigSO>();
            var serialized = new SerializedObject(config);
            SerializedProperty sections = serialized.FindProperty("_sections");
            sections.arraySize = 2;
            FillSection(sections.GetArrayElementAtIndex(0), "brochure.section.pedestrian",
                GameModes.Pedestrian, Pedestrian);
            FillSection(sections.GetArrayElementAtIndex(1), "brochure.section.driver", GameModes.Driver, Driver);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(config, ConfigPath);
        }

        private static void FillSection(SerializedProperty section, string titleKey, GameModes mode, string[] rules)
        {
            section.FindPropertyRelative("_titleKey").stringValue = titleKey;
            section.FindPropertyRelative("_mode").intValue = (int)mode;
            SerializedProperty list = section.FindPropertyRelative("_rules");
            list.arraySize = rules.Length;
            for (int i = 0; i < rules.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue =
                    Load<TrafficRuleSO>(RuleFolder + rules[i] + ".asset");
        }

        // ---------- Prefab ----------

        // Parte de piezas ya estilizadas de Game para repetir el estilo de la tarea 16.
        private static void BuildPrefab(Scene game)
        {
            ResultPanel result = Shared.Find<ResultPanel>(game);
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
            var catalog = Shared.Get<TextCatalogSO>(result, "_texts");
            var config = Load<BrochureConfigSO>(ConfigPath);

            // El folleto anterior se quita antes, para no copiar ni bloquear nada suyo.
            RemoveInstance(oldRoot.transform.parent);
            RectTransform root = NewRect(oldRoot.transform.parent, InstanceName, typeof(BrochureScreen));
            Fill(root);

            GameObject panel = Object.Instantiate(templates.Panel, root, false);
            panel.name = "BrochurePanel";
            Fill((RectTransform)panel.transform);
            for (int i = panel.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(panel.transform.GetChild(i).gameObject);
            // El fondo tapa los clics a lo que queda detrás.
            panel.GetComponent<Image>().raycastTarget = true;

            RectTransform card = NewRect(panel.transform, "BrochureCard", typeof(Image));
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(CardWidth, CardHeight);

            TMP_Text title = Heading(templates, card, "BrochureTitle", "brochure.title",
                templates.Title.fontSize, TextAlignmentOptions.Center);
            Stretch(title.rectTransform, 24f, 76f, 32f);

            var screen = root.GetComponent<BrochureScreen>();
            BuildIndex(templates, card, screen, config);
            BuildPage(templates, card, screen);

            RectTransform shadow = Ui.StylePanel(card, templates.Look, true);
            PopupAnimator animator = panel.GetComponent<PopupAnimator>();
            if (animator == null) throw new InvalidOperationException("Ejecuta antes el menú 12 (tarea 16)");
            SetArray(animator, "_targets", shadow, card);

            Shared.Set(screen, "_config", config);
            Shared.Set(screen, "_texts", catalog);
            Shared.Set(screen, "_root", panel);
            panel.SetActive(false);

            if (PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath) == null)
                throw new InvalidOperationException("No se pudo guardar " + PrefabPath);
            Object.DestroyImmediate(root.gameObject);
        }

        private static void BuildIndex(Templates templates, RectTransform card, BrochureScreen screen,
            BrochureConfigSO config)
        {
            RectTransform index = NewRect(card, "Index");
            Fill(index);

            var entries = new List<Object>();
            var icons = new List<Object>();
            var names = new List<Object>();
            float column = CardWidth / config.Sections.Count;
            for (int s = 0; s < config.Sections.Count; s++)
            {
                BrochureConfigSO.Section section = config.Sections[s];
                float center = column * (s + 0.5f);
                TMP_Text heading = Heading(templates, index, "Section" + (s + 1), section.TitleKey, 40f,
                    TextAlignmentOptions.Center);
                heading.color = Gold;
                Place(heading.rectTransform, center - (column - 60f) * 0.5f, 120f, column - 60f, 56f);

                for (int i = 0; i < section.Rules.Count; i++)
                {
                    Button entry = NewButton(templates.Button, index, "Entry" + (s + 1) + "_" + (i + 1), null, false);
                    PlaceCentered(entry, center, 240f + i * 112f, column - 60f, 96f);

                    TMP_Text label = entry.GetComponentInChildren<TMP_Text>(true);
                    var localize = label.GetComponent<LocalizeStringEvent>();
                    if (localize != null) Object.DestroyImmediate(localize);
                    label.text = string.Empty;
                    Style(label, 34f, TextAlignmentOptions.MidlineLeft);
                    Fill(label.rectTransform);
                    label.rectTransform.offsetMin = new Vector2(124f, 8f);
                    label.rectTransform.offsetMax = new Vector2(-24f, -8f);

                    RectTransform icon = NewRect(entry.transform, "Icon", typeof(Image));
                    icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0f, 0.5f);
                    icon.anchoredPosition = new Vector2(28f, 2f);
                    icon.sizeDelta = new Vector2(76f, 76f);
                    var image = icon.GetComponent<Image>();
                    image.preserveAspect = true;
                    image.raycastTarget = false;

                    entries.Add(entry);
                    icons.Add(image);
                    names.Add(label);
                }
            }

            Button close = NewButton(templates.Button, index, "IndexCloseButton", "brochure.close", true);
            PlaceCentered(close, CardWidth * 0.5f, ButtonRowTop + 38f, 376f, 72f);

            Shared.Set(screen, "_index", index.gameObject);
            Shared.Set(screen, "_indexClose", close);
            SetArray(screen, "_entries", entries.ToArray());
            SetArray(screen, "_entryIcons", icons.ToArray());
            SetArray(screen, "_entryNames", names.ToArray());
        }

        private static void BuildPage(Templates templates, RectTransform card, BrochureScreen screen)
        {
            RectTransform page = NewRect(card, "Page");
            Fill(page);

            TMP_Text position = Label(templates.Text, page, "PagePosition", 30f, TextAlignmentOptions.Center);
            position.color = Gold;
            Stretch(position.rectTransform, 108f, 44f, 32f);

            RulePageView view = BuildPageView(templates, page);
            Stretch((RectTransform)view.transform, 168f, 704f, 40f);

            string[] names = { "PreviousButton", "IndexButton", "NextButton", "PageCloseButton" };
            string[] keys = { "brochure.previous", "brochure.index", "brochure.next", "brochure.close" };
            string[] fields = { "_previous", "_toIndex", "_next", "_pageClose" };
            const float width = 360f;
            const float gap = 28f;
            float first = (CardWidth - (width + gap) * names.Length + gap) * 0.5f + width * 0.5f;
            for (int i = 0; i < names.Length; i++)
            {
                Button button = NewButton(templates.Button, page, names[i], keys[i], fields[i] == "_pageClose");
                PlaceCentered(button, first + i * (width + gap), ButtonRowTop + 38f, width, 72f);
                Shared.Set(screen, fields[i], button);
            }

            Shared.Set(screen, "_page", page.gameObject);
            Shared.Set(screen, "_view", view);
            Shared.Set(screen, "_position", position);
            page.gameObject.SetActive(false);
        }

        // La ficha en una página de 1560×704: señal a la izquierda y textos a la derecha.
        private static RulePageView BuildPageView(Templates templates, RectTransform parent)
        {
            RectTransform page = NewRect(parent, "RulePage", typeof(Image), typeof(RulePageView));
            Sliced(page.GetComponent<Image>(), templates.Look.Panel, Inset);

            RectTransform frame = NewRect(page, "Frame", typeof(Image));
            Fill(frame);
            var frameImage = frame.GetComponent<Image>();
            Sliced(frameImage, templates.Look.Border, Color.white);

            RectTransform band = NewRect(page, "Band", typeof(Image));
            Stretch(band, 10f, 12f, 24f);
            var bandImage = band.GetComponent<Image>();
            Sliced(bandImage, templates.Look.Panel, Color.white);
            bandImage.pixelsPerUnitMultiplier = 5f;

            RectTransform icon = NewRect(page, "Icon", typeof(Image));
            Place(icon, 50f, 52f, 320f, 320f);
            var iconImage = icon.GetComponent<Image>();
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;

            TMP_Text ruleName = Label(templates.Text, page, "RuleName", 46f, TextAlignmentOptions.Top);
            ruleName.fontStyle = FontStyles.Bold;
            Place(ruleName.rectTransform, 30f, 398f, 360f, 170f);

            TMP_Text citation = Label(templates.Text, page, "Citation", 22f, TextAlignmentOptions.Bottom);
            Place(citation.rectTransform, 30f, 574f, 360f, 108f);
            citation.gameObject.SetActive(false);

            Section(templates, page, "What", "brochure.what", Gold, 430f, 34f, 1100f, 88f, out TMP_Text what);
            Section(templates, page, "Why", "brochure.why", Gold, 430f, 180f, 1100f, 88f, out TMP_Text why);

            RectTransform yesBox = Box(templates, page, "YesBox", 420f, 328f, 550f, 200f, Good);
            Section(templates, yesBox, "Yes", "brochure.yes", Good, 20f, 14f, 510f, 128f, out TMP_Text yes);
            RectTransform noBox = Box(templates, page, "NoBox", 990f, 328f, 550f, 200f, Bad);
            Section(templates, noBox, "No", "brochure.no", Bad, 20f, 14f, 510f, 128f, out TMP_Text no);

            RectTransform tipBox = Box(templates, page, "TipBox", 420f, 548f, 1120f, 134f, Gold);
            Section(templates, tipBox, "Tip", "brochure.tip", Gold, 20f, 12f, 1080f, 66f, out TMP_Text tip);

            var view = page.GetComponent<RulePageView>();
            SetArray(view, "_accents", bandImage, frameImage);
            Shared.Set(view, "_icon", iconImage);
            Shared.Set(view, "_name", ruleName);
            Shared.Set(view, "_what", what);
            Shared.Set(view, "_why", why);
            Shared.Set(view, "_yes", yes);
            Shared.Set(view, "_no", no);
            Shared.Set(view, "_tip", tip);
            Shared.Set(view, "_tipBox", tipBox.gameObject);
            Shared.Set(view, "_citation", citation);
            return view;
        }

        private static RectTransform Box(Templates templates, RectTransform parent, string name,
            float x, float top, float width, float height, Color color)
        {
            RectTransform box = NewRect(parent, name, typeof(Image));
            Place(box, x, top, width, height);
            Sliced(box.GetComponent<Image>(), templates.Look.Panel, Inset);

            RectTransform frame = NewRect(box, "Frame", typeof(Image));
            Fill(frame);
            Sliced(frame.GetComponent<Image>(), templates.Look.Border, color);
            return box;
        }

        private static void Section(Templates templates, RectTransform parent, string name, string key, Color color,
            float x, float top, float width, float bodyHeight, out TMP_Text body)
        {
            TMP_Text heading = Heading(templates, parent, name + "Title", key, 30f, TextAlignmentOptions.Left);
            heading.color = color;
            Place(heading.rectTransform, x, top, width, 40f);

            body = Label(templates.Text, parent, name + "Body", 30f, TextAlignmentOptions.TopLeft);
            Place(body.rectTransform, x, top + 44f, width, bodyHeight);
        }

        // ---------- Escenas ----------

        private static void BuildGame(Scene scene)
        {
            PauseController pause = Shared.Find<PauseController>(scene);
            var pauseRoot = Shared.Get<GameObject>(pause, "_root");
            var card = (RectTransform)Shared.Child(pauseRoot.transform, "ResultCard");
            var restart = Shared.Get<Button>(pause, "_restart");
            var toMenu = Shared.Get<Button>(pause, "_menu");

            Transform old = card.Find("PauseBrochureButton");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Button open = NewButton(restart, card, "PauseBrochureButton", "menu.brochure", false);
            open.transform.SetSiblingIndex(restart.transform.GetSiblingIndex() + 1);

            // El botón entra entre Reiniciar y Menú; lo de abajo baja un lugar.
            float x = ((RectTransform)restart.transform).anchoredPosition.x;
            float y = ((RectTransform)restart.transform).anchoredPosition.y;
            Move((RectTransform)open.transform, new Vector2(x, y - PauseStep));
            Move((RectTransform)toMenu.transform, new Vector2(x, y - PauseStep * 2f));
            // Posiciones absolutas (las de la tarea 20 más un lugar) para poder repetir el menú.
            MoveY(card, "MusicLabel", -524f);
            MoveY(card, "MusicSlider", -524f);
            MoveY(card, "SfxLabel", -588f);
            MoveY(card, "SfxSlider", -588f);
            MoveY(card, "MuteButton", -670f);

            card.sizeDelta = new Vector2(card.sizeDelta.x, PauseCardHeight);
            Shared.Record(card);
            // Vuelve a ajustar la sombra al nuevo alto.
            Ui.StylePanel(card, Ui.LoadLook(), true);

            BrochureScreen screen = AddInstance(scene, pauseRoot.transform.parent);
            Shared.Set(screen, "_eventSystem", Shared.Find<EventSystem>(scene));
            SetArray(screen, "_openers", open);
            Shared.Set(pause, "_brochure", screen);

            RunSummaryScreen summary = Shared.Find<RunSummaryScreen>(scene);
            var summaryRoot = Shared.Get<GameObject>(summary, "_root");
            Button fromSummary = null;
            foreach (Button button in summaryRoot.GetComponentsInChildren<Button>(true))
                if (button.name == "RunBrochureButton") fromSummary = button;
            if (fromSummary == null) throw new InvalidOperationException("Ejecuta antes el menú 21 (tarea 26)");
            fromSummary.gameObject.SetActive(true);
            EditorUtility.SetDirty(fromSummary.gameObject);
            Shared.Record(fromSummary.gameObject);
            SetSound(fromSummary, false);
            Shared.Set(summary, "_openBrochure", fromSummary);
            Shared.Set(summary, "_brochure", screen);
        }

        private static void BuildMenu(Scene scene)
        {
            MainMenuController controller = Shared.Find<MainMenuController>(scene);
            var play = Shared.Get<Button>(controller, "_play");
            var driver = Shared.Get<Button>(controller, "_playDriver");
            var quit = Shared.Get<Button>(controller, "_quit");
            GameObject panelObject = Shared.FindObject(scene, "PortadaPanel");
            if (panelObject == null || driver == null)
                throw new InvalidOperationException("Ejecuta primero los menús 13 y 14.");

            GameObject old = Shared.FindObject(scene, "BrochureButton");
            if (old != null) Object.DestroyImmediate(old);
            Button open = NewButton(play, play.transform.parent, "BrochureButton", "menu.brochure", false);
            open.transform.SetSiblingIndex(driver.transform.GetSiblingIndex() + 1);

            // El panel crece hacia abajo para el cuarto botón.
            var panel = (RectTransform)panelObject.transform;
            panel.anchoredPosition = new Vector2(370f, -188f);
            panel.sizeDelta = new Vector2(500f, 516f);
            Shared.Record(panel);
            Ui.Look look = Ui.LoadLook();
            Ui.StylePanel(panel, look, true);
            panel.GetComponent<Image>().color = look.Style.MenuPanel;

            MoveY((RectTransform)play.transform, -26f);
            MoveY((RectTransform)driver.transform, -134f);
            MoveY((RectTransform)open.transform, -242f);
            MoveY((RectTransform)quit.transform, -350f);

            BrochureScreen screen = AddInstance(scene, play.transform.parent);
            Shared.Set(screen, "_eventSystem", Shared.Find<EventSystem>(scene));
            Shared.Set(screen, "_back", Load<InputActionReference>(PauseActionPath));
            SetArray(screen, "_openers", open);
        }

        private static BrochureScreen AddInstance(Scene scene, Transform canvas)
        {
            RemoveInstance(canvas);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(PrefabPath), scene);
            instance.transform.SetParent(canvas, false);
            // Último hermano: se dibuja encima de la pausa y de la pantalla final.
            instance.transform.SetAsLastSibling();
            return instance.GetComponent<BrochureScreen>();
        }

        private static void RemoveInstance(Transform canvas)
        {
            Transform previous = canvas.Find(InstanceName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
        }

        // ---------- Piezas ----------

        // Con clave, el texto sale de la tabla; sin ella, lo pone el código del folleto.
        private static Button NewButton(Button source, Transform parent, string name, string key, bool isBack)
        {
            Button button = Object.Instantiate(source, parent, false);
            button.name = name;
            button.gameObject.SetActive(true);
            button.interactable = true;
            SetSound(button, isBack);
            if (key == null) return button;

            LocalizeStringEvent localized = button.GetComponentInChildren<LocalizeStringEvent>(true);
            if (localized == null) throw new InvalidOperationException(source.name + " no tiene texto");
            Shared.SetKey(localized.gameObject, key);
            return button;
        }

        private static void SetSound(Button button, bool isBack)
        {
            UIButtonSound sound = button.GetComponent<UIButtonSound>();
            if (sound == null) sound = button.gameObject.AddComponent<UIButtonSound>();
            var serialized = new SerializedObject(sound);
            serialized.FindProperty("_click").intValue = (int)(isBack ? SoundId.ButtonBack : SoundId.ButtonClick);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Shared.Record(sound);
        }

        private static TMP_Text Heading(Templates templates, Transform parent, string name, string key, float size,
            TextAlignmentOptions alignment)
        {
            TMP_Text label = Object.Instantiate(templates.Title, parent, false);
            label.name = name;
            label.gameObject.SetActive(true);
            Shared.SetKey(label.gameObject, key);
            Style(label, size, alignment);
            return label;
        }

        private static TMP_Text Label(TMP_Text source, Transform parent, string name, float size,
            TextAlignmentOptions alignment)
        {
            TMP_Text label = Object.Instantiate(source, parent, false);
            label.name = name;
            var localize = label.GetComponent<LocalizeStringEvent>();
            if (localize != null) Object.DestroyImmediate(localize);
            label.gameObject.SetActive(true);
            label.text = string.Empty;
            Style(label, size, alignment);
            return label;
        }

        private static void Style(TMP_Text label, float size, TextAlignmentOptions alignment)
        {
            label.richText = true;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.alignment = alignment;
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

        // Ancho completo menos un margen lateral; top es la distancia desde el borde superior.
        private static void Stretch(RectTransform rect, float top, float height, float side)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(side, -top - height);
            rect.offsetMax = new Vector2(-side, -top);
            EditorUtility.SetDirty(rect);
        }

        // x y top se miden desde la esquina superior izquierda del padre.
        private static void Place(RectTransform rect, float x, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
            EditorUtility.SetDirty(rect);
        }

        // Pivote central, como los botones de la tarea 16, para que el rebote crezca desde el medio.
        private static void PlaceCentered(Button button, float centerX, float centerTop, float width, float height)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(centerX, -centerTop);
            rect.sizeDelta = new Vector2(width, height);
            EditorUtility.SetDirty(rect);
        }

        private static void Move(RectTransform rect, Vector2 position)
        {
            rect.anchoredPosition = position;
            EditorUtility.SetDirty(rect);
            Shared.Record(rect);
        }

        private static void MoveY(RectTransform rect, float y) =>
            Move(rect, new Vector2(rect.anchoredPosition.x, y));

        private static void MoveY(Transform parent, string child, float y) =>
            MoveY((RectTransform)Shared.Child(parent, child), y);

        private static void Sliced(Image image, Sprite sprite, Color color)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
        }

        private static void SetArray(Object target, string field, params Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null) throw new InvalidOperationException(target.GetType().Name + " sin campo " + field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Shared.Record(target);
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("No se encontró " + path);
            return asset;
        }
    }
}
