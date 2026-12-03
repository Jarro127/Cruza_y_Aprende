using System;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using Shapes = CruzaYAprende.EditorTools.Tarea6Setup;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;

namespace CruzaYAprende.EditorTools
{
    // Puente peatonal en RoadLane y regla R07. Se puede ejecutar de nuevo. Requiere la tarea 12.
    public static class Tarea13Setup
    {
        private const string RoadPrefab = "Assets/Prefabs/Lanes/RoadLane.prefab";
        private const string LanesPath = "Assets/Data/Lanes/Lanes_Default.asset";
        private const string GridPath = "Assets/Data/Grid/Grid_Default.asset";
        private const string PackPath = "Assets/Data/Countries/MX_NuevoLeon.asset";
        private const string RulePath = "Assets/Data/Rules/R07_PuentePeatonal.asset";
        private const string BridgeName = "Bridge";

        private const string InstructionsKey = "game.instructions";
        private const string OldInstructions =
            "WASD o flechas: moverte. Cruza por la cebra con luz verde (abajo). Esc: pausa.";
        private const string NewInstructions =
            "WASD o flechas: moverte. Cruza por la cebra con luz verde (abajo) o por el puente. Esc: pausa.";

        // TODO-REGLA: verificar el texto borrador de R07 y su fundamento contra el reglamento vigente.
        private static readonly string[,] Texts =
        {
            { "rule.r07.name", "Usa el puente peatonal" },
            { "rule.r07.message", "Entraste a la avenida por el nivel de la calle. Cruza por el puente peatonal." }
        };

        // Medidas en casillas.
        private const float DeckThickness = 0.12f;
        private const float DeckWidth = 1f;
        private const float RailHeight = 0.3f;
        private const int Steps = 6;
        // La escalera se mete en el carril seguro sin llegar a su centro, donde se para el jugador.
        private const float StairRun = 0.36f;

        [MenuItem("Tools/CruzaYAprende/11. Armar tarea 13")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 13.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            AddTexts();
            var lanes = AssetDatabase.LoadAssetAtPath<LaneConfigSO>(LanesPath);
            var grid = AssetDatabase.LoadAssetAtPath<GridConfigSO>(GridPath);
            if (lanes == null || grid == null) throw new InvalidOperationException("Faltan datos de carriles o grid.");
            if (lanes.Difficulty == null)
                throw new InvalidOperationException("Primero ejecuta el menú 10: sin dificultad no hay avenidas.");

            BuildRoadPrefab(lanes.BridgeHeight, grid.CellSize);
            AddRule();
            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 13 armada: puente peatonal en RoadLane y regla R07 en MX_NuevoLeon.");
        }

        private static void AddTexts()
        {
            StringTable table = Tarea12Setup.GetTable(out StringTableCollection collection);
            for (int i = 0; i < Texts.GetLength(0); i++)
                if (table.GetEntry(Texts[i, 0]) == null) table.AddEntry(Texts[i, 0], Texts[i, 1]);
            // Solo se reemplaza el texto anterior; una redacción editada a mano se respeta.
            StringTableEntry instructions = table.GetEntry(InstructionsKey);
            if (instructions != null && instructions.Value == OldInstructions) instructions.Value = NewInstructions;
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
        }

        private static void AddRule()
        {
            TrafficRuleSO rule = Tarea5Setup.CreateRule(RulePath, "R07", RuleKind.PedestrianBridge, "r07");
            var pack = AssetDatabase.LoadAssetAtPath<CountryPackSO>(PackPath);
            if (pack == null) throw new InvalidOperationException("No se encontró " + PackPath);
            var serialized = new SerializedObject(pack);
            SerializedProperty list = serialized.FindProperty("_rules");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == rule) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = rule;
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(pack);
        }

        private static void BuildRoadPrefab(float height, float cell)
        {
            Material deck = Tarea11Setup.LitMaterial("PuentePiso", new Color(0.24f, 0.45f, 0.72f), "Puente");
            Material rail = Tarea11Setup.LitMaterial("PuenteBarandal", new Color(0.97f, 0.76f, 0.16f), "Puente");
            Material step = Tarea11Setup.LitMaterial("PuenteEscalon", new Color(0.78f, 0.8f, 0.84f), "Puente");

            GameObject prefab = PrefabUtility.LoadPrefabContents(RoadPrefab);
            try
            {
                Transform old = prefab.transform.Find(BridgeName);
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

                // Cada fila de la avenida pone su tramo; los extremos agregan escalera y pilares.
                Transform bridge = Shapes.CreateEmpty(BridgeName, prefab.transform, Vector3.zero);
                Box("Deck", bridge, new Vector3(0f, height - DeckThickness * 0.5f, 0f),
                    new Vector3(DeckWidth, DeckThickness, 1f), cell, deck);
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * (DeckWidth * 0.5f + 0.02f);
                    Box("Handrail", bridge, new Vector3(x, height + RailHeight, 0f),
                        new Vector3(0.06f, 0.06f, 1f), cell, rail);
                    for (int i = -1; i <= 1; i++)
                        Box("RailPost", bridge, new Vector3(x, height + RailHeight * 0.5f, i * 0.333f),
                            new Vector3(0.04f, RailHeight, 0.04f), cell, rail);
                }
                GameObject back = BuildEnd(bridge, "StairsBack", -1f, height, cell, step, deck);
                GameObject front = BuildEnd(bridge, "StairsFront", 1f, height, cell, step, deck);
                bridge.gameObject.SetActive(false);

                var segment = prefab.GetComponent<LaneSegment>();
                Shared.Set(segment, "_bridge", bridge);
                Shared.Set(segment, "_bridgeStairsBack", back);
                Shared.Set(segment, "_bridgeStairsFront", front);
                PrefabUtility.SaveAsPrefabAsset(prefab, RoadPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        // side: -1 extremo trasero (-Z), 1 extremo delantero (+Z). Sin colisionadores.
        private static GameObject BuildEnd(Transform parent, string name, float side, float height, float cell,
            Material step, Material pillar)
        {
            Transform root = Shapes.CreateEmpty(name, parent, Vector3.zero);
            foreach (float x in new[] { -1f, 1f })
                Box("Pillar", root,
                    new Vector3(x * (DeckWidth * 0.5f + 0.02f), (height - DeckThickness) * 0.5f, side * 0.47f),
                    new Vector3(0.08f, height - DeckThickness, 0.06f), cell, pillar);
            float depth = StairRun / Steps;
            for (int i = 0; i < Steps; i++)
            {
                // Peldaños delgados y separados: dejan ver al jugador detrás de la escalera.
                float top = height * (Steps - i) / (Steps + 1);
                Box("Step", root, new Vector3(0f, top - 0.025f, side * (0.5f + depth * (i + 0.5f))),
                    new Vector3(0.72f, 0.05f, depth), cell, step);
            }
            return root.gameObject;
        }

        private static void Box(string name, Transform parent, Vector3 position, Vector3 scale, float cell,
            Material material)
        {
            // La altura ya viene en casillas, igual que el resto de las medidas.
            Shapes.CreateBox(name, parent, position * cell, scale * cell, material);
        }

        [MenuItem("Tools/CruzaYAprende/Probar/Avenida sin puente (R07)")]
        private static void TestOffBridge()
        {
            if (!Tarea12Setup.TryGetRun(out _, out _)) return;
            var system = UnityEngine.Object.FindAnyObjectByType<InfractionSystem>();
            bool violated = system.EvaluateEntry(CrossingContext.Avenue(false));
            Debug.Log(violated
                ? "Prueba: infracción " + system.History[system.History.Count - 1].Rule.Id
                : "Prueba: sin infracción.");
        }

        [MenuItem("Tools/CruzaYAprende/Probar/Saltar a la siguiente avenida")]
        private static void JumpToNextAvenue()
        {
            if (!Tarea12Setup.TryGetRun(out GridMovement player, out LaneGenerator lanes)) return;
            LaneConfigSO config = lanes.Config;
            // +2: desde la fila segura previa a una avenida se busca la que sigue.
            for (int row = player.Cell.y + 2; row < player.Cell.y + 500; row++)
            {
                if (config.GetLaneType(row) != LaneType.Road || config.GetStreetStart(row) != row ||
                    !config.IsBridgeStreet(row)) continue;
                Tarea12Setup.Teleport(player, lanes, row - 1);
                Debug.Log("Prueba: la columna del puente es " + config.GetCrosswalkColumn(row) +
                    " (el jugador está en la 0).");
                return;
            }
            Debug.LogWarning("No se encontró una avenida en las siguientes 500 filas.");
        }
    }
}
