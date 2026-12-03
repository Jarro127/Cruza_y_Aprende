using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;

namespace CruzaYAprende.EditorTools
{
    // Iluminación: materiales Simple Lit, sol, ambiente, niebla y post-procesado. Se puede ejecutar de nuevo.
    // Hay que repetirlo si se regenera Game.
    public static class Tarea10Setup
    {
        private const string MenuScene = "Assets/Scenes/MainMenu.unity";
        private const string ProfilePath = "Assets/Settings/Cruza_Iluminacion.asset";
        private const string PipelinePath = "Assets/Settings/PC_RPAsset.asset";
        private const string MaterialRoot = "Assets/Art/Materials/";
        private const string RootName = "Iluminacion";

        private static readonly string[] LitMaterials =
        {
            "Kenney/kenney_car-kit", "Kenney/kenney_city-kit-roads", "Kenney/kenney_city-kit-suburban_20",
            "Kenney/kenney_mini-characters", "LaneRails", "LaneRoad", "LaneSafe", "LaneTrain", "SandboxGround",
            "Cebra/CebraBlanca", "Cebra/SemaforoPoste", "Tren/BarreraBlanca", "Tren/BarreraRoja",
            "Tren/TrenCuerpo", "Tren/TrenOscuro", "Tren/TrenTecho"
        };

        // Los focos siguen Unlit para que su estado se lea igual con luz o sombra.
        // Un color por encima de 1 es lo único que supera el umbral del bloom.
        private const float LampGlow = 1.5f;
        private static readonly (string name, Color color, float intensity)[] Lamps =
        {
            ("Cebra/SemaforoRojo", new Color(1f, 0.12f, 0.08f), LampGlow),
            ("Cebra/SemaforoVerde", new Color(0.1f, 0.95f, 0.3f), LampGlow),
            ("Cebra/SemaforoApagado", new Color(0.28f, 0.28f, 0.3f), 1f),
            ("Tren/LuzEncendida", new Color(1f, 0.15f, 0.05f), LampGlow),
            ("Tren/LuzApagada", new Color(0.28f, 0.28f, 0.3f), 1f)
        };

        [MenuItem("Tools/CruzaYAprende/8. Armar tarea 10")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 10.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ConvertMaterials();
            SetupLamps();
            SetupShadows();
            VolumeProfile profile = BuildProfile();
            LightScene(MenuScene, profile);
            // Game va al final para que quede abierta para probar.
            LightScene(Shared.GameScene, profile);
            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 10 armada: materiales Simple Lit, luz, niebla y post-procesado en MainMenu y Game.");
        }

        private static Material LoadMaterial(string name)
        {
            string path = MaterialRoot + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) throw new InvalidOperationException("No se encontró " + path);
            return material;
        }

        private static Shader FindShader(string name)
        {
            Shader shader = Shader.Find(name);
            if (shader == null) throw new InvalidOperationException("No se encontró el shader " + name);
            return shader;
        }

        // Cambiar solo el shader conserva el GUID (referencias de prefabs), la textura y el color.
        private static void ConvertMaterials()
        {
            Shader lit = FindShader("Universal Render Pipeline/Simple Lit");
            foreach (string name in LitMaterials)
            {
                Material material = LoadMaterial(name);
                material.shader = lit;
                // Sin brillo especular: el estilo es mate.
                material.SetColor("_SpecColor", Color.black);
                if (material.HasProperty("_SpecularHighlights")) material.SetFloat("_SpecularHighlights", 0f);
                material.DisableKeyword("_SPECGLOSSMAP");
                material.DisableKeyword("_SPECULAR_COLOR");
                EditorUtility.SetDirty(material);
            }
        }

        private static void SetupLamps()
        {
            Shader unlit = FindShader("Universal Render Pipeline/Unlit");
            foreach ((string name, Color color, float intensity) in Lamps)
            {
                Material material = LoadMaterial(name);
                material.shader = unlit;
                // Se parte del color original para que repetir el menú no acumule intensidad.
                material.SetColor("_BaseColor",
                    new Color(color.r * intensity, color.g * intensity, color.b * intensity, 1f));
                EditorUtility.SetDirty(material);
            }
        }

        private static void SetupShadows()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null) throw new InvalidOperationException("No se encontró " + PipelinePath);
            // La cámara ortográfica ve hasta unas 30 unidades: más distancia solo gasta resolución.
            pipeline.shadowDistance = 40f;
            pipeline.shadowCascadeCount = 2;
            pipeline.cascade2Split = 0.5f;
            EditorUtility.SetDirty(pipeline);
        }

        private static VolumeProfile BuildProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            // Neutral conserva los tonos de los kits y de las luces de señalización.
            GetOverride<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);

            ColorAdjustments color = GetOverride<ColorAdjustments>(profile);
            color.postExposure.Override(0.1f);
            color.contrast.Override(8f);
            color.saturation.Override(10f);

            Bloom bloom = GetOverride<Bloom>(profile);
            // Umbral sobre 1 para que las superficies blancas no brillen.
            bloom.threshold.Override(1.2f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.55f);

            Vignette vignette = GetOverride<Vignette>(profile);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.4f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T GetOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>();
                component.name = typeof(T).Name;
                // Sin esto el componente no queda guardado dentro del perfil.
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(component);
            return component;
        }

        private static void LightScene(string path, VolumeProfile profile)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (GameObject existing in scene.GetRootGameObjects())
                if (existing.name == RootName) Object.DestroyImmediate(existing);
            var root = new GameObject(RootName);

            var sunObject = new GameObject("Sol", typeof(Light));
            sunObject.transform.SetParent(root.transform, false);
            // Cruzada respecto a la cámara: las sombras caen hacia un lado y se ven.
            sunObject.transform.rotation = Quaternion.Euler(50f, 40f, 0f);
            Light sun = sunObject.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.84f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;

            var volumeObject = new GameObject("PostProcesado", typeof(Volume));
            volumeObject.transform.SetParent(root.transform, false);
            Volume volume = volumeObject.GetComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;

            Camera camera = Shared.Find<Camera>(scene);
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            EditorUtility.SetDirty(data);

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.55f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.33f, 0.29f);

            // Con la cámara a unas 20 unidades, la niebla solo alcanza las filas lejanas.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = camera.backgroundColor;
            RenderSettings.fogStartDistance = 23f;
            RenderSettings.fogEndDistance = 45f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
