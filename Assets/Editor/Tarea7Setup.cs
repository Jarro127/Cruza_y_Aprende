using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Shapes = CruzaYAprende.EditorTools.Tarea6Setup;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;

namespace CruzaYAprende.EditorTools
{
    // Agrega barreras, luces y tren a TrainLane y conecta el detector de cruces. Se puede ejecutar de nuevo.
    public static class Tarea7Setup
    {
        private const string TrainPrefab = "Assets/Prefabs/Lanes/TrainLane.prefab";
        private const string LanesPath = "Assets/Data/Lanes/Lanes_Default.asset";
        private const string GridPath = "Assets/Data/Grid/Grid_Default.asset";
        private const string MaterialFolder = "Tren";
        // Cerca de los bordes de la fila: se puede entrar yendo adelante o atrás.
        private const float EdgeZ = 0.47f;
        private const float RaisedHeight = 1.5f;

        [MenuItem("Tools/CruzaYAprende/5. Armar tarea 7")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 7.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            CrossingMonitor monitor = Shared.Find<CrossingMonitor>(game);
            Shared.Set(monitor, "_session", Shared.Find<GameSession>(game));
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);

            BuildTrainPrefab();
            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 7 armada: barreras, luces y tren en TrainLane, sesión conectada en Game.");
        }

        private static void BuildTrainPrefab()
        {
            var lanes = AssetDatabase.LoadAssetAtPath<LaneConfigSO>(LanesPath);
            var grid = AssetDatabase.LoadAssetAtPath<GridConfigSO>(GridPath);
            if (lanes == null || grid == null) throw new InvalidOperationException("Faltan datos de carriles o grid.");

            Material red = Shapes.GetMaterial("BarreraRoja", new Color(0.85f, 0.1f, 0.08f), MaterialFolder);
            Material white = Shapes.GetMaterial("BarreraBlanca", new Color(0.93f, 0.93f, 0.9f), MaterialFolder);
            Material post = Shapes.GetMaterial("TrenOscuro", new Color(0.12f, 0.12f, 0.14f), MaterialFolder);
            Material lampOn = Shapes.GetMaterial("LuzEncendida", new Color(1f, 0.15f, 0.05f), MaterialFolder);
            Material lampOff = Shapes.GetMaterial("LuzApagada", new Color(0.28f, 0.28f, 0.3f), MaterialFolder);
            Material body = Shapes.GetMaterial("TrenCuerpo", new Color(0.95f, 0.62f, 0.08f), MaterialFolder);
            Material roof = Shapes.GetMaterial("TrenTecho", new Color(0.75f, 0.76f, 0.8f), MaterialFolder);

            GameObject prefab = PrefabUtility.LoadPrefabContents(TrainPrefab);
            try
            {
                Transform old = prefab.transform.Find("RailCrossing");
                if (old != null) Object.DestroyImmediate(old.gameObject);

                Transform root = Shapes.CreateEmpty("RailCrossing", prefab.transform, Vector3.zero);
                float cell = grid.CellSize;
                float half = (lanes.HalfWidthCells + 0.5f) * cell;

                Transform barriers = Shapes.CreateEmpty("Barriers", root, new Vector3(0f, RaisedHeight, 0f));
                var lampsA = new List<Renderer>();
                var lampsB = new List<Renderer>();
                int segments = lanes.HalfWidthCells * 2 + 1;
                float segment = half * 2f / segments;
                foreach (float z in new[] { -EdgeZ * cell, EdgeZ * cell })
                {
                    for (int i = 0; i < segments; i++)
                        Shapes.CreateBox("Arm", barriers, new Vector3(-half + segment * (i + 0.5f), 0f, z),
                            new Vector3(segment, 0.11f, 0.07f), i % 2 == 0 ? red : white);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float x = side * (half + 0.08f);
                        Shapes.CreateBox("Post", root, new Vector3(x, 0.86f, z), new Vector3(0.12f, 1.72f, 0.12f), post);
                        lampsA.Add(Shapes.CreateBox("LampA", root, new Vector3(x - 0.15f, 1.85f, z),
                            new Vector3(0.24f, 0.24f, 0.16f), lampOff));
                        lampsB.Add(Shapes.CreateBox("LampB", root, new Vector3(x + 0.15f, 1.85f, z),
                            new Vector3(0.24f, 0.24f, 0.16f), lampOff));
                    }
                }

                Rigidbody train = BuildTrain(root, lanes.TrainLength, body, roof, post);

                RailCrossingView view = prefab.GetComponent<RailCrossingView>();
                if (view == null) view = prefab.AddComponent<RailCrossingView>();
                Shared.Set(view, "_barriers", barriers);
                SetRenderers(view, "_lampsA", lampsA);
                SetRenderers(view, "_lampsB", lampsB);
                Shared.Set(view, "_lampOn", lampOn);
                Shared.Set(view, "_lampOff", lampOff);
                Shared.Set(view, "_train", train);
                Shared.Set(prefab.GetComponent<LaneSegment>(), "_railCrossing", view);

                PrefabUtility.SaveAsPrefabAsset(prefab, TrainPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        // No hay tren en los kits Kenney: se arma con bloques.
        private static Rigidbody BuildTrain(Transform parent, float length, Material body, Material roof,
            Material dark)
        {
            Transform train = Shapes.CreateEmpty("Train", parent, Vector3.zero);
            const int cars = 3;
            float carLength = length / cars;
            for (int i = 0; i < cars; i++)
            {
                float x = -length * 0.5f + carLength * (i + 0.5f);
                float width = carLength - 0.15f;
                Shapes.CreateBox("Wheels", train, new Vector3(x, 0.15f, 0f), new Vector3(width * 0.85f, 0.18f, 0.6f), dark);
                Shapes.CreateBox("Body", train, new Vector3(x, 0.64f, 0f), new Vector3(width, 0.8f, 0.72f), body);
                Shapes.CreateBox("Windows", train, new Vector3(x, 0.76f, 0f),
                    new Vector3(width * 0.8f, 0.24f, 0.74f), dark);
                Shapes.CreateBox("Roof", train, new Vector3(x, 1.09f, 0f), new Vector3(width * 0.95f, 0.1f, 0.66f), roof);
            }

            // Mismos ajustes de física que los vehículos.
            var rigidbody = train.gameObject.AddComponent<Rigidbody>();
            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;
            rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var collider = train.gameObject.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = new Vector3(length, 1f, 0.7f);
            collider.center = new Vector3(0f, 0.55f, 0f);
            train.gameObject.AddComponent<TrainHazard>();
            train.gameObject.SetActive(false);
            return rigidbody;
        }

        private static void SetRenderers(Object target, string field, List<Renderer> values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null) throw new InvalidOperationException(target.GetType().Name + " sin campo " + field);
            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedProperties();
        }
    }
}
