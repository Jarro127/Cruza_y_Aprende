using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Shapes = CruzaYAprende.EditorTools.Tarea6Setup;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;

namespace CruzaYAprende.EditorTools
{
    // Pone los modelos Kenney en los prefabs existentes. Se puede ejecutar de nuevo.
    // Hay que repetirlo después de "Armar tarea 6" o "Armar tarea 7".
    public static class Tarea8Setup
    {
        private const string Cars = "kenney_car-kit";
        private const string Roads = "kenney_city-kit-roads";
        private const string Suburban = "kenney_city-kit-suburban_20";
        private const string Characters = "kenney_mini-characters";

        private const string ArtRoot = "Assets/Art/Reemplazo/";
        private const string MaterialRoot = "Assets/Art/Materials/Kenney";
        private const string GeneratedRoot = "Assets/Art/Generated";
        private const string RoadMeshPath = GeneratedRoot + "/RoadStrip.asset";

        private const string PlayerPrefab = "Assets/Prefabs/Player/Player_Pedestrian.prefab";
        private const string VehiclePrefab = "Assets/Prefabs/Vehicles/VehiclePlaceholder.prefab";
        private const string RoadPrefab = "Assets/Prefabs/Lanes/RoadLane.prefab";
        private const string SafePrefab = "Assets/Prefabs/Lanes/SafeLane.prefab";
        private const string TrainPrefab = "Assets/Prefabs/Lanes/TrainLane.prefab";
        private const string LanesPath = "Assets/Data/Lanes/Lanes_Default.asset";
        private const string GridPath = "Assets/Data/Grid/Grid_Default.asset";

        // Cada fila segura usa una de estas variantes; los modelos se repiten en orden.
        private static readonly string[][] DecorThemes =
        {
            new[] { "tree-large", "tree-small", "tree-large", "planter", "tree-small", "tree-small" },
            new[] { "building-type-a", "tree-small", "building-type-b", "fence-low", "building-type-d", "tree-large" },
            new[] { "building-type-f", "building-type-g", "tree-large", "building-type-h", "planter", "tree-small" },
            new[] { "building-type-i", "fence-low", "building-type-k", "tree-small", "tree-large", "building-type-m" },
            new[] { "fence-low", "tree-small", "fence-low", "fence-low", "tree-large", "planter" },
            new[] { "building-type-n", "light-curved", "building-type-p", "dumpster", "tree-small", "building-type-r" },
            new[] { "building-type-s", "tree-large", "building-type-t", "light-curved", "building-type-u", "planter" },
            new[] { "planter", "tree-small", "light-curved", "tree-large", "construction-cone", "building-type-o" }
        };

        private static readonly HashSet<string> LoggedModels = new HashSet<string>();

        private const string PlayerModel = "character-male-a";
        private static readonly string[] VehicleModels = { "sedan", "taxi", "van", "suv", "delivery" };

        [MenuItem("Tools/CruzaYAprende/6. Armar tarea 8")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 8.");
                return;
            }
            var lanes = AssetDatabase.LoadAssetAtPath<LaneConfigSO>(LanesPath);
            var grid = AssetDatabase.LoadAssetAtPath<GridConfigSO>(GridPath);
            if (lanes == null || grid == null) throw new InvalidOperationException("Faltan datos de carriles o grid.");

            LoggedModels.Clear();
            EditPrefab(PlayerPrefab, BuildPlayer);
            EditPrefab(VehiclePrefab, root => BuildVehicle(root, lanes));
            EditPrefab(RoadPrefab, root => BuildRoad(root, lanes, grid.CellSize));
            EditPrefab(SafePrefab, root => BuildSafe(root, lanes, grid.CellSize));
            EditPrefab(TrainPrefab, root => BuildTrainSigns(root, lanes, grid.CellSize));
            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 8 armada: modelos Kenney en peatón, vehículos y carriles.");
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

        private static void BuildPlayer(GameObject prefab)
        {
            Transform visual = Shared.Child(prefab.transform, "Visual");
            var renderer = visual.GetComponent<MeshRenderer>();
            if (renderer != null) Object.DestroyImmediate(renderer);
            var filter = visual.GetComponent<MeshFilter>();
            if (filter != null) Object.DestroyImmediate(filter);
            // Con el origen en los pies, el aplastamiento al chocar no hunde el modelo.
            visual.localPosition = Vector3.zero;
            visual.localScale = Vector3.one;
            Remove(visual, "Model");
            GameObject model = Place(Characters, PlayerModel, "Model", visual, Vector3.zero, 0f,
                new Vector3(1.1f, 0.9f, 0.8f));
            foreach (Animator animator in model.GetComponentsInChildren<Animator>(true))
                Object.DestroyImmediate(animator);

            PlayerFacing facing = prefab.GetComponent<PlayerFacing>();
            if (facing == null) facing = prefab.AddComponent<PlayerFacing>();
            Shared.Set(facing, "_visual", visual);
        }

        private static void BuildVehicle(GameObject prefab, LaneConfigSO lanes)
        {
            Remove(prefab.transform, "Body");
            Remove(prefab.transform, "Cabin");
            Remove(prefab.transform, "Models");
            Transform models = Shapes.CreateEmpty("Models", prefab.transform, Vector3.zero);
            for (int i = 0; i < VehicleModels.Length; i++)
            {
                // El largo coincide con el colisionador para que no haya choques invisibles.
                GameObject model = Place(Cars, VehicleModels[i], VehicleModels[i], models, Vector3.zero, 0f,
                    new Vector3(0.88f, 1.1f, lanes.VehicleLength));
                model.SetActive(i == 0);
            }
            Shared.Set(prefab.GetComponent<Vehicle>(), "_models", models);
        }

        private static void BuildRoad(GameObject prefab, LaneConfigSO lanes, float cell)
        {
            float yaw = FindRoadYaw();
            Mesh strip = BuildRoadMesh(lanes, cell, yaw);

            Remove(prefab.transform, "RoadStrip");
            var road = new GameObject("RoadStrip", typeof(MeshFilter), typeof(MeshRenderer));
            road.transform.SetParent(prefab.transform, false);
            road.GetComponent<MeshFilter>().sharedMesh = strip;
            road.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial(Roads);
            // El suelo anterior solo se oculta: LaneSegment todavía lo usa para medir el carril.
            Transform floor = Shared.Child(prefab.transform, "Floor");
            var floorRenderer = floor.GetComponent<MeshRenderer>();
            if (floorRenderer != null) floorRenderer.enabled = false;

            Transform crosswalk = Shared.Child(prefab.transform, "Crosswalk");
            for (int i = crosswalk.childCount - 1; i >= 0; i--)
            {
                Transform child = crosswalk.GetChild(i);
                if (child.name == "Stripe" || child.name == "CrossingTile") Object.DestroyImmediate(child.gameObject);
            }
            // La cebra de road-crossing casi no se distingue y R02 depende de verla: franjas de bloques.
            Material stripe = Shapes.GetMaterial("CebraBlanca", new Color(0.97f, 0.97f, 0.94f));
            for (int i = -1; i <= 1; i++)
                Shapes.CreateBox("Stripe", crosswalk, new Vector3(0f, 0.014f, i * 0.28f * cell),
                    new Vector3(0.96f * cell, 0.012f, 0.18f * cell), stripe);

            Transform signal = Shared.Child(crosswalk, "PedestrianSignal");
            Remove(signal, "Post");
            Remove(signal, "PoleModel");
            // Las lámparas de bloques se conservan: son las que cambian de estado.
            Place(Roads, "traffic-light", "PoleModel", signal, Vector3.zero, 0f, new Vector3(0.5f, 1.1f, 0.5f));
        }

        private static void BuildSafe(GameObject prefab, LaneConfigSO lanes, float cell)
        {
            Remove(prefab.transform, "Decor");
            Transform decor = Shapes.CreateEmpty("Decor", prefab.transform, Vector3.zero);
            // Primera coordenada libre fuera de la zona jugable.
            float edge = (lanes.HalfWidthCells + 0.5f) * cell;
            float end = lanes.VisualHalfWidth * cell;

            for (int i = 0; i < DecorThemes.Length; i++)
            {
                Transform variant = Shapes.CreateEmpty("Variante" + i, decor, Vector3.zero);
                // Semilla fija: volver a armar produce el mismo paisaje.
                var random = new System.Random(100 + i);
                foreach (float side in new[] { -1f, 1f }) FillSide(variant, DecorThemes[i], side, edge, end, random);
                variant.gameObject.SetActive(i == 0);
            }
            Shared.Set(prefab.GetComponent<LaneSegment>(), "_decor", decor);
        }

        private static void FillSide(Transform parent, string[] theme, float side, float edge, float end,
            System.Random random)
        {
            float distance = edge + 0.3f;
            int index = random.Next(theme.Length);
            while (true)
            {
                string model = theme[index++ % theme.Length];
                // La cámara mira desde +X: junto a la zona jugable de ese lado no van edificios.
                if (side > 0f && distance < edge + 3f && model.StartsWith("building")) model = "tree-small";
                float width = SlotWidth(model);
                if (distance + width > end) return;
                Prop(parent, model, side * (distance + width * 0.5f), width, random);
                distance += width + 0.1f + (float)random.NextDouble() * 0.25f;
            }
        }

        private static float SlotWidth(string model)
        {
            if (model.StartsWith("building")) return 1.5f;
            if (model.StartsWith("fence") || model == "planter") return 1f;
            return model == "dumpster" ? 0.8f : 0.45f;
        }

        // La profundidad menor que una casilla evita que los adornos invadan carriles vecinos.
        private static void Prop(Transform parent, string model, float x, float width, System.Random random)
        {
            bool road = model == "light-curved" || model == "dumpster" || model == "construction-cone";
            float height = 0.4f;
            if (model.StartsWith("building")) height = 1.3f;
            else if (model == "light-curved") height = 1.2f;
            else if (model.StartsWith("tree")) height = 0.75f + (float)random.NextDouble() * 0.4f;
            Place(road ? Roads : Suburban, model, model, parent, new Vector3(x, 0f, 0f), 0f,
                new Vector3(width, height, 0.9f));
        }

        private static void BuildTrainSigns(GameObject prefab, LaneConfigSO lanes, float cell)
        {
            Transform root = Shared.Child(prefab.transform, "RailCrossing");
            Remove(root, "WarningSigns");
            Transform signs = Shapes.CreateEmpty("WarningSigns", root, Vector3.zero);
            float x = (lanes.HalfWidthCells + 0.5f) * cell + 0.55f;
            // En los bordes de la fila: por el centro pasa el tren.
            foreach (float side in new[] { -1f, 1f })
                foreach (float z in new[] { -0.45f * cell, 0.45f * cell })
                    Place(Roads, "road-sign-warning", "Warning", signs, new Vector3(side * x, 0f, z), 0f,
                        new Vector3(0.45f, 0.95f, 0.14f));
        }

        // Escala uniforme hasta caber en maxSize, centrado en X/Z y apoyado en el suelo.
        internal static GameObject Place(string kit, string modelName, string name, Transform parent,
            Vector3 position, float yaw, Vector3 maxSize)
        {
            var holder = new GameObject(name);
            GameObject model = Object.Instantiate(LoadModel(kit, modelName), holder.transform, true);
            model.name = modelName;
            model.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * model.transform.rotation;
            Bounds bounds = Measure(holder);
            model.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            Vector3 size = bounds.size;
            float scale = Mathf.Min(maxSize.x / size.x, maxSize.y / size.y, maxSize.z / size.z);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = position;
            holder.transform.localScale = Vector3.one * scale;
            Paint(holder, kit);
            if (LoggedModels.Add(modelName)) Debug.Log($"Tarea 8: {modelName} original {size:F2}, escala {scale:F2}, final {size * scale:F2}");
            return holder;
        }

        private static GameObject LoadModel(string kit, string name)
        {
            string path = ArtRoot + kit + "/Models/FBX format/" + name + ".fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) throw new InvalidOperationException("No se encontró " + path);
            return model;
        }

        private static Bounds Measure(GameObject target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) throw new InvalidOperationException("Modelo sin renderers: " + target.name);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        // Cada kit usa su propio atlas. Sin luces en la escena, el material es Unlit como los demás.
        private static Material GetMaterial(string kit)
        {
            EnsureFolder(MaterialRoot);
            string path = MaterialRoot + "/" + kit + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            string texturePath = ArtRoot + kit + "/Models/FBX format/Textures/colormap.png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null) throw new InvalidOperationException("No se encontró " + texturePath);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) throw new InvalidOperationException("No se encontró el shader URP Unlit.");
            material = new Material(shader);
            material.SetTexture("_BaseMap", texture);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Paint(GameObject target, string kit)
        {
            Material material = GetMaterial(kit);
            foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>(true))
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++) materials[i] = material;
                renderer.sharedMaterials = materials;
            }
        }

        // La calle corre sobre X: si las banquetas del modelo quedan en los extremos de X, se gira.
        private static float FindRoadYaw()
        {
            GameObject tile = CreateRawTile("road-straight", 0f);
            try
            {
                float surface = FindSurfaceHeight(tile, out Vector3 center);
                float alongX = 0f;
                float alongZ = 0f;
                ForEachTopTriangle(tile, (middle, area) =>
                {
                    if (middle.y < surface + 0.002f) return;
                    alongX += Mathf.Abs(middle.x - center.x) * area;
                    alongZ += Mathf.Abs(middle.z - center.z) * area;
                });
                float yaw = alongX > alongZ ? 90f : 0f;
                Debug.Log($"Tarea 8: giro de calle {yaw} (peso X {alongX:F3}, peso Z {alongZ:F3}).");
                return yaw;
            }
            finally
            {
                Object.DestroyImmediate(tile);
            }
        }

        private static GameObject CreateRawTile(string modelName, float yaw)
        {
            var holder = new GameObject(modelName);
            var turn = new GameObject("Turn");
            turn.transform.SetParent(holder.transform, false);
            GameObject model = Object.Instantiate(LoadModel(Roads, modelName), turn.transform, true);
            model.name = modelName;
            turn.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return holder;
        }

        // Loseta de una casilla con el asfalto exactamente en y = 0.
        private static GameObject CreateTile(string modelName, string name, float yaw, float cell)
        {
            GameObject holder = CreateRawTile(modelName, yaw);
            holder.name = name;
            Bounds bounds = Measure(holder);
            float surface = FindSurfaceHeight(holder, out _);
            Transform turn = holder.transform.GetChild(0);
            turn.position -= new Vector3(bounds.center.x, surface, bounds.center.z);
            float scaleX = cell / bounds.size.x;
            holder.transform.localScale = new Vector3(scaleX, scaleX, cell / bounds.size.z);
            return holder;
        }

        // El asfalto es la altura con más superficie mirando hacia arriba.
        private static float FindSurfaceHeight(GameObject tile, out Vector3 center)
        {
            center = Measure(tile).center;
            var areas = new Dictionary<int, float>();
            ForEachTopTriangle(tile, (middle, area) =>
            {
                int key = Mathf.RoundToInt(middle.y * 1000f);
                areas.TryGetValue(key, out float total);
                areas[key] = total + area;
            });
            if (areas.Count == 0) throw new InvalidOperationException("Loseta sin cara superior: " + tile.name);
            int best = 0;
            float largest = -1f;
            foreach (KeyValuePair<int, float> pair in areas)
                if (pair.Value > largest)
                {
                    largest = pair.Value;
                    best = pair.Key;
                }
            return best / 1000f;
        }

        private static void ForEachTopTriangle(GameObject target, Action<Vector3, float> visit)
        {
            foreach (MeshFilter filter in target.GetComponentsInChildren<MeshFilter>())
            {
                Vector3[] vertices = filter.sharedMesh.vertices;
                int[] triangles = filter.sharedMesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = filter.transform.TransformPoint(vertices[triangles[i]]);
                    Vector3 b = filter.transform.TransformPoint(vertices[triangles[i + 1]]);
                    Vector3 c = filter.transform.TransformPoint(vertices[triangles[i + 2]]);
                    Vector3 cross = Vector3.Cross(b - a, c - a);
                    float length = cross.magnitude;
                    if (length < 1e-8f || cross.y / length < 0.9f) continue;
                    visit((a + b + c) / 3f, length * 0.5f);
                }
            }
        }

        // Una sola malla por carril en vez de decenas de losetas sueltas.
        private static Mesh BuildRoadMesh(LaneConfigSO lanes, float cell, float yaw)
        {
            GameObject tile = CreateTile("road-straight", "Tile", yaw, cell);
            var parts = new List<CombineInstance>();
            try
            {
                int half = Mathf.CeilToInt(lanes.VisualHalfWidth);
                MeshFilter[] filters = tile.GetComponentsInChildren<MeshFilter>();
                for (int column = -half; column <= half; column++)
                    foreach (MeshFilter filter in filters)
                        for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                            parts.Add(new CombineInstance
                            {
                                mesh = filter.sharedMesh,
                                subMeshIndex = sub,
                                transform = Matrix4x4.Translate(Vector3.right * (column * cell)) *
                                    filter.transform.localToWorldMatrix
                            });
                var combined = new Mesh { name = "RoadStrip" };
                combined.CombineMeshes(parts.ToArray(), true, true);

                EnsureFolder(GeneratedRoot);
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(RoadMeshPath);
                if (existing == null)
                {
                    AssetDatabase.CreateAsset(combined, RoadMeshPath);
                    return combined;
                }
                // Se reutiliza el mismo asset para no romper referencias.
                EditorUtility.CopySerialized(combined, existing);
                Object.DestroyImmediate(combined);
                return existing;
            }
            finally
            {
                Object.DestroyImmediate(tile);
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        private static void Remove(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }
    }
}
