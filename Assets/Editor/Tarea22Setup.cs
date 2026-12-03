using System;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Shapes = CruzaYAprende.EditorTools.Tarea6Setup;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;
using Ui = CruzaYAprende.EditorTools.Tarea16Setup;

namespace CruzaYAprende.EditorTools
{
    // Regla R08: ambulancia y patrulla, sirena y aviso. Se puede ejecutar de nuevo.
    // Va después del menú 17; repetirlo si se regenera Game o se ejecutan los menús 6 u 16.
    public static class Tarea22Setup
    {
        private const string VehiclePrefab = "Assets/Prefabs/Vehicles/VehiclePlaceholder.prefab";
        private const string LanesPath = "Assets/Data/Lanes/Lanes_Default.asset";
        private const string GridPath = "Assets/Data/Grid/Grid_Default.asset";
        private const string PackPath = "Assets/Data/Countries/MX_NuevoLeon.asset";
        private const string RulePath = "Assets/Data/Rules/R08_CederPaso.asset";
        private const string LibraryPath = "Assets/Data/Audio/SoundLibrary_Default.asset";
        private const string EmergencyName = "EmergencyModels";
        private const string NoticeName = "EmergencyNotice";
        private const string SirenName = "emergency_siren";

        // TODO-REGLA: verificar el texto borrador de R08 y su fundamento contra el reglamento vigente.
        private static readonly string[,] Texts =
        {
            { "rule.r08.name", "Cede el paso a emergencias" },
            { "rule.r08.message", "Entraste a la calle con un vehículo de emergencia acercándose. " +
                "Aunque tengas luz verde, espera a que pase." },
            { "hud.emergency", "¡Sirena! Vehículo de emergencia: espera a que pase." }
        };

        private static readonly string[] Models = { "ambulance", "police" };

        [MenuItem("Tools/CruzaYAprende/18. Armar tarea 22")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 22.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            for (int i = 0; i < Texts.GetLength(0); i++) Tarea12Setup.AddText(Texts[i, 0], Texts[i, 1]);
            AddRule();
            BuildVehicle();
            AddSiren();

            // La escena se abre antes de cargar assets: abrirla puede descargar los que no estén en uso.
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            BuildNotice(game);
            EditorSceneManager.MarkSceneDirty(game);
            if (!EditorSceneManager.SaveScene(game))
                throw new InvalidOperationException("No se pudo guardar " + game.path);

            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 22 armada: regla R08, ambulancia, patrulla, sirena y aviso.");
            LogStreets();
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("No se encontró " + path);
            return asset;
        }

        private static void AddRule()
        {
            TrafficRuleSO rule = Tarea5Setup.CreateRule(RulePath, "R08", RuleKind.EmergencyYield, "r08");
            var serialized = new SerializedObject(rule);
            // Un color ajustado a mano se respeta.
            SerializedProperty color = serialized.FindProperty("_color");
            if (color.colorValue.a <= 0f) color.colorValue = new Color(0.05f, 0.62f, 0.6f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rule);

            var pack = Load<CountryPackSO>(PackPath);
            var packData = new SerializedObject(pack);
            SerializedProperty list = packData.FindProperty("_rules");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == rule) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = rule;
            packData.ApplyModifiedProperties();
            EditorUtility.SetDirty(pack);
            AssetDatabase.SaveAssets();
        }

        // ---------- Vehículos de emergencia ----------

        private static void BuildVehicle()
        {
            Material red = Shapes.GetMaterial("TorretaRoja", new Color(1f, 0.08f, 0.06f), "Emergencia");
            Material blue = Shapes.GetMaterial("TorretaAzul", new Color(0.1f, 0.35f, 1f), "Emergencia");
            Material off = Shapes.GetMaterial("TorretaApagada", new Color(0.18f, 0.18f, 0.22f), "Emergencia");
            var lanes = Load<LaneConfigSO>(LanesPath);

            GameObject prefab = PrefabUtility.LoadPrefabContents(VehiclePrefab);
            try
            {
                Vehicle vehicle = prefab.GetComponent<Vehicle>();
                Transform traffic = Shared.Child(prefab.transform, "Models");
                // La patrulla queda solo para emergencias: sin sirena confundiría.
                Transform police = traffic.Find("police");
                if (police != null) Object.DestroyImmediate(police.gameObject);
                for (int i = 0; i < traffic.childCount; i++) traffic.GetChild(i).gameObject.SetActive(i == 0);

                Transform old = prefab.transform.Find(EmergencyName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                Transform set = Shapes.CreateEmpty(EmergencyName, prefab.transform, Vector3.zero);
                foreach (string name in Models)
                {
                    Transform holder = Shapes.CreateEmpty(name, set, Vector3.zero);
                    GameObject model = Tarea8Setup.Place("kenney_car-kit", name, "Model", holder, Vector3.zero, 0f,
                        new Vector3(0.88f, 1.1f, lanes.VehicleLength));
                    float top = Top(model) - holder.position.y;

                    // Un poco más grande que la del modelo para que se distinga desde la cámara.
                    Renderer redLamp = Lamp(holder, "RedLamp", new Vector3(-0.16f, top + 0.07f, 0.1f), red);
                    Renderer blueLamp = Lamp(holder, "BlueLamp", new Vector3(0.16f, top + 0.07f, 0.1f), off);
                    var lights = holder.gameObject.AddComponent<EmergencyLights>();
                    Shared.Set(lights, "_redLamp", redLamp);
                    Shared.Set(lights, "_blueLamp", blueLamp);
                    Shared.Set(lights, "_redOn", red);
                    Shared.Set(lights, "_blueOn", blue);
                    Shared.Set(lights, "_off", off);
                    holder.gameObject.SetActive(false);
                }
                set.gameObject.SetActive(false);
                Shared.Set(vehicle, "_emergencyModels", set);
                PrefabUtility.SaveAsPrefabAsset(prefab, VehiclePrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        private static float Top(GameObject model)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            float top = renderers[0].bounds.max.y;
            foreach (Renderer renderer in renderers) top = Mathf.Max(top, renderer.bounds.max.y);
            return top;
        }

        private static Renderer Lamp(Transform parent, string name, Vector3 position, Material material)
        {
            Renderer lamp = Shapes.CreateBox(name, parent, position, new Vector3(0.28f, 0.16f, 0.22f), material);
            lamp.shadowCastingMode = ShadowCastingMode.Off;
            lamp.receiveShadows = false;
            return lamp;
        }

        // ---------- Sirena ----------

        private static void AddSiren()
        {
            // Dos tonos de medio segundo, con un fundido breve para que el cambio no haga «clic».
            Tarea20Setup.WriteWav(SirenName, 1f, t =>
            {
                bool high = t < 0.5f;
                float local = high ? t : t - 0.5f;
                float frequency = high ? 880f : 660f;
                float tone = Mathf.Sin(2f * Mathf.PI * frequency * local) +
                    0.3f * Mathf.Sin(4f * Mathf.PI * frequency * local);
                float envelope = Mathf.Clamp01(local / 0.012f) * Mathf.Clamp01((0.5f - local) / 0.012f);
                return tone * 0.4f * envelope;
            });
            AssetDatabase.Refresh();

            var library = Load<SoundLibrarySO>(LibraryPath);
            var serialized = new SerializedObject(library);
            SerializedProperty sounds = serialized.FindProperty("_sounds");
            for (int i = 0; i < sounds.arraySize; i++)
                if (sounds.GetArrayElementAtIndex(i).FindPropertyRelative("Id").intValue ==
                    (int)SoundId.EmergencySiren) return;
            sounds.arraySize++;
            SerializedProperty entry = sounds.GetArrayElementAtIndex(sounds.arraySize - 1);
            entry.FindPropertyRelative("Id").intValue = (int)SoundId.EmergencySiren;
            SerializedProperty clips = entry.FindPropertyRelative("Clips");
            clips.arraySize = 1;
            clips.GetArrayElementAtIndex(0).objectReferenceValue =
                Load<AudioClip>(Tarea20Setup.SynthPath(SirenName));
            entry.FindPropertyRelative("Volume").floatValue = 0.55f;
            entry.FindPropertyRelative("Pitch").floatValue = 1f;
            entry.FindPropertyRelative("PitchVariation").floatValue = 0f;
            entry.FindPropertyRelative("Cooldown").floatValue = 0f;
            entry.FindPropertyRelative("Delay").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
        }

        // ---------- Aviso en pantalla ----------

        private static void BuildNotice(Scene scene)
        {
            Ui.Look look = Ui.LoadLook();
            GameSession session = Shared.Find<GameSession>(scene);
            HUDController hud = Shared.Find<HUDController>(scene);
            ResultPanel result = Shared.Find<ResultPanel>(scene);
            var texts = Shared.Get<TextCatalogSO>(result, "_texts");
            var source = Shared.Get<TMP_Text>(hud, "_scoreLabel");
            var canvas = (RectTransform)source.GetComponentInParent<Canvas>(true).rootCanvas.transform;

            Transform old = canvas.Find(NoticeName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(NoticeName, typeof(RectTransform), typeof(Image));
            root.layer = canvas.gameObject.layer;
            var rect = (RectTransform)root.transform;
            rect.SetParent(canvas, false);
            // Debajo del aviso de zona, sin tapar al jugador.
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.66f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(940f, 84f);
            root.GetComponent<Image>().raycastTarget = false;
            // Primero en el lienzo: cualquier panel se dibuja encima.
            rect.SetAsFirstSibling();

            TMP_Text label = Object.Instantiate(source, rect, false);
            label.name = "EmergencyLabel";
            label.gameObject.SetActive(true);
            label.text = string.Empty;
            label.color = new Color(1f, 0.82f, 0.2f);
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.enableAutoSizing = true;
            label.fontSizeMax = source.fontSize;
            label.fontSizeMin = source.fontSize * 0.6f;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = new Vector2(24f, 8f);
            labelRect.offsetMax = new Vector2(-24f, -8f);
            // El aviso se activa y desactiva solo: una sombra hermana quedaría suelta.
            Ui.StylePanel(rect, look, false);
            root.SetActive(false);

            EmergencyNotice notice = hud.GetComponent<EmergencyNotice>();
            if (notice == null) notice = hud.gameObject.AddComponent<EmergencyNotice>();
            Shared.Set(notice, "_session", session);
            Shared.Set(notice, "_events", Shared.Find<EventBus>(scene));
            Shared.Set(notice, "_player", Shared.Find<GridMovement>(scene));
            Shared.Set(notice, "_lanes", Shared.Find<LaneGenerator>(scene));
            Shared.Set(notice, "_texts", texts);
            Shared.Set(notice, "_root", root);
            Shared.Set(notice, "_label", label);
        }

        // Ayuda de prueba: filas con emergencia y comprobación de que los tiempos alcanzan.
        private static void LogStreets()
        {
            var lanes = Load<LaneConfigSO>(LanesPath);
            float cell = Load<GridConfigSO>(GridPath).CellSize;
            lanes.ClearLayout();
            var rows = new StringBuilder();
            for (int row = 0; row <= 100; row++)
            {
                if (!lanes.IsEmergencyStreet(row)) continue;
                int emergencyRow = lanes.GetEmergencyRow(row);
                rows.Append($"\n  calle en fila {row} (ancho {lanes.GetStreetWidth(row)}), " +
                    $"el vehículo pasa por la fila {emergencyRow}, columna de la cebra " +
                    lanes.GetCrosswalkColumn(row));
            }
            Debug.Log($"Tarea 22: calles con emergencia hasta la fila 100 " +
                $"(la emergencia dura {lanes.GetEmergencyDuration(cell):F1} s):{rows}");
            lanes.ClearLayout();
        }
    }
}
