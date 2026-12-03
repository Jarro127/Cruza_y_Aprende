using System;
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
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;

namespace CruzaYAprende.EditorTools
{
    // Crea los datos de reglas y agrega el popup a Game sin regenerar la escena.
    public static class Tarea5Setup
    {
        private const string PackPath = "Assets/Data/Countries/MX_NuevoLeon.asset";

        // TODO-REGLA: verificar estos textos borrador contra el reglamento vigente.
        // Son valores iniciales: si la clave o el asset ya existen, no se pisan.
        private static readonly string[,] Texts =
        {
            { "infraction.title", "Infracción" },
            { "infraction.continue", "Continuar" },
            { "rule.r01.name", "Respeta el semáforo" },
            { "rule.r01.message", "Entraste con la señal en rojo. Espera la señal verde antes de cruzar." },
            { "rule.r02.name", "Cruza por la cebra" },
            { "rule.r02.message", "Entraste a la calle fuera de la cebra. Busca el paso peatonal para cruzar." },
            { "rule.r06.name", "Respeta la barrera del tren" },
            { "rule.r06.message", "Entraste a las vías con la barrera abajo. Espera a que se abra por completo." }
        };

        [MenuItem("Tools/CruzaYAprende/3. Armar tarea 5")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 5.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            AddTexts();
            // La escena se abre antes de cargar assets: abrirla puede descargar los que no estén en uso.
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            CountryPackSO pack = CreateData();
            BuildPopup(game, pack);
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 5 armada: reglas, paquete MX_NuevoLeon y popup de infracción en Game.");
        }

        private static void AddTexts()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(Shared.Table);
            if (collection == null) throw new InvalidOperationException("No existe la tabla " + Shared.Table);
            StringTable table = collection.GetTable("es-MX") as StringTable;
            if (table == null) throw new InvalidOperationException("No existe la tabla es-MX de " + Shared.Table);
            for (int i = 0; i < Texts.GetLength(0); i++)
                if (table.GetEntry(Texts[i, 0]) == null) table.AddEntry(Texts[i, 0], Texts[i, 1]);
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
        }

        private static CountryPackSO CreateData()
        {
            TrafficRuleSO[] rules =
            {
                CreateRule("Assets/Data/Rules/R01_Semaforo.asset", "R01", RuleKind.TrafficLight, "r01"),
                CreateRule("Assets/Data/Rules/R02_Cebra.asset", "R02", RuleKind.Crosswalk, "r02"),
                CreateRule("Assets/Data/Rules/R06_BarreraTren.asset", "R06", RuleKind.RailBarrier, "r06")
            };

            var pack = AssetDatabase.LoadAssetAtPath<CountryPackSO>(PackPath);
            if (pack != null) return pack;
            pack = ScriptableObject.CreateInstance<CountryPackSO>();
            var serialized = new SerializedObject(pack);
            SerializedProperty list = serialized.FindProperty("_rules");
            list.arraySize = rules.Length;
            for (int i = 0; i < rules.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = rules[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(pack, PackPath);
            return pack;
        }

        internal static TrafficRuleSO CreateRule(string path, string id, RuleKind kind, string key)
        {
            var rule = AssetDatabase.LoadAssetAtPath<TrafficRuleSO>(path);
            if (rule != null) return rule;
            rule = ScriptableObject.CreateInstance<TrafficRuleSO>();
            var serialized = new SerializedObject(rule);
            serialized.FindProperty("_id").stringValue = id;
            serialized.FindProperty("_kind").enumValueIndex = (int)kind;
            serialized.FindProperty("_modes").intValue = (int)GameModes.Pedestrian;
            SetText(serialized, "_displayName", "rule." + key + ".name");
            SetText(serialized, "_message", "rule." + key + ".message");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(rule, path);
            return rule;
        }

        private static void SetText(SerializedObject target, string field, string key)
        {
            target.FindProperty(field + ".m_TableReference.m_TableCollectionName").stringValue = Shared.Table;
            target.FindProperty(field + ".m_TableEntryReference.m_KeyId").longValue = 0;
            target.FindProperty(field + ".m_TableEntryReference.m_Key").stringValue = key;
        }

        private static void BuildPopup(Scene scene, CountryPackSO pack)
        {
            ResultPanel result = Shared.Find<ResultPanel>(scene);
            PauseController pause = Shared.Find<PauseController>(scene);
            GameSession session = Shared.Find<GameSession>(scene);
            EventBus events = Shared.Find<EventBus>(scene);
            var eventSystem = Shared.Find<UnityEngine.EventSystems.EventSystem>(scene);

            // Repetible: el panel anterior se quita antes de volver a crearlo.
            GameObject old = Shared.FindObject(scene, "InfractionPanel");
            if (old != null) Object.DestroyImmediate(old);

            var resultRoot = Shared.Get<GameObject>(result, "_root");
            var pauseRoot = Shared.Get<GameObject>(pause, "_root");
            GameObject root = Object.Instantiate(resultRoot, resultRoot.transform.parent, false);
            root.name = "InfractionPanel";
            // Debajo de la pausa, para que esta lo cubra.
            root.transform.SetSiblingIndex(pauseRoot.transform.GetSiblingIndex());

            var card = (RectTransform)Shared.Child(root.transform, "ResultCard");
            card.sizeDelta = new Vector2(card.sizeDelta.x, 520f);
            Object.DestroyImmediate(Shared.Child(card, "ResultMenuButton").gameObject);

            Transform title = Shared.Child(card, "ResultTitle");
            title.name = "InfractionTitle";
            Shared.SetKey(title.gameObject, "infraction.title");

            var ruleLabel = Shared.Child(card, "ResultScore").GetComponent<TMP_Text>();
            ruleLabel.name = "InfractionRule";
            ruleLabel.text = string.Empty;
            TMP_Text message = Object.Instantiate(ruleLabel, card, false);
            message.name = "InfractionMessage";
            Place(ruleLabel, -116f, 60f);
            Place(message, -192f, 180f);
            message.textWrappingMode = TextWrappingModes.Normal;
            message.enableAutoSizing = true;
            message.fontSizeMax = ruleLabel.fontSize;
            message.fontSizeMin = ruleLabel.fontSize * 0.6f;

            Button next = Shared.Child(card, "RetryButton").GetComponent<Button>();
            next.name = "ContinueButton";
            next.interactable = true;
            Shared.SetKey(next.GetComponentInChildren<LocalizeStringEvent>(true).gameObject, "infraction.continue");
            Shared.Move(next.gameObject, new Vector2(242f, -412f));
            root.SetActive(false);

            InfractionPopup popup = result.GetComponent<InfractionPopup>();
            if (popup == null) popup = result.gameObject.AddComponent<InfractionPopup>();
            Shared.Set(popup, "_session", session);
            Shared.Set(popup, "_events", events);
            Shared.Set(popup, "_root", root);
            Shared.Set(popup, "_ruleLabel", ruleLabel);
            Shared.Set(popup, "_messageLabel", message);
            Shared.Set(popup, "_continue", next);
            Shared.Set(popup, "_eventSystem", eventSystem);

            InfractionSystem system = session.GetComponent<InfractionSystem>();
            if (system == null) system = session.gameObject.AddComponent<InfractionSystem>();
            Shared.Set(system, "_session", session);
            Shared.Set(system, "_events", events);
            Shared.Set(system, "_country", pack);
        }

        private static void Place(TMP_Text label, float y, float height)
        {
            RectTransform rect = label.rectTransform;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
        }

        // Simulaciones para probar antes de que existan la cebra y el tren. No entran al build.
        [MenuItem("Tools/CruzaYAprende/Probar/Rojo en la cebra (R01)")]
        private static void TestRedLight() => Simulate(CrossingContext.Street(true, true, false));

        [MenuItem("Tools/CruzaYAprende/Probar/Fuera de la cebra (R02)")]
        private static void TestOffCrosswalk() => Simulate(CrossingContext.Street(false, false, false));

        [MenuItem("Tools/CruzaYAprende/Probar/Barrera abajo (R06)")]
        private static void TestBarrier() => Simulate(CrossingContext.Rail(true));

        [MenuItem("Tools/CruzaYAprende/Probar/Cruce válido (sin infracción)")]
        private static void TestValid() => Simulate(CrossingContext.Street(true, false, false));

        private static void Simulate(in CrossingContext context)
        {
            InfractionSystem system = EditorApplication.isPlaying
                ? Object.FindAnyObjectByType<InfractionSystem>()
                : null;
            if (system == null)
            {
                Debug.LogWarning("Para probar, entra a Play Mode en la escena Game ya armada.");
                return;
            }
            bool violated = system.EvaluateEntry(context);
            Debug.Log(violated
                ? "Prueba: infracción " + system.History[system.History.Count - 1].Rule.Id
                : "Prueba: sin infracción (o la partida no está en juego).");
        }
    }
}
