using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Shapes = CruzaYAprende.EditorTools.Tarea6Setup;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;

namespace CruzaYAprende.EditorTools
{
    // Suelo con relieve: banquetas con bordillo, pasto en dos tonos, piedras, arbustos y suelo de fondo.
    // Se puede ejecutar de nuevo. Repetir después de "Armar tarea 8" o si se regenera Game.
    public static class Tarea11Setup
    {
        private const string SafePrefab = "Assets/Prefabs/Lanes/SafeLane.prefab";
        private const string LanesPath = "Assets/Data/Lanes/Lanes_Default.asset";
        private const string GridPath = "Assets/Data/Grid/Grid_Default.asset";
        private const string GrassPath = "Assets/Art/Materials/LaneSafe.mat";
        private const string BackdropName = "SueloFondo";
        private const string DetailName = "Detalles";

        // En casillas. La banqueta no llega al centro de la fila, donde se para el jugador.
        internal const float SidewalkDepth = 0.28f;
        internal const float SidewalkHeight = 0.04f;
        internal const float CurbDepth = 0.07f;
        internal const float CurbHeight = 0.07f;
        // Justo debajo de la base de los carriles (grosor 0.2).
        private const float BackdropTop = -0.21f;
        private const float BackdropSize = 90f;
        private const int DetailsPerSide = 3;

        private static Material _grassAlt;
        private static Material _sidewalk;
        private static Material _curb;
        private static Material _stone;
        private static Material _bush;
        private static Material _backdrop;

        [MenuItem("Tools/CruzaYAprende/9. Armar tarea 11")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 11.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var lanes = AssetDatabase.LoadAssetAtPath<LaneConfigSO>(LanesPath);
            var grid = AssetDatabase.LoadAssetAtPath<GridConfigSO>(GridPath);
            var grass = AssetDatabase.LoadAssetAtPath<Material>(GrassPath);
            if (lanes == null || grid == null || grass == null)
                throw new InvalidOperationException("Faltan datos de carriles, grid o el material del pasto.");

            _grassAlt = LitMaterial("PastoClaro", new Color(0.29f, 0.67f, 0.38f));
            _sidewalk = LitMaterial("Banqueta", new Color(0.6f, 0.6f, 0.58f));
            _curb = LitMaterial("Bordillo", new Color(0.82f, 0.81f, 0.76f));
            _stone = LitMaterial("Piedra", new Color(0.55f, 0.56f, 0.59f));
            _bush = LitMaterial("Arbusto", new Color(0.13f, 0.4f, 0.21f));
            _backdrop = LitMaterial("PastoFondo", new Color(0.18f, 0.45f, 0.28f));

            BuildSafeLane(lanes, grid.CellSize, grass);
            BuildBackdrop();
            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 11 armada: banquetas, pasto en dos tonos, piedras y arbustos, y suelo de fondo en Game.");
        }

        // Mismo acabado mate que la tarea 10, sin depender de volver a ejecutarla.
        internal static Material LitMaterial(string name, Color color, string folder = "Suelo")
        {
            Material material = Shapes.GetMaterial(name, color, folder);
            Shader lit = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (lit == null) throw new InvalidOperationException("No se encontró el shader URP Simple Lit.");
            material.shader = lit;
            material.SetColor("_BaseColor", color);
            material.SetColor("_SpecColor", Color.black);
            if (material.HasProperty("_SpecularHighlights")) material.SetFloat("_SpecularHighlights", 0f);
            material.DisableKeyword("_SPECGLOSSMAP");
            material.DisableKeyword("_SPECULAR_COLOR");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void BuildSafeLane(LaneConfigSO lanes, float cell, Material grass)
        {
            GameObject prefab = PrefabUtility.LoadPrefabContents(SafePrefab);
            try
            {
                var segment = prefab.GetComponent<LaneSegment>();
                var ground = Shared.Child(prefab.transform, "Floor").GetComponent<Renderer>();
                if (ground == null) throw new InvalidOperationException("El suelo de SafeLane no tiene Renderer.");
                float width = lanes.VisualHalfWidth * 2f * cell;

                GameObject back = BuildSidewalk(prefab.transform, "SidewalkBack", -1f, width, cell);
                GameObject front = BuildSidewalk(prefab.transform, "SidewalkFront", 1f, width, cell);
                BuildDetails(Shared.Child(prefab.transform, "Decor"), lanes, cell);

                Shared.Set(segment, "_ground", ground);
                Shared.Set(segment, "_sidewalkBack", back);
                Shared.Set(segment, "_sidewalkFront", front);
                var serialized = new SerializedObject(segment);
                SerializedProperty tones = serialized.FindProperty("_groundTones");
                tones.arraySize = 2;
                tones.GetArrayElementAtIndex(0).objectReferenceValue = grass;
                tones.GetArrayElementAtIndex(1).objectReferenceValue = _grassAlt;
                serialized.ApplyModifiedProperties();

                PrefabUtility.SaveAsPrefabAsset(prefab, SafePrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        // side: -1 borde trasero (-Z), 1 borde delantero (+Z). El bordillo queda del lado de la calle.
        private static GameObject BuildSidewalk(Transform parent, string name, float side, float width, float cell)
        {
            Remove(parent, name);
            Transform root = Shapes.CreateEmpty(name, parent, Vector3.zero);
            float slab = SidewalkDepth - CurbDepth;
            Shapes.CreateBox("Curb", root,
                new Vector3(0f, CurbHeight * 0.5f, side * (0.5f - CurbDepth * 0.5f)) * cell,
                new Vector3(width, CurbHeight * cell, CurbDepth * cell), _curb);
            Shapes.CreateBox("Slab", root,
                new Vector3(0f, SidewalkHeight * 0.5f, side * (0.5f - CurbDepth - slab * 0.5f)) * cell,
                new Vector3(width, SidewalkHeight * cell, slab * cell), _sidewalk);
            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        // Van en la franja libre entre la última casilla jugable y el primer adorno del paisaje.
        private static void BuildDetails(Transform decor, LaneConfigSO lanes, float cell)
        {
            float edge = (lanes.HalfWidthCells + 0.5f) * cell;
            for (int i = 0; i < decor.childCount; i++)
            {
                Transform variant = decor.GetChild(i);
                Remove(variant, DetailName);
                Transform details = Shapes.CreateEmpty(DetailName, variant, Vector3.zero);
                // Semilla fija: volver a armar produce el mismo resultado.
                var random = new System.Random(200 + i);
                foreach (float side in new[] { -1f, 1f })
                    for (int n = 0; n < DetailsPerSide; n++)
                    {
                        float x = side * (edge + Range(random, 0.13f, 0.18f) * cell);
                        // Un tercio de la fila para cada uno, sin salir de la zona de pasto.
                        float z = ((n - 1) * 0.15f + Range(random, -0.03f, 0.03f)) * cell;
                        var position = new Vector3(x, 0f, z);
                        if (random.NextDouble() < 0.5) Bush(details, position, cell, random);
                        else Stone(details, position, cell, random);
                    }
            }
        }

        private static void Stone(Transform parent, Vector3 position, float cell, System.Random random)
        {
            float size = Range(random, 0.09f, 0.15f) * cell;
            float height = size * Range(random, 0.5f, 0.7f);
            Block("Stone", parent, position + Vector3.up * (height * 0.5f),
                new Vector3(size, height, size * 0.8f), _stone, random);
        }

        private static void Bush(Transform parent, Vector3 position, float cell, System.Random random)
        {
            float size = Range(random, 0.13f, 0.17f) * cell;
            Block("BushBase", parent, position + Vector3.up * (size * 0.35f),
                new Vector3(size, size * 0.7f, size), _bush, random);
            Block("BushTop", parent, position + Vector3.up * (size * 0.9f),
                Vector3.one * (size * 0.6f), _bush, random);
        }

        private static void Block(string name, Transform parent, Vector3 position, Vector3 scale,
            Material material, System.Random random)
        {
            Renderer box = Shapes.CreateBox(name, parent, position, scale, material);
            box.transform.localRotation = Quaternion.Euler(0f, Range(random, 0f, 90f), 0f);
        }

        private static float Range(System.Random random, float min, float max) =>
            min + (float)random.NextDouble() * (max - min);

        private static void BuildBackdrop()
        {
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            foreach (GameObject existing in game.GetRootGameObjects())
                if (existing.name == BackdropName) Object.DestroyImmediate(existing);

            const float thickness = 0.1f;
            Renderer ground = Shapes.CreateBox(BackdropName, null,
                new Vector3(0f, BackdropTop - thickness * 0.5f, 0f),
                new Vector3(BackdropSize, thickness, BackdropSize), _backdrop);
            ground.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            WorldBackdrop follow = ground.gameObject.AddComponent<WorldBackdrop>();
            Shared.Set(follow, "_camera", Shared.Find<IsometricFollowCamera>(game));

            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
        }

        private static void Remove(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }
    }
}
