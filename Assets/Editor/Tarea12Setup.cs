using System;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;

namespace CruzaYAprende.EditorTools
{
    // Dificultad progresiva: asset de curvas y aviso de zona en Game. Se puede ejecutar de nuevo.
    // Hay que repetirlo si se regenera Game.
    public static class Tarea12Setup
    {
        private const string LanesPath = "Assets/Data/Lanes/Lanes_Default.asset";
        private const string DifficultyPath = "Assets/Data/Lanes/Difficulty_Default.asset";
        private const string GridPath = "Assets/Data/Grid/Grid_Default.asset";
        private const string CatalogPath = "Assets/Data/Texts/Texts_esMX.asset";
        private const string NoticeName = "ZoneNotice";
        private const int CheckedRows = 400;

        [MenuItem("Tools/CruzaYAprende/10. Armar tarea 12")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 12.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            AddText("hud.zone", "Zona {0}");
            // La escena se abre antes de cargar assets: abrirla puede descargar los que no estén en uso.
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            LaneConfigSO lanes = AssignDifficulty();
            BuildNotice(game);
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 12 armada: dificultad progresiva y aviso de zona en Game.");
            CheckLayout(lanes);
        }

        // Si el asset ya existe no se pisa: conserva las curvas ajustadas a mano.
        private static LaneConfigSO AssignDifficulty()
        {
            var difficulty = AssetDatabase.LoadAssetAtPath<DifficultySO>(DifficultyPath);
            if (difficulty == null)
            {
                difficulty = ScriptableObject.CreateInstance<DifficultySO>();
                AssetDatabase.CreateAsset(difficulty, DifficultyPath);
            }
            var lanes = AssetDatabase.LoadAssetAtPath<LaneConfigSO>(LanesPath);
            if (lanes == null) throw new InvalidOperationException("No se encontró " + LanesPath);
            Shared.Set(lanes, "_difficulty", difficulty);
            EditorUtility.SetDirty(lanes);
            lanes.ClearLayout();
            return lanes;
        }

        // Comprobación del reparto y de que cada calle da tiempo a despejar la cebra antes del verde.
        private static void CheckLayout(LaneConfigSO lanes)
        {
            var grid = AssetDatabase.LoadAssetAtPath<GridConfigSO>(GridPath);
            if (grid == null) throw new InvalidOperationException("No se encontró " + GridPath);
            int problems = 0;
            int firstAvenue = -1;
            string trains = string.Empty;
            for (int row = 0; row < CheckedRows; row++)
            {
                LaneType type = lanes.GetLaneType(row);
                if (type == LaneType.Train)
                {
                    if (row < 120) trains += row + " ";
                    if (lanes.GetLaneType(row - 1) != LaneType.Safe || lanes.GetLaneType(row + 1) != LaneType.Safe)
                        problems++;
                }
                if (type != LaneType.Road || lanes.GetStreetStart(row) != row) continue;
                int width = lanes.GetStreetWidth(row);
                LaneDifficulty difficulty = lanes.GetDifficulty(row);
                if (width > difficulty.MaxStreetWidth) problems++;
                if (width >= 3 && firstAvenue < 0) firstAvenue = row;
                // Un vehículo que ya rebasó el alto debe salir antes de que empiece el verde peatonal.
                float needed = (lanes.StopMargin + grid.CellSize + lanes.VehicleLength) /
                    (lanes.MinSpeed * difficulty.SpeedScale);
                if (lanes.GetClearBeforeWalkTime(row, grid.CellSize) < needed) problems++;
            }
            string summary = $"Reparto revisado en {CheckedRows} filas: {problems} problemas. " +
                $"Primera calle de 3 filas: {firstAvenue}. Vías antes de la fila 120: {trains}";
            if (problems > 0) Debug.LogError(summary);
            else Debug.Log(summary);
        }

        private static void BuildNotice(Scene scene)
        {
            HUDController hud = Shared.Find<HUDController>(scene);
            ResultPanel result = Shared.Find<ResultPanel>(scene);
            var score = Shared.Get<TMP_Text>(hud, "_scoreLabel");
            Transform canvas = score.GetComponentInParent<Canvas>(true).rootCanvas.transform;

            // Repetible: el aviso anterior se quita antes de volver a crearlo.
            GameObject old = Shared.FindObject(scene, NoticeName);
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject(NoticeName, typeof(RectTransform), typeof(Image));
            root.layer = canvas.gameObject.layer;
            var rect = (RectTransform)root.transform;
            rect.SetParent(canvas, false);
            // Arriba del centro: no tapa al jugador ni los paneles de las esquinas.
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.76f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(360f, 84f);
            var background = root.GetComponent<Image>();
            background.color = new Color(0.05f, 0.07f, 0.1f, 0.82f);
            background.raycastTarget = false;
            // Primero en el lienzo: cualquier panel se dibuja encima.
            rect.SetAsFirstSibling();

            TMP_Text label = Object.Instantiate(score, rect, false);
            label.name = "ZoneLabel";
            label.gameObject.SetActive(true);
            label.text = string.Empty;
            label.alignment = TextAlignmentOptions.Center;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            root.SetActive(false);

            ZoneNotice notice = hud.GetComponent<ZoneNotice>();
            if (notice == null) notice = hud.gameObject.AddComponent<ZoneNotice>();
            Shared.Set(notice, "_session", Shared.Find<GameSession>(scene));
            Shared.Set(notice, "_events", Shared.Find<EventBus>(scene));
            Shared.Set(notice, "_player", Shared.Find<GridMovement>(scene));
            Shared.Set(notice, "_lanes", Shared.Find<LaneGenerator>(scene));
            Shared.Set(notice, "_texts", Shared.Get<TextCatalogSO>(result, "_texts"));
            Shared.Set(notice, "_root", root);
            Shared.Set(notice, "_label", label);
        }

        // Valor inicial de la tabla es-MX y su entrada en el catálogo; un texto existente no se pisa.
        internal static void AddText(string key, string value)
        {
            StringTable table = GetTable(out StringTableCollection collection);
            if (table.GetEntry(key) == null) table.AddEntry(key, value);
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection.SharedData);

            var catalog = AssetDatabase.LoadAssetAtPath<TextCatalogSO>(CatalogPath);
            if (catalog == null) throw new InvalidOperationException("No se encontró " + CatalogPath);
            var serialized = new SerializedObject(catalog);
            SerializedProperty entries = serialized.FindProperty("_entries");
            for (int i = 0; i < entries.arraySize; i++)
                if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("_key").stringValue == key) return;
            entries.arraySize++;
            SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
            entry.FindPropertyRelative("_key").stringValue = key;
            entry.FindPropertyRelative("_text.m_TableReference.m_TableCollectionName").stringValue = Shared.Table;
            entry.FindPropertyRelative("_text.m_TableEntryReference.m_KeyId").longValue = 0;
            entry.FindPropertyRelative("_text.m_TableEntryReference.m_Key").stringValue = key;
            serialized.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }

        internal static StringTable GetTable(out StringTableCollection collection)
        {
            collection = LocalizationEditorSettings.GetStringTableCollection(Shared.Table);
            if (collection == null) throw new InvalidOperationException("No existe la tabla " + Shared.Table);
            var table = collection.GetTable("es-MX") as StringTable;
            if (table == null) throw new InvalidOperationException("No existe la tabla es-MX de " + Shared.Table);
            return table;
        }

        // Ayudas de prueba para no recorrer decenas de filas a mano. No entran al build.
        [MenuItem("Tools/CruzaYAprende/Probar/Saltar a la siguiente zona")]
        private static void JumpToNextZone()
        {
            if (!TryGetRun(out GridMovement player, out LaneGenerator lanes)) return;
            DifficultySO difficulty = lanes.Config.Difficulty;
            if (difficulty == null)
            {
                Debug.LogWarning("Carriles no tiene dificultad asignada: ejecuta el menú 10.");
                return;
            }
            // Se cae unas filas antes del cambio para ver aparecer el aviso al avanzar.
            int zone = difficulty.GetZone(player.Cell.y);
            int next = player.Cell.y + 1;
            while (difficulty.GetZone(next) == zone) next++;
            int row = next - 1;
            while (row > player.Cell.y && lanes.Config.GetLaneType(row) != LaneType.Safe) row--;
            // Si ya se está justo antes del cambio, se salta a la zona que sigue.
            if (row <= player.Cell.y)
            {
                zone++;
                while (difficulty.GetZone(next) == zone) next++;
                row = next - 1;
                while (lanes.Config.GetLaneType(row) != LaneType.Safe) row--;
            }
            Teleport(player, lanes, row);
        }

        internal static bool TryGetRun(out GridMovement player, out LaneGenerator lanes)
        {
            GameSession session = EditorApplication.isPlaying
                ? Object.FindAnyObjectByType<GameSession>()
                : null;
            player = session != null ? Object.FindAnyObjectByType<GridMovement>() : null;
            lanes = session != null ? Object.FindAnyObjectByType<LaneGenerator>() : null;
            if (session != null && session.State == GameSessionState.Playing) return true;
            Debug.LogWarning("Para probar, entra a Play Mode en Game con la partida en juego.");
            return false;
        }

        internal static void Teleport(GridMovement player, LaneGenerator lanes, int row)
        {
            player.ResetToCell(new Vector2Int(0, row));
            // La cámara va primero: los vehículos nacen según su encuadre.
            Object.FindAnyObjectByType<IsometricFollowCamera>().ResetFollow();
            lanes.ResetAtPlayer();
            Physics.SyncTransforms();
            Debug.Log("Prueba: jugador en la fila " + row + ".");
        }
    }
}
