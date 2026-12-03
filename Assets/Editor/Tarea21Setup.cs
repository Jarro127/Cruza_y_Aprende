using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Shapes = CruzaYAprende.EditorTools.Tarea6Setup;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;
using Ui = CruzaYAprende.EditorTools.Tarea16Setup;

namespace CruzaYAprende.EditorTools
{
    // Pulido del Peatón: salto, choque, récord, consejos y flecha del puente. Se puede ejecutar de nuevo.
    // Va después del menú 16; repetirlo si se regenera Game o se ejecutan los menús 7 u 11.
    public static class Tarea21Setup
    {
        private const string RoadPrefab = "Assets/Prefabs/Lanes/RoadLane.prefab";
        private const string LanesPath = "Assets/Data/Lanes/Lanes_Default.asset";
        private const string GridPath = "Assets/Data/Grid/Grid_Default.asset";
        private const string ConfigPath = "Assets/Data/UI/Polish_Default.asset";
        private const string DustName = "JuiceDust";
        private const string FlashName = "HitFlash";
        private const string TipName = "TipCard";
        private const string RecordName = "ResultRecord";
        private const string ArrowName = "BridgeArrow";

        // TODO-REGLA: los consejos resumen los textos borrador de R02, R06 y R07; verificarlos con ellos.
        private static readonly string[,] Texts =
        {
            { "result.newRecord", "¡Nuevo récord!" },
            { "tip.crosswalk", "Cebra: espera la luz verde (abajo) y cruza sin salirte de las franjas." },
            { "tip.train", "Vías: si la barrera está bajando o abajo, espera antes de cruzar." },
            { "tip.avenue", "Avenida: busca la flecha y cruza por el puente peatonal." }
        };

        [MenuItem("Tools/CruzaYAprende/17. Armar tarea 21")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 21.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            for (int i = 0; i < Texts.GetLength(0); i++) Tarea12Setup.AddText(Texts[i, 0], Texts[i, 1]);
            CreateConfig();
            BuildArrow();

            // La escena se abre antes de cargar assets: abrirla puede descargar los que no estén en uso.
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            BuildGame(game);
            EditorSceneManager.MarkSceneDirty(game);
            if (!EditorSceneManager.SaveScene(game))
                throw new InvalidOperationException("No se pudo guardar " + game.path);

            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 21 armada: salto con polvo, choque, récord, consejos y flecha del puente.");
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("No se encontró " + path);
            return asset;
        }

        // Si el asset ya existe no se pisa: conserva los valores ajustados a mano.
        private static void CreateConfig()
        {
            if (AssetDatabase.LoadAssetAtPath<PolishConfigSO>(ConfigPath) != null) return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<PolishConfigSO>(), ConfigPath);
            AssetDatabase.SaveAssets();
        }

        // ---------- Flecha sobre la entrada del puente ----------

        private static void BuildArrow()
        {
            // Sin iluminación: debe distinguirse aunque quede en sombra.
            Material material = Shapes.GetMaterial("FlechaPuente", new Color(1f, 0.42f, 0.05f), "Pulido");
            float cell = Load<GridConfigSO>(GridPath).CellSize;
            float height = Load<LaneConfigSO>(LanesPath).BridgeHeight;
            var config = Load<PolishConfigSO>(ConfigPath);

            GameObject prefab = PrefabUtility.LoadPrefabContents(RoadPrefab);
            try
            {
                Transform bridge = prefab.transform.Find("Bridge");
                if (bridge == null) throw new InvalidOperationException("Ejecuta primero 'Armar tarea 13'.");
                // Solo la primera fila de la avenida activa la escalera trasera, y la flecha con ella.
                Transform stairs = Shared.Child(bridge, "StairsBack");
                Transform old = stairs.Find(ArrowName);
                if (old != null) Object.DestroyImmediate(old.gameObject);

                Transform arrow = Shapes.CreateEmpty(ArrowName, stairs,
                    new Vector3(0f, height + 1.05f, -0.62f) * cell);
                // Pirámide invertida de bloques: apunta hacia abajo desde cualquier ángulo.
                for (int i = 0; i < 4; i++)
                {
                    float width = 0.09f + 0.12f * i;
                    ArrowBox(arrow, "Tip", 0.04f + 0.08f * i, new Vector3(width, 0.08f, width), cell, material);
                }
                ArrowBox(arrow, "Shaft", 0.44f, new Vector3(0.17f, 0.24f, 0.17f), cell, material);

                var bob = arrow.gameObject.AddComponent<BobbingArrow>();
                var serialized = new SerializedObject(bob);
                serialized.FindProperty("_config").objectReferenceValue = config;
                serialized.FindProperty("_cellSize").floatValue = cell;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(prefab, RoadPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        private static void ArrowBox(Transform parent, string name, float y, Vector3 scale, float cell,
            Material material)
        {
            Renderer box = Shapes.CreateBox(name, parent, Vector3.up * (y * cell), scale * cell, material);
            box.shadowCastingMode = ShadowCastingMode.Off;
            box.receiveShadows = false;
        }

        // ---------- Escena de juego ----------

        private static void BuildGame(Scene scene)
        {
            var config = Load<PolishConfigSO>(ConfigPath);
            Ui.Look look = Ui.LoadLook();
            GameSession session = Shared.Find<GameSession>(scene);
            EventBus events = Shared.Find<EventBus>(scene);
            GridMovement player = Shared.Find<GridMovement>(scene);
            HUDController hud = Shared.Find<HUDController>(scene);
            ResultPanel result = Shared.Find<ResultPanel>(scene);
            var texts = Shared.Get<TextCatalogSO>(result, "_texts");
            var score = Shared.Get<TMP_Text>(hud, "_scoreLabel");
            var canvas = (RectTransform)score.GetComponentInParent<Canvas>(true).rootCanvas.transform;

            BuildJuice(config, player);
            BuildFlash(config, hud, events, player, Shared.Find<IsometricFollowCamera>(scene), canvas);
            BuildTips(config, look, hud, session, events, player, Shared.Find<LaneGenerator>(scene), texts,
                canvas, score);
            BuildRecord(look, result, session, events, texts);
        }

        private static T Component<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        private static void BuildJuice(PolishConfigSO config, GridMovement player)
        {
            var visual = Shared.Get<Transform>(player, "_visual");
            Transform model = Shared.Child(visual, "Model");
            float cell = player.Config.CellSize;
            Material material = Tarea11Setup.LitMaterial("PolvoSalto", new Color(0.88f, 0.82f, 0.68f), "Pulido");

            Transform old = player.transform.Find(DustName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var created = new GameObject(DustName, typeof(ParticleSystem));
            created.transform.SetParent(player.transform, false);
            var dust = created.GetComponent<ParticleSystem>();

            // El sistema queda en marcha sin emisión propia: solo salen las partículas que pide PlayerJuice.
            ParticleSystem.MainModule main = dust.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f * cell, 1.4f * cell);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f * cell, 0.16f * cell);
            main.gravityModifier = 0.1f;
            main.startColor = Color.white;

            ParticleSystem.EmissionModule emission = dust.emission;
            emission.enabled = false;

            // Anillo horizontal a ras de suelo: el polvo sale hacia los lados.
            ParticleSystem.ShapeModule shape = dust.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.24f * cell;
            shape.radiusThickness = 0f;
            shape.position = new Vector3(0f, 0.07f * cell, 0f);
            shape.rotation = new Vector3(90f, 0f, 0f);

            ParticleSystem.SizeOverLifetimeModule size = dust.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = created.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            renderer.sharedMaterial = material;
            renderer.enableGPUInstancing = false;
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            PlayerJuice juice = Component<PlayerJuice>(player.gameObject);
            Shared.Set(juice, "_config", config);
            Shared.Set(juice, "_movement", player);
            Shared.Set(juice, "_model", model);
            Shared.Set(juice, "_dust", dust);
        }

        private static void BuildFlash(PolishConfigSO config, HUDController hud, EventBus events,
            GridMovement player, IsometricFollowCamera camera, RectTransform canvas)
        {
            RectTransform rect = Recreate(canvas, FlashName, typeof(Image));
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = rect.GetComponent<Image>();
            image.raycastTarget = false;
            image.color = Color.clear;
            image.enabled = false;
            // Encima de todo, sin bloquear los botones.
            rect.SetAsLastSibling();

            var collision = player.GetComponent<PlayerCollision>();
            if (collision == null) throw new InvalidOperationException("El jugador no tiene PlayerCollision");
            HitFeedback feedback = Component<HitFeedback>(hud.gameObject);
            Shared.Set(feedback, "_config", config);
            Shared.Set(feedback, "_events", events);
            Shared.Set(feedback, "_collision", collision);
            Shared.Set(feedback, "_camera", camera);
            Shared.Set(feedback, "_flash", image);
        }

        private static void BuildTips(PolishConfigSO config, Ui.Look look, HUDController hud, GameSession session,
            EventBus events, GridMovement player, LaneGenerator lanes, TextCatalogSO texts, RectTransform canvas,
            TMP_Text source)
        {
            RectTransform rect = Recreate(canvas, TipName, typeof(Image));
            // Abajo al centro: no tapa al jugador ni los paneles superiores.
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 48f);
            rect.sizeDelta = new Vector2(960f, 132f);
            rect.GetComponent<Image>().raycastTarget = false;
            // Primero en el lienzo: cualquier panel se dibuja encima.
            rect.SetAsFirstSibling();

            TMP_Text label = Object.Instantiate(source, rect, false);
            label.name = "TipLabel";
            label.gameObject.SetActive(true);
            label.text = string.Empty;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.enableAutoSizing = true;
            label.fontSizeMax = source.fontSize;
            label.fontSizeMin = source.fontSize * 0.6f;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = new Vector2(32f, 16f);
            labelRect.offsetMax = new Vector2(-32f, -16f);
            // El aviso se activa y desactiva solo: una sombra hermana quedaría suelta.
            Ui.StylePanel(rect, look, false);
            rect.gameObject.SetActive(false);

            TipCards tips = Component<TipCards>(hud.gameObject);
            Shared.Set(tips, "_config", config);
            Shared.Set(tips, "_session", session);
            Shared.Set(tips, "_events", events);
            Shared.Set(tips, "_player", player);
            Shared.Set(tips, "_lanes", lanes);
            Shared.Set(tips, "_texts", texts);
            Shared.Set(tips, "_root", rect.gameObject);
            Shared.Set(tips, "_label", label);
        }

        private static void BuildRecord(Ui.Look look, ResultPanel result, GameSession session, EventBus events,
            TextCatalogSO texts)
        {
            var root = Shared.Get<GameObject>(result, "_root");
            var card = (RectTransform)Shared.Child(root.transform, "ResultCard");
            // Posiciones fijas: repetir el menú no desplaza nada dos veces.
            card.sizeDelta = new Vector2(card.sizeDelta.x, 836f);
            Shared.Record(card);

            var score = Shared.Get<TMP_Text>(result, "_scoreLabel");
            Transform old = card.Find(RecordName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            TMP_Text record = Object.Instantiate(score, card, false);
            record.name = RecordName;
            record.text = string.Empty;
            record.color = new Color(1f, 0.82f, 0.2f);
            record.fontStyle = FontStyles.Bold;
            record.alignment = TextAlignmentOptions.Center;
            PlaceTop(record.rectTransform, 188f);
            record.rectTransform.sizeDelta = new Vector2(score.rectTransform.sizeDelta.x, 52f);
            record.gameObject.SetActive(false);

            Transform summary = Shared.Child(card, "ResultSummary");
            PlaceTop((RectTransform)summary, 248f);
            PlaceTop((RectTransform)Shared.Get<Button>(result, "_retry").transform, 652f);
            PlaceTop((RectTransform)Shared.Get<Button>(result, "_menu").transform, 740f);
            // Vuelve a ajustar la sombra al nuevo alto.
            Ui.StylePanel(card, look, true);

            RecordNotice notice = Component<RecordNotice>(result.gameObject);
            Shared.Set(notice, "_session", session);
            Shared.Set(notice, "_events", events);
            Shared.Set(notice, "_texts", texts);
            Shared.Set(notice, "_label", record);
        }

        // top es la distancia desde el borde superior de la tarjeta, sea cual sea el pivote.
        private static void PlaceTop(RectTransform rect, float top)
        {
            Vector2 position = rect.anchoredPosition;
            position.y = -top - (1f - rect.pivot.y) * rect.sizeDelta.y;
            rect.anchoredPosition = position;
            EditorUtility.SetDirty(rect);
            Shared.Record(rect);
        }

        // Repetible: el objeto anterior se quita antes de volver a crearlo.
        private static RectTransform Recreate(RectTransform canvas, string name, Type component)
        {
            Transform old = canvas.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var created = new GameObject(name, typeof(RectTransform), component);
            created.layer = canvas.gameObject.layer;
            var rect = (RectTransform)created.transform;
            rect.SetParent(canvas, false);
            return rect;
        }

        // Ayuda de prueba: los consejos y el récord se guardan en la computadora.
        [MenuItem("Tools/CruzaYAprende/Probar/Olvidar récord y consejos")]
        private static void ForgetProgress()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Sal de Play Mode antes de olvidar el récord y los consejos.");
                return;
            }
            PlayerPrefs.DeleteKey(RecordNotice.PrefsKey);
            for (int i = 0; i < TipCards.Count; i++) PlayerPrefs.DeleteKey(TipCards.PrefsKey(i));
            PlayerPrefs.Save();
            Debug.Log("Prueba: récord y consejos olvidados.");
        }
    }
}
