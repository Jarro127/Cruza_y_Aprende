using System;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;

namespace CruzaYAprende.EditorTools
{
    // Agrega cebra y semáforo a RoadLane y el detector de entradas a Game. Se puede ejecutar de nuevo.
    public static class Tarea6Setup
    {
        private const string RoadPrefab = "Assets/Prefabs/Lanes/RoadLane.prefab";
        private const string InstructionsKey = "game.instructions";
        private const string OldInstructions =
            "WASD o flechas: una casilla. Cada choque cuesta una vida. Esc: pausa.";
        private const string NewInstructions =
            "WASD o flechas: moverte. Cruza por la cebra con luz verde (abajo). Esc: pausa.";

        [MenuItem("Tools/CruzaYAprende/4. Armar tarea 6")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 6.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            UpdateInstructions();
            BuildRoadPrefab();

            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            InfractionSystem infractions = Shared.Find<InfractionSystem>(game);
            CrossingMonitor monitor = infractions.GetComponent<CrossingMonitor>();
            if (monitor == null) monitor = infractions.gameObject.AddComponent<CrossingMonitor>();
            Shared.Set(monitor, "_player", Shared.Find<GridMovement>(game));
            Shared.Set(monitor, "_lanes", Shared.Find<LaneGenerator>(game));
            Shared.Set(monitor, "_infractions", infractions);
            Shared.Set(monitor, "_session", Shared.Find<GameSession>(game));

            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 6 armada: cebra y semáforo en RoadLane, detector de cruces en Game.");
        }

        private static void UpdateInstructions()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(Shared.Table);
            if (collection == null) throw new InvalidOperationException("No existe la tabla " + Shared.Table);
            StringTable table = collection.GetTable("es-MX") as StringTable;
            if (table == null) throw new InvalidOperationException("No existe la tabla es-MX de " + Shared.Table);

            // Solo se reemplaza el texto anterior; una redacción editada a mano se respeta.
            StringTableEntry entry = table.GetEntry(InstructionsKey);
            if (entry == null || entry.Value != OldInstructions) return;
            entry.Value = NewInstructions;
            EditorUtility.SetDirty(table);
        }

        private static void BuildRoadPrefab()
        {
            Material stripe = GetMaterial("CebraBlanca", new Color(0.93f, 0.93f, 0.9f));
            Material post = GetMaterial("SemaforoPoste", new Color(0.12f, 0.12f, 0.14f));
            Material off = GetMaterial("SemaforoApagado", new Color(0.28f, 0.28f, 0.3f));
            Material red = GetMaterial("SemaforoRojo", new Color(1f, 0.12f, 0.08f));
            Material green = GetMaterial("SemaforoVerde", new Color(0.1f, 0.95f, 0.3f));

            GameObject prefab = PrefabUtility.LoadPrefabContents(RoadPrefab);
            try
            {
                Transform old = prefab.transform.Find("Crosswalk");
                if (old != null) Object.DestroyImmediate(old.gameObject);

                Transform root = CreateEmpty("Crosswalk", prefab.transform, Vector3.zero);
                // Franjas paralelas al tráfico, repartidas en la dirección en que camina el peatón.
                for (int i = -1; i <= 1; i++)
                    CreateBox("Stripe", root, new Vector3(0f, 0.006f, i * 0.333f),
                        new Vector3(0.92f, 0.012f, 0.18f), stripe);

                Transform signal = CreateEmpty("PedestrianSignal", root, new Vector3(0.62f, 0f, -0.47f));
                CreateBox("Post", signal, new Vector3(0f, 0.55f, 0f), new Vector3(0.09f, 1.1f, 0.09f), post);
                CreateBox("Head", signal, new Vector3(0f, 1.38f, 0f), new Vector3(0.2f, 0.62f, 0.2f), post);
                // Las lámparas envuelven la caja para verse desde la cámara isométrica.
                Renderer redLamp = CreateBox("RedLamp", signal, new Vector3(0f, 1.53f, 0f),
                    new Vector3(0.28f, 0.22f, 0.28f), red);
                Renderer greenLamp = CreateBox("GreenLamp", signal, new Vector3(0f, 1.23f, 0f),
                    new Vector3(0.28f, 0.22f, 0.28f), off);

                CrosswalkView view = prefab.GetComponent<CrosswalkView>();
                if (view == null) view = prefab.AddComponent<CrosswalkView>();
                Shared.Set(view, "_root", root);
                Shared.Set(view, "_signal", signal.gameObject);
                Shared.Set(view, "_redLamp", redLamp);
                Shared.Set(view, "_greenLamp", greenLamp);
                Shared.Set(view, "_redOn", red);
                Shared.Set(view, "_greenOn", green);
                Shared.Set(view, "_off", off);
                Shared.Set(prefab.GetComponent<LaneSegment>(), "_crosswalk", view);

                PrefabUtility.SaveAsPrefabAsset(prefab, RoadPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        internal static Material GetMaterial(string name, Color color, string folder = "Cebra")
        {
            string directory = "Assets/Art/Materials/" + folder;
            if (!AssetDatabase.IsValidFolder(directory))
                AssetDatabase.CreateFolder("Assets/Art/Materials", folder);
            string path = directory + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) throw new InvalidOperationException("No se encontró el shader URP Unlit.");
            material = new Material(shader);
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        internal static Transform CreateEmpty(string name, Transform parent, Vector3 position)
        {
            Transform created = new GameObject(name).transform;
            created.SetParent(parent, false);
            created.localPosition = position;
            return created;
        }

        internal static Renderer CreateBox(string name, Transform parent, Vector3 position, Vector3 scale,
            Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            // Sin colisionador: no debe bloquear al jugador.
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = scale;
            Renderer renderer = box.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }
    }
}
