using System;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;
using Shapes = CruzaYAprende.EditorTools.Tarea6Setup;
using Art = CruzaYAprende.EditorTools.Tarea8Setup;
using Ground = CruzaYAprende.EditorTools.Tarea11Setup;
using Ui = CruzaYAprende.EditorTools.Tarea16Setup;

namespace CruzaYAprende.EditorTools
{
    // Modo Conductor: datos, regla R04, paso del auto en RoadLane, Game y portada.
    // Se puede ejecutar de nuevo. Va después del menú 13; repetirlo si se regenera Game o MainMenu.
    public static class Tarea18Setup
    {
        private const string MenuScene = "Assets/Scenes/MainMenu.unity";
        private const string RoadPrefab = "Assets/Prefabs/Lanes/RoadLane.prefab";
        private const string LanesPath = "Assets/Data/Lanes/Lanes_Default.asset";
        private const string DriverPath = "Assets/Data/Session/Driver_Default.asset";
        private const string BrakePath = "Assets/Data/Grid/Input_Brake.asset";
        private const string CatalogPath = "Assets/Data/Texts/Texts_esMX.asset";
        private const string PackPath = "Assets/Data/Countries/MX_NuevoLeon.asset";
        private const string RuleFolder = "Assets/Data/Rules/";
        private const string CrossingName = "DriverCrossing";
        private const string CarName = "CarModel";
        private const string HudName = "DriverStopPanel";
        private const string ModeName = "DriverMode";

        // TODO-REGLA: verificar el texto borrador de R04 y su fundamento contra el reglamento vigente.
        private static readonly string[,] Texts =
        {
            { "rule.r04.name", "Haz alto total" },
            { "rule.r04.message", "Entraste sin detenerte. Ante el ALTO, mantén Espacio hasta completar el alto." },
            { "menu.play.pedestrian", "Jugar: peatón" },
            { "menu.play.driver", "Jugar: conductor" },
            { "hud.mode.driver", "Conductor" },
            { "game.instructions.driver",
                "WASD o flechas: moverte. Entra a la calle por el paso marcado. En ALTO, mantén Espacio. Esc: pausa." },
            { "driver.stop.prompt", "ALTO: mantén Espacio para detenerte" },
            { "driver.stop.done", "Alto completado: avanza cuando haya hueco" }
        };

        [MenuItem("Tools/CruzaYAprende/14. Armar tarea 18")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 18.");
                return;
            }
            if (!File.Exists(Shared.GameScene) || !File.Exists(MenuScene))
            {
                Debug.LogError("Ejecuta primero 'Armar tarea 4'.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            AddTexts();
            CreateData();
            BuildRoadPrefab();

            // Cada escena se abre antes de cargar assets: abrirla puede descargar los que no estén en uso.
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            BuildGame(game);
            Save(game);

            Scene menu = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            BuildMenu(menu);
            Save(menu);

            AssetDatabase.SaveAssets();
            LogStreets();
            Debug.Log("Tarea 18 armada: modo Conductor, regla R04 y elección de modo en la portada.");
        }

        private static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("No se pudo guardar " + scene.path);
        }

        // ---------- Datos ----------

        private static void AddTexts()
        {
            StringTable table = Tarea12Setup.GetTable(out var collection);
            var catalog = new SerializedObject(Load<TextCatalogSO>(CatalogPath));
            SerializedProperty entries = catalog.FindProperty("_entries");
            for (int i = 0; i < Texts.GetLength(0); i++)
            {
                string key = Texts[i, 0];
                // Una redacción editada a mano se respeta.
                if (table.GetEntry(key) == null) table.AddEntry(key, Texts[i, 1]);
                // Solo los textos que el código pide por clave necesitan entrada en el catálogo.
                if (!key.StartsWith("driver.") || HasEntry(entries, key)) continue;
                entries.arraySize++;
                SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
                entry.FindPropertyRelative("_key").stringValue = key;
                entry.FindPropertyRelative("_text.m_TableReference.m_TableCollectionName").stringValue = Shared.Table;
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

        private static void CreateData()
        {
            if (AssetDatabase.LoadAssetAtPath<DriverConfigSO>(DriverPath) == null)
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<DriverConfigSO>(), DriverPath);

            const GameModes both = GameModes.Pedestrian | GameModes.Driver;
            SetModes(Load<TrafficRuleSO>(RuleFolder + "R01_Semaforo.asset"), both);
            SetModes(Load<TrafficRuleSO>(RuleFolder + "R06_BarreraTren.asset"), both);

            TrafficRuleSO stop = Tarea5Setup.CreateRule(RuleFolder + "R04_AltoTotal.asset", "R04",
                RuleKind.StopSign, "r04");
            SetModes(stop, GameModes.Driver);
            if (stop.Color.a <= 0f)
            {
                var serialized = new SerializedObject(stop);
                serialized.FindProperty("_color").colorValue = new Color(0.86f, 0.14f, 0.42f);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(stop);
            }

            var pack = Load<CountryPackSO>(PackPath);
            var rules = new SerializedObject(pack);
            SerializedProperty list = rules.FindProperty("_rules");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == stop) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = stop;
            rules.ApplyModifiedProperties();
            EditorUtility.SetDirty(pack);
        }

        private static void SetModes(TrafficRuleSO rule, GameModes modes)
        {
            var serialized = new SerializedObject(rule);
            serialized.FindProperty("_modes").intValue = (int)modes;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rule);
        }

        // ---------- Calle ----------

        private static void BuildRoadPrefab()
        {
            Material white = Ground.LitMaterial("LineaAlto", new Color(0.93f, 0.93f, 0.9f), "Conductor");
            Material yellow = Ground.LitMaterial("PasoAuto", new Color(0.97f, 0.76f, 0.16f), "Conductor");
            // Los mismos materiales que el semáforo peatonal: los focos siguen Unlit.
            Material post = Shapes.GetMaterial("SemaforoPoste", Color.black);
            Material off = Shapes.GetMaterial("SemaforoApagado", Color.gray);
            Material red = Shapes.GetMaterial("SemaforoRojo", Color.red);
            Material green = Shapes.GetMaterial("SemaforoVerde", Color.green);

            GameObject prefab = PrefabUtility.LoadPrefabContents(RoadPrefab);
            try
            {
                Transform old = prefab.transform.Find(CrossingName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                Transform root = Shapes.CreateEmpty(CrossingName, prefab.transform, Vector3.zero);

                // Orillas del paso: marcan la única columna por donde entra el auto.
                foreach (float side in new[] { -1f, 1f })
                    for (int i = -1; i <= 1; i++)
                        Shapes.CreateBox("PassEdge", root, new Vector3(side * 0.47f, 0.007f, i * 0.333f),
                            new Vector3(0.06f, 0.012f, 0.2f), yellow);

                GameObject back = Shapes.CreateBox("StopLineBack", root, new Vector3(0f, 0.01f, -0.43f),
                    new Vector3(0.94f, 0.014f, 0.12f), white).gameObject;
                GameObject front = Shapes.CreateBox("StopLineFront", root, new Vector3(0f, 0.01f, 0.43f),
                    new Vector3(0.94f, 0.014f, 0.12f), white).gameObject;

                Transform signal = Shapes.CreateEmpty("VehicleSignal", root, new Vector3(0.66f, 0f, -0.47f));
                Shapes.CreateBox("Post", signal, new Vector3(0f, 0.65f, 0f), new Vector3(0.1f, 1.3f, 0.1f), post);
                Shapes.CreateBox("Head", signal, new Vector3(0f, 1.64f, 0f), new Vector3(0.26f, 0.72f, 0.26f), post);
                // Arriba rojo, abajo verde: la posición distingue la señal además del color.
                Renderer redLamp = Shapes.CreateBox("RedLamp", signal, new Vector3(0f, 1.81f, 0f),
                    new Vector3(0.34f, 0.26f, 0.34f), red);
                Renderer greenLamp = Shapes.CreateBox("GreenLamp", signal, new Vector3(0f, 1.47f, 0f),
                    new Vector3(0.34f, 0.26f, 0.34f), off);

                GameObject sign = Art.Place("kenney_city-kit-roads", "road-sign-stop", "StopSign", root,
                    new Vector3(0.66f, 0f, -0.47f), 0f, new Vector3(0.6f, 1.35f, 0.3f));

                DriverCrossingView view = prefab.GetComponent<DriverCrossingView>();
                if (view == null) view = prefab.AddComponent<DriverCrossingView>();
                Shared.Set(view, "_root", root);
                Shared.Set(view, "_lineBack", back);
                Shared.Set(view, "_lineFront", front);
                Shared.Set(view, "_signal", signal.gameObject);
                Shared.Set(view, "_stopSign", sign);
                Shared.Set(view, "_redLamp", redLamp);
                Shared.Set(view, "_greenLamp", greenLamp);
                Shared.Set(view, "_redOn", red);
                Shared.Set(view, "_greenOn", green);
                Shared.Set(view, "_off", off);
                Shared.Set(prefab.GetComponent<LaneSegment>(), "_driverCrossing", view);
                root.gameObject.SetActive(false);

                PrefabUtility.SaveAsPrefabAsset(prefab, RoadPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        // ---------- Game ----------

        private static void BuildGame(Scene scene)
        {
            GameSession session = Shared.Find<GameSession>(scene);
            GridMovement player = Shared.Find<GridMovement>(scene);
            LaneGenerator lanes = Shared.Find<LaneGenerator>(scene);
            CrossingMonitor monitor = Shared.Find<CrossingMonitor>(scene);
            HUDController hud = Shared.Find<HUDController>(scene);

            Transform visual = Shared.Get<Transform>(player, "_visual");
            Transform pedestrian = Shared.Child(visual, "Model");
            Transform oldCar = visual.Find(CarName);
            if (oldCar != null) Object.DestroyImmediate(oldCar.gameObject);
            // Cabe en una casilla; el colisionador del jugador no cambia.
            GameObject car = Art.Place("kenney_car-kit", "sedan-sports", CarName, visual, Vector3.zero, 0f,
                new Vector3(0.72f, 0.8f, 0.94f));
            car.SetActive(false);

            GameObject holder = Shared.FindObject(scene, ModeName);
            if (holder == null) holder = new GameObject(ModeName);

            DriverMode mode = holder.GetComponent<DriverMode>();
            if (mode == null) mode = holder.AddComponent<DriverMode>();
            Shared.Set(mode, "_config", Load<DriverConfigSO>(DriverPath));
            Shared.Set(mode, "_session", session);
            Shared.Set(mode, "_player", player);
            Shared.Set(mode, "_lanes", lanes);
            Shared.Set(mode, "_brake", Load<UnityEngine.InputSystem.InputActionReference>(BrakePath));
            Shared.Set(mode, "_pedestrianModel", pedestrian.gameObject);
            Shared.Set(mode, "_carModel", car);
            Shared.Set(mode, "_instructions", RequireLocalized(scene, "Instructions"));
            Shared.Set(mode, "_modeLabel", RequireLocalized(scene, "HUDMode"));

            Shared.Set(lanes, "_driver", mode);
            Shared.Set(monitor, "_driver", mode);

            BuildStopPanel(scene, holder, session, mode, hud);
        }

        private static LocalizeStringEvent RequireLocalized(Scene scene, string name)
        {
            GameObject found = Shared.FindObject(scene, name);
            LocalizeStringEvent localized = found != null ? found.GetComponent<LocalizeStringEvent>() : null;
            if (localized == null) throw new InvalidOperationException("Game sin texto localizado: " + name);
            return localized;
        }

        private static void BuildStopPanel(Scene scene, GameObject holder, GameSession session, DriverMode mode,
            HUDController hud)
        {
            Ui.Look look = Ui.LoadLook();
            GameObject old = Shared.FindObject(scene, HudName);
            if (old != null) Object.DestroyImmediate(old);

            var notice = (RectTransform)Shared.Get<GameObject>(Shared.Find<ZoneNotice>(scene), "_root").transform;
            var panel = new GameObject(HudName, typeof(RectTransform), typeof(Image));
            panel.layer = notice.gameObject.layer;
            var rect = (RectTransform)panel.transform;
            rect.SetParent(notice.parent, false);
            // Junto al aviso de zona: debajo de la pausa y los mensajes.
            rect.SetSiblingIndex(notice.GetSiblingIndex() + 1);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 48f);
            rect.sizeDelta = new Vector2(780f, 124f);
            Ui.StylePanel(rect, look, false);

            var score = Shared.Get<TMP_Text>(hud, "_scoreLabel");
            TMP_Text label = Object.Instantiate(score, rect, false);
            label.name = "DriverStopLabel";
            label.gameObject.SetActive(true);
            label.text = string.Empty;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMax = 36f;
            label.fontSizeMin = 20f;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = new Vector2(24f, 48f);
            labelRect.offsetMax = new Vector2(-24f, -12f);

            Image track = Ui.Layer(rect, "DriverStopTrack", look.Panel, new Color(0f, 0f, 0f, 0.65f));
            track.pixelsPerUnitMultiplier = 5f;
            RectTransform trackRect = track.rectTransform;
            trackRect.anchorMin = Vector2.zero;
            trackRect.anchorMax = new Vector2(1f, 0f);
            trackRect.pivot = new Vector2(0.5f, 0f);
            trackRect.offsetMin = new Vector2(32f, 20f);
            trackRect.offsetMax = new Vector2(-32f, 40f);

            // El avance se dibuja moviendo el ancla derecha.
            var fillObject = new GameObject("DriverStopFill", typeof(RectTransform), typeof(Image));
            fillObject.layer = panel.layer;
            var fill = (RectTransform)fillObject.transform;
            fill.SetParent(trackRect, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var fillImage = fillObject.GetComponent<Image>();
            fillImage.color = new Color(0.2f, 0.9f, 0.45f);
            fillImage.raycastTarget = false;

            DriverHud stopHud = holder.GetComponent<DriverHud>();
            if (stopHud == null) stopHud = holder.AddComponent<DriverHud>();
            Shared.Set(stopHud, "_session", session);
            Shared.Set(stopHud, "_driver", mode);
            Shared.Set(stopHud, "_texts", Load<TextCatalogSO>(CatalogPath));
            Shared.Set(stopHud, "_root", panel);
            Shared.Set(stopHud, "_label", label);
            Shared.Set(stopHud, "_fill", fill);
            panel.SetActive(false);
        }

        // ---------- Portada ----------

        private static void BuildMenu(Scene scene)
        {
            MainMenuController controller = Shared.Find<MainMenuController>(scene);
            var play = Shared.Get<Button>(controller, "_play");
            var quit = Shared.Get<Button>(controller, "_quit");
            GameObject panelObject = Shared.FindObject(scene, "PortadaPanel");
            if (panelObject == null) throw new InvalidOperationException("Ejecuta primero el menú 13 (portada).");

            GameObject old = Shared.FindObject(scene, "PlayDriverButton");
            if (old != null) Object.DestroyImmediate(old);
            Button driver = Object.Instantiate(play, play.transform.parent, false);
            driver.name = "PlayDriverButton";
            driver.transform.SetSiblingIndex(play.transform.GetSiblingIndex() + 1);
            Shared.Set(controller, "_playDriver", driver);

            SetLabel(play, "menu.play.pedestrian");
            SetLabel(driver, "menu.play.driver");

            // El panel crece hacia abajo para el tercer botón.
            var panel = (RectTransform)panelObject.transform;
            panel.anchoredPosition = new Vector2(370f, -134f);
            panel.sizeDelta = new Vector2(500f, 408f);
            Shared.Record(panel);
            Ui.Look look = Ui.LoadLook();
            Ui.StylePanel(panel, look, true);
            panel.GetComponent<Image>().color = look.Style.MenuPanel;

            PlaceButton(play, -26f);
            PlaceButton(driver, -134f);
            PlaceButton(quit, -242f);
        }

        private static void SetLabel(Button button, string key)
        {
            LocalizeStringEvent localized = button.GetComponentInChildren<LocalizeStringEvent>(true);
            Shared.SetKey(localized.gameObject, key);
            var label = localized.GetComponent<TMP_Text>();
            if (label == null) return;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = label.fontSize * 0.6f;
            label.enableAutoSizing = true;
            EditorUtility.SetDirty(label);
            Shared.Record(label);
        }

        private static void PlaceButton(Button button, float y)
        {
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
            EditorUtility.SetDirty(rect);
            Shared.Record(rect);
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("No se encontró " + path);
            return asset;
        }

        // ---------- Comprobaciones y pruebas (no entran al build) ----------

        // Muestra qué calles tienen ALTO con los datos actuales.
        private static void LogStreets()
        {
            var lanes = Load<LaneConfigSO>(LanesPath);
            var driver = Load<DriverConfigSO>(DriverPath);
            lanes.ClearLayout();
            var stops = new StringBuilder();
            var lights = new StringBuilder();
            for (int row = 3; row <= 80; row++)
            {
                if (lanes.GetLaneType(row) != LaneType.Road || lanes.GetStreetStart(row) != row) continue;
                (driver.IsStopStreet(lanes, row) ? stops : lights).Append(' ').Append(row);
            }
            lanes.ClearLayout();
            Debug.Log("Modo Conductor, filas 3-80. Calles con ALTO:" + stops + ". Calles con semáforo:" + lights + ".");
        }

        [MenuItem("Tools/CruzaYAprende/Probar/Conductor: siguiente calle con ALTO")]
        private static void JumpToStopStreet() => JumpToStreet(true);

        [MenuItem("Tools/CruzaYAprende/Probar/Conductor: siguiente calle con semáforo")]
        private static void JumpToLightStreet() => JumpToStreet(false);

        private static void JumpToStreet(bool stopStreet)
        {
            if (!Tarea12Setup.TryGetRun(out GridMovement player, out LaneGenerator lanes)) return;
            if (GameModeSelection.Current != GameModes.Driver)
            {
                Debug.LogWarning("Entra desde MainMenu y elige «Jugar: conductor».");
                return;
            }
            LaneConfigSO config = lanes.Config;
            var driver = Load<DriverConfigSO>(DriverPath);
            // +2: desde la fila segura previa a una calle se busca la que sigue.
            for (int row = player.Cell.y + 2; row < player.Cell.y + 500; row++)
            {
                if (config.GetLaneType(row) != LaneType.Road || config.GetStreetStart(row) != row ||
                    driver.IsStopStreet(config, row) != stopStreet) continue;
                player.ResetToCell(new Vector2Int(driver.AvenueFirstColumn, row - 1));
                // La cámara va primero: los vehículos nacen según su encuadre.
                Object.FindAnyObjectByType<IsometricFollowCamera>().ResetFollow();
                lanes.ResetAtPlayer();
                Physics.SyncTransforms();
                Debug.Log("Prueba: frente al paso de la calle de la fila " + row + ".");
                return;
            }
            Debug.LogWarning("No se encontró esa calle en las siguientes 500 filas.");
        }
    }
}
