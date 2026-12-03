using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;

namespace CruzaYAprende.EditorTools
{
    // Fichas de norma: textos en UIStrings e íconos renderizados desde modelos Kenney.
    // Se puede ejecutar de nuevo; no toca escenas ni prefabs.
    public static class Tarea25Setup
    {
        private const string ArtRoot = "Assets/Art/Reemplazo/";
        private const string IconFolder = "Assets/Art/UI/RuleIcons";
        private const string RuleFolder = "Assets/Data/Rules/";
        private const string Roads = "kenney_city-kit-roads";
        private const string Cars = "kenney_car-kit";
        private const int IconSize = 256;
        private const int Supersample = 2;

        private readonly struct Card
        {
            public readonly string Asset, Key, Kit, Model;
            // Giro de la cámara y parte superior del modelo que entra en el ícono (los postes son largos).
            public readonly float Yaw, TopFraction;
            public readonly string What, Why, How, Mistake;

            public Card(string asset, string key, string kit, string model, float yaw, float topFraction,
                string what, string why, string how, string mistake)
            {
                Asset = asset;
                Key = key;
                Kit = kit;
                Model = model;
                Yaw = yaw;
                TopFraction = topFraction;
                What = what;
                Why = why;
                How = how;
                Mistake = mistake;
            }
        }

        // TODO-REGLA: borradores generales de seguridad vial, sin verificar contra ningún reglamento.
        // Son valores iniciales: si la clave ya tiene texto, no se pisa.
        private static readonly Card[] Cards =
        {
            new Card("R01_Semaforo", "r01", Roads, "traffic-light", 245f, 0.5f,
                "Cruza o avanza solo cuando tu semáforo lo permita. Con rojo, espera.",
                "El semáforo reparte los turnos para que peatones y vehículos no se crucen al mismo tiempo.",
                "Espera antes de la calle, mira tu señal y comprueba que el paso esté libre antes de avanzar.",
                "Entrar con rojo porque parece que no viene nadie."),
            // El kit no trae señal de paso peatonal: ícono genérico.
            new Card("R02_Cebra", "r02", Roads, "road-sign-warning", 245f, 0.6f,
                "Cuando haya un paso peatonal, cruza por él.",
                "Es el lugar donde quienes conducen esperan ver peatones.",
                "Camina hasta la cebra, espera tu turno y mantente dentro de las franjas hasta llegar al otro lado.",
                "Cortar camino en diagonal o salirse de la cebra a media calle."),
            new Card("R04_AltoTotal", "r04", Roads, "road-sign-stop", 245f, 0.6f,
                "Ante una señal de ALTO, detén el vehículo por completo antes de entrar al cruce.",
                "Al detenerte tienes tiempo de ver a peatones y vehículos antes de avanzar.",
                "Frena antes de la línea, detente del todo, observa a ambos lados y avanza cuando esté libre.",
                "Solo bajar la velocidad y seguir sin detenerse."),
            new Card("R06_BarreraTren", "r06", Roads, "construction-barrier", 150f, 1f,
                "No entres a las vías cuando la barrera esté bajando o abajo.",
                "Un tren no puede detenerse en poca distancia ni esquivarte.",
                "Espera detrás de la barrera hasta que suba por completo. Si hay luces o campana de aviso, " +
                "es mejor esperar.",
                "Intentar ganarle al tren cuando la barrera empieza a bajar."),
            // Tampoco trae señal de puente peatonal: ícono genérico.
            new Card("R07_PuentePeatonal", "r07", Roads, "road-sign-street", 135f, 0.6f,
                "En una avenida con puente peatonal, usa el puente para cruzar.",
                "El puente te separa del tráfico de una vía ancha.",
                "Busca la entrada del puente, sube y sigue de frente hasta bajar al otro lado.",
                "Cruzar por abajo para ahorrar tiempo."),
            new Card("R08_CederPaso", "r08", Cars, "ambulance", 135f, 1f,
                "Si se acerca un vehículo de emergencia, déjalo pasar antes de cruzar.",
                "Puede ir a atender a alguien, y una demora o un cruce inesperado ponen vidas en riesgo.",
                "Al oír la sirena, quédate en la banqueta, ubica el vehículo y cruza cuando haya pasado " +
                "y tengas paso.",
                "Cruzar solo porque tienes verde, aunque la sirena se esté acercando.")
        };

        [MenuItem("Tools/CruzaYAprende/20. Armar tarea 25")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 25.");
                return;
            }

            AddTexts();
            EnsureFolder(IconFolder);
            foreach (Card card in Cards)
            {
                // El sprite se crea antes de cargar la regla: reimportar puede descargar assets.
                Sprite icon = CreateIcon(card);
                var rule = AssetDatabase.LoadAssetAtPath<TrafficRuleSO>(RuleFolder + card.Asset + ".asset");
                if (rule == null) throw new InvalidOperationException("No se encontró la regla " + card.Asset);

                var serialized = new SerializedObject(rule);
                SetText(serialized, "_whatItSays", Key(card, "what"));
                SetText(serialized, "_whyItMatters", Key(card, "why"));
                SetText(serialized, "_howToDoIt", Key(card, "how"));
                SetText(serialized, "_commonMistake", Key(card, "mistake"));
                serialized.FindProperty("_icon").objectReferenceValue = icon;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rule);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Tarea 25 armada: {Cards.Length} fichas con textos e ícono. Íconos en {IconFolder}.");
        }

        private static string Key(in Card card, string field) => "rule." + card.Key + "." + field;

        private static void AddTexts()
        {
            StringTable table = Tarea12Setup.GetTable(out var collection);
            foreach (Card card in Cards)
            {
                Add(table, Key(card, "what"), card.What);
                Add(table, Key(card, "why"), card.Why);
                Add(table, Key(card, "how"), card.How);
                Add(table, Key(card, "mistake"), card.Mistake);
            }
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
        }

        private static void Add(StringTable table, string key, string value)
        {
            if (table.GetEntry(key) == null) table.AddEntry(key, value);
        }

        // La cita oficial no se asigna: queda vacía hasta que haya una fuente verificada.
        private static void SetText(SerializedObject target, string field, string key)
        {
            SerializedProperty entryKey = target.FindProperty(field + ".m_TableEntryReference.m_Key");
            SerializedProperty entryId = target.FindProperty(field + ".m_TableEntryReference.m_KeyId");
            // Una referencia cambiada a mano se respeta.
            if (!string.IsNullOrEmpty(entryKey.stringValue) || entryId.longValue != 0) return;
            target.FindProperty(field + ".m_TableReference.m_TableCollectionName").stringValue = Shared.Table;
            entryKey.stringValue = key;
        }

        // ---------- Íconos ----------

        private static Sprite CreateIcon(in Card card)
        {
            string path = IconFolder + "/" + card.Key + ".png";
            File.WriteAllBytes(path, Render(card));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException("No se pudo importar " + path);
            return sprite;
        }

        private static byte[] Render(in Card card)
        {
            string modelPath = ArtRoot + card.Kit + "/Models/FBX format/" + card.Model + ".fbx";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (source == null) throw new InvalidOperationException("No se encontró " + modelPath);
            string texturePath = ArtRoot + card.Kit + "/Models/FBX format/Textures/colormap.png";
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (atlas == null) throw new InvalidOperationException("No se encontró " + texturePath);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) throw new InvalidOperationException("No se encontró el shader URP Unlit.");

            // Material temporal sin iluminación: conserva los colores del atlas sin depender de la escena.
            var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            material.SetTexture("_BaseMap", atlas);
            // Lejos del mundo, para que la cámara solo vea el modelo.
            var origin = new Vector3(0f, 5000f, 0f);
            GameObject model = Object.Instantiate(source, origin, source.transform.rotation);
            var cameraObject = new GameObject("IconCamera") { hideFlags = HideFlags.HideAndDontSave };
            var target = new RenderTexture(IconSize * Supersample, IconSize * Supersample, 24,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { hideFlags = HideFlags.HideAndDontSave };
            bool fog = RenderSettings.fog;
            try
            {
                RenderSettings.fog = false;
                foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
                    part.gameObject.hideFlags = HideFlags.HideAndDontSave;
                Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) throw new InvalidOperationException("Modelo sin renderers: " + card.Model);
                foreach (Renderer renderer in renderers)
                {
                    var materials = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < materials.Length; i++) materials[i] = material;
                    renderer.sharedMaterials = materials;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }

                Bounds bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);

                var camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.allowHDR = false;
                camera.allowMSAA = false;
                camera.targetTexture = target;
                Frame(camera, bounds, card.Yaw, card.TopFraction);

                Color[] onBlack = Capture(camera, target, Color.black);
                Color[] onWhite = Capture(camera, target, Color.white);
                return Compose(onBlack, onWhite, card.Model);
            }
            finally
            {
                RenderSettings.fog = fog;
                Object.DestroyImmediate(model);
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(material);
            }
        }

        // Encuadre ortográfico ajustado a la caja visible del modelo.
        private static void Frame(Camera camera, Bounds bounds, float yaw, float topFraction)
        {
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            min.y = max.y - bounds.size.y * topFraction;
            var visible = new Bounds();
            visible.SetMinMax(min, max);

            Quaternion rotation = Quaternion.Euler(15f, yaw, 0f);
            Quaternion toView = Quaternion.Inverse(rotation);
            float half = 0f;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y,
                    (i & 4) == 0 ? min.z : max.z);
                Vector3 view = toView * (corner - visible.center);
                half = Mathf.Max(half, Mathf.Abs(view.x), Mathf.Abs(view.y));
            }

            float distance = bounds.size.magnitude * 2f + 1f;
            camera.transform.SetPositionAndRotation(visible.center - rotation * Vector3.forward * distance, rotation);
            camera.orthographicSize = half * 1.08f;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = distance * 2f;
        }

        private static Color[] Capture(Camera camera, RenderTexture target, Color background)
        {
            camera.backgroundColor = background;
            camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            try
            {
                texture.ReadPixels(new Rect(0f, 0f, target.width, target.height), 0, 0);
                return texture.GetPixels();
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(texture);
            }
        }

        // La transparencia sale de comparar el mismo cuadro sobre negro y sobre blanco;
        // el promedio de cada bloque suaviza los bordes.
        private static byte[] Compose(Color[] onBlack, Color[] onWhite, string model)
        {
            int width = IconSize * Supersample;
            var pixels = new Color[IconSize * IconSize];
            int covered = 0;
            for (int y = 0; y < IconSize; y++)
                for (int x = 0; x < IconSize; x++)
                {
                    Color sum = Color.clear;
                    float alpha = 0f;
                    for (int sy = 0; sy < Supersample; sy++)
                        for (int sx = 0; sx < Supersample; sx++)
                        {
                            int index = (y * Supersample + sy) * width + x * Supersample + sx;
                            if (onWhite[index].g - onBlack[index].g > 0.5f) continue;
                            sum += onBlack[index];
                            alpha += 1f;
                        }
                    if (alpha <= 0f) continue;
                    Color color = sum / alpha;
                    color.a = alpha / (Supersample * Supersample);
                    pixels[y * IconSize + x] = color;
                    covered++;
                }

            // Ni vacío ni lleno: en ambos casos el render falló.
            if (covered == 0 || covered == pixels.Length)
                throw new InvalidOperationException($"El ícono de {model} salió vacío o sin transparencia.");

            var icon = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
            icon.SetPixels(pixels);
            byte[] png = icon.EncodeToPNG();
            Object.DestroyImmediate(icon);
            return png;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
