using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;
using Shapes = CruzaYAprende.EditorTools.Tarea6Setup;
using Ground = CruzaYAprende.EditorTools.Tarea11Setup;

namespace CruzaYAprende.EditorTools
{
    // Calle del conductor: avenida de 2 carriles en carriles seguros y vías, paso ancho en las calles,
    // cámara en Game e instrucciones. Se puede ejecutar de nuevo.
    // Va después del menú 14; repetirlo si se ejecuta el 14 o se regenera Game.
    public static class Tarea19Setup
    {
        private const string SafePrefab = "Assets/Prefabs/Lanes/SafeLane.prefab";
        private const string RoadPrefab = "Assets/Prefabs/Lanes/RoadLane.prefab";
        private const string TrainPrefab = "Assets/Prefabs/Lanes/TrainLane.prefab";
        private const string LanesPath = "Assets/Data/Lanes/Lanes_Default.asset";
        private const string GridPath = "Assets/Data/Grid/Grid_Default.asset";
        private const string DriverPath = "Assets/Data/Session/Driver_Default.asset";
        private const string AvenueName = "DriverAvenue";
        private const string BackName = "DriverSidewalkBack";
        private const string FrontName = "DriverSidewalkFront";
        private const string TextKey = "game.instructions.driver";
        private const string PreviousText =
            "WASD o flechas: moverte. Entra a la calle por el paso marcado. En ALTO, mantén Espacio. Esc: pausa.";
        private const string NewText =
            "W o flecha arriba: avanzar. A/D o flechas a los lados: cambiar de carril. " +
            "En ALTO, mantén Espacio. Esc: pausa.";

        // En casillas, medidos desde el centro de la avenida.
        private const float HalfRoad = DriverConfigSO.AvenueLanes * 0.5f;
        private const float AsphaltTop = 0.012f;
        // Margen de la línea de alto respecto a las orillas, igual que en la tarea 18.
        private const float LineInset = 0.06f;
        private const float EdgeInset = 0.03f;
        private const float SignalGap = 0.16f;

        private static Material _asphalt;
        private static Material _white;
        private static Material _sidewalk;
        private static Material _curb;

        [MenuItem("Tools/CruzaYAprende/15. Armar tarea 19")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 19.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            UpdateInstructions();

            var lanes = Load<LaneConfigSO>(LanesPath);
            var driver = Load<DriverConfigSO>(DriverPath);
            float cell = Load<GridConfigSO>(GridPath).CellSize;
            _asphalt = Ground.LitMaterial("AvenidaAsfalto", new Color(0.27f, 0.29f, 0.33f), "Conductor");
            _white = Ground.LitMaterial("LineaAlto", new Color(0.93f, 0.93f, 0.9f), "Conductor");
            // Los mismos materiales de la tarea 11.
            _sidewalk = Ground.LitMaterial("Banqueta", new Color(0.6f, 0.6f, 0.58f));
            _curb = Ground.LitMaterial("Bordillo", new Color(0.82f, 0.81f, 0.76f));

            float center = driver.AvenueCenter * cell;
            float halfWidth = lanes.VisualHalfWidth * cell;
            EditPrefab(SafePrefab, prefab => BuildSafe(prefab, center, halfWidth, cell));
            EditPrefab(TrainPrefab, prefab => BuildTrain(prefab, center, cell));
            EditPrefab(RoadPrefab, prefab => WidenCrossing(prefab, cell));

            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            Shared.Set(Shared.Find<DriverMode>(game), "_camera", Shared.Find<IsometricFollowCamera>(game));
            EditorSceneManager.MarkSceneDirty(game);
            if (!EditorSceneManager.SaveScene(game))
                throw new InvalidOperationException("No se pudo guardar " + game.path);

            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 19 armada: avenida del conductor, paso de dos carriles y cámara en Game.");
        }

        private static void UpdateInstructions()
        {
            StringTable table = Tarea12Setup.GetTable(out var collection);
            StringTableEntry entry = table.GetEntry(TextKey);
            if (entry == null) table.AddEntry(TextKey, NewText);
            // Una redacción editada a mano se respeta.
            else if (entry.Value == PreviousText) entry.Value = NewText;
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
        }

        private static void EditPrefab(string path, Action<GameObject> edit)
        {
            GameObject prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(prefab);
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        private static void BuildSafe(GameObject prefab, float center, float halfWidth, float cell)
        {
            Transform avenue = BuildAsphalt(prefab, center, cell);
            // Raya discontinua entre los dos carriles: un trazo por fila.
            Box("LaneDash", avenue, 0f, AsphaltTop + 0.002f, 0f, 0.07f, 0.004f, 0.5f, cell, _white);
            foreach (float side in new[] { -1f, 1f })
            {
                Box("Curb", avenue, side * (HalfRoad + Ground.CurbDepth * 0.5f), Ground.CurbHeight * 0.5f, 0f,
                    Ground.CurbDepth, Ground.CurbHeight, 1f, cell, _curb);
                float slab = Ground.SidewalkDepth - Ground.CurbDepth;
                Box("Slab", avenue, side * (HalfRoad + Ground.CurbDepth + slab * 0.5f), Ground.SidewalkHeight * 0.5f,
                    0f, slab, Ground.SidewalkHeight, 1f, cell, _sidewalk);
            }

            var segment = prefab.GetComponent<LaneSegment>();
            Shared.Set(segment, "_driverAvenue", avenue.gameObject);
            Shared.Set(segment, "_driverSidewalkBack",
                BuildCrossSidewalk(prefab.transform, BackName, -1f, center, halfWidth, cell));
            Shared.Set(segment, "_driverSidewalkFront",
                BuildCrossSidewalk(prefab.transform, FrontName, 1f, center, halfWidth, cell));
        }

        private static void BuildTrain(GameObject prefab, float center, float cell)
        {
            // Más bajo que los rieles: siguen visibles sobre el cruce.
            Transform avenue = BuildAsphalt(prefab, center, cell);
            foreach (float side in new[] { -1f, 1f })
                Box("EdgeLine", avenue, side * (HalfRoad - LineInset), AsphaltTop + 0.002f, 0f,
                    0.06f, 0.004f, 1f, cell, _white);
            Shared.Set(prefab.GetComponent<LaneSegment>(), "_driverAvenue", avenue.gameObject);
        }

        private static Transform BuildAsphalt(GameObject prefab, float center, float cell)
        {
            Remove(prefab.transform, AvenueName);
            Transform avenue = Shapes.CreateEmpty(AvenueName, prefab.transform, new Vector3(center, 0f, 0f));
            Box("Asphalt", avenue, 0f, AsphaltTop * 0.5f, 0f, HalfRoad * 2f, AsphaltTop, 1f, cell, _asphalt);
            avenue.gameObject.SetActive(false);
            return avenue;
        }

        // Banqueta de la calle transversal, abierta donde pasa la avenida. side: -1 atrás, 1 adelante.
        private static GameObject BuildCrossSidewalk(Transform parent, string name, float side, float center,
            float halfWidth, float cell)
        {
            Remove(parent, name);
            Transform root = Shapes.CreateEmpty(name, parent, Vector3.zero);
            float slab = Ground.SidewalkDepth - Ground.CurbDepth;
            // El bordillo llega hasta el de la avenida y la losa hasta la banqueta de la avenida.
            Pieces("Curb", root, center, (HalfRoad + Ground.CurbDepth) * cell, halfWidth,
                Ground.CurbHeight * cell, side * (0.5f - Ground.CurbDepth * 0.5f) * cell,
                Ground.CurbDepth * cell, _curb);
            Pieces("Slab", root, center, (HalfRoad + Ground.SidewalkDepth) * cell, halfWidth,
                Ground.SidewalkHeight * cell, side * (0.5f - Ground.CurbDepth - slab * 0.5f) * cell,
                slab * cell, _sidewalk);
            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        // Dos tramos, a izquierda y derecha del hueco, hasta los extremos visibles del carril.
        private static void Pieces(string name, Transform parent, float center, float gap, float halfWidth,
            float height, float z, float depth, Material material)
        {
            Piece(name, parent, -halfWidth, center - gap, height, z, depth, material);
            Piece(name, parent, center + gap, halfWidth, height, z, depth, material);
        }

        private static void Piece(string name, Transform parent, float from, float to, float height, float z,
            float depth, Material material) =>
            Shapes.CreateBox(name, parent, new Vector3((from + to) * 0.5f, height * 0.5f, z),
                new Vector3(to - from, height, depth), material);

        // La tarea 18 armó el paso para una columna: se ensancha a la avenida. Usa posiciones absolutas.
        private static void WidenCrossing(GameObject prefab, float cell)
        {
            Transform root = Shared.Child(prefab.transform, "DriverCrossing");
            float side = (HalfRoad + SignalGap) * cell;
            foreach (Transform child in root)
            {
                Vector3 position = child.localPosition;
                if (child.name == "PassEdge")
                    position.x = Mathf.Sign(position.x) * (HalfRoad - EdgeInset) * cell;
                else if (child.name == "VehicleSignal" || child.name == "StopSign")
                    position.x = side;
                else if (child.name.StartsWith("StopLine"))
                {
                    Vector3 scale = child.localScale;
                    scale.x = (HalfRoad - LineInset) * 2f * cell;
                    child.localScale = scale;
                }
                child.localPosition = position;
            }
        }

        // x y tamaños en casillas.
        private static void Box(string name, Transform parent, float x, float y, float z, float width,
            float height, float depth, float cell, Material material) =>
            Shapes.CreateBox(name, parent, new Vector3(x, y, z) * cell,
                new Vector3(width, height, depth) * cell, material);

        private static void Remove(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("No se encontró " + path);
            return asset;
        }
    }
}
