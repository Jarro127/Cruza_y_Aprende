using System;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;
using Shapes = CruzaYAprende.EditorTools.Tarea6Setup;
using Ui = CruzaYAprende.EditorTools.Tarea16Setup;

namespace CruzaYAprende.EditorTools
{
    // Portada: mundo del juego de fondo, cámara lenta, personaje y título. Solo modifica MainMenu.
    // Se puede ejecutar de nuevo. Repetir si se regenera MainMenu (menús 1, 8 y 12, y después este).
    public static class Tarea17Setup
    {
        private const string MenuScene = "Assets/Scenes/MainMenu.unity";
        private const string PlayerPrefab = "Assets/Prefabs/Player/Player_Pedestrian.prefab";
        private const string GridPath = "Assets/Data/Grid/Grid_Default.asset";
        private const string StylePath = "Assets/Data/UI/UIStyle_Default.asset";
        private const string GroundPath = "Assets/Art/Materials/Suelo/PastoFondo.mat";
        private const string TitleMaterialPath = "Assets/Art/UI/UI_Titulo.mat";
        private const string WorldName = "PortadaMundo";
        private const string TitleTtfPath = "Assets/Art/Fonts/LilitaOne/LilitaOne-Regular.ttf";
        private const string TitleFontPath = "Assets/Art/Fonts/LilitaOne/LilitaOne SDF.asset";
        private const string CharacterFolder =
            "Assets/Art/Reemplazo/kenney_mini-characters/Models/FBX format/";

        private static readonly Color Sky = new Color(0.08f, 0.12f, 0.17f);
        // Mismo ángulo que la cámara del juego.
        private static readonly Vector3 CameraOffset = new Vector3(10f, 14f, -10f);
        // Del personaje al punto que mira la cámara: así queda abajo a la derecha, libre del menú.
        private static readonly Vector3 LookFromCharacter = new Vector3(-6f, 0f, -1f);
        private const int CharacterColumn = 1;

        [MenuItem("Tools/CruzaYAprende/13. Armar tarea 17")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 17.");
                return;
            }
            if (!File.Exists(Shared.GameScene) || !File.Exists(MenuScene) || !File.Exists(StylePath))
            {
                Debug.LogError("Ejecuta primero 'Armar tarea 4' y 'Armar tarea 16'.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // El fondo usa exactamente los mismos datos y prefabs que Game.
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            LaneGenerator source = Shared.Find<LaneGenerator>(game);
            string[] fields = { "_config", "_safePrefab", "_roadPrefab", "_trainPrefab", "_vehiclePrefab" };
            var paths = new string[fields.Length];
            var types = new Type[fields.Length];
            for (int i = 0; i < fields.Length; i++)
            {
                Object reference = Shared.Get<Object>(source, fields[i]);
                paths[i] = AssetDatabase.GetAssetPath(reference);
                types[i] = reference.GetType();
            }

            Scene menu = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            var references = new Object[fields.Length];
            for (int i = 0; i < fields.Length; i++)
            {
                Object asset = AssetDatabase.LoadAssetAtPath<Object>(paths[i]);
                // En un prefab se necesita el componente, no el GameObject raíz.
                references[i] = asset is GameObject prefab ? prefab.GetComponent(types[i]) : asset;
                if (references[i] == null) throw new InvalidOperationException("No se pudo cargar " + paths[i]);
            }

            var style = Load<UIStyleSO>(StylePath);
            // Escribe en el asset los valores de portada para que se puedan ajustar en el Inspector.
            EditorUtility.SetDirty(style);

            Camera camera = Shared.Find<Camera>(menu);
            BuildWorld(camera, style, (LaneConfigSO)references[0], fields, references);
            BuildInterface(menu, style);

            EditorSceneManager.MarkSceneDirty(menu);
            if (!EditorSceneManager.SaveScene(menu))
                throw new InvalidOperationException("No se pudo guardar " + MenuScene);
            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 17 armada: portada con mundo de fondo, cámara lenta, personaje y título.");
        }

        // ---------- Mundo ----------

        private static void BuildWorld(Camera camera, UIStyleSO style, LaneConfigSO lanes, string[] fields,
            Object[] references)
        {
            foreach (GameObject existing in camera.gameObject.scene.GetRootGameObjects())
                if (existing.name == WorldName) Object.DestroyImmediate(existing);

            var grid = Load<GridConfigSO>(GridPath);
            float cell = grid.CellSize;
            int row = FindCharacterRow(lanes);
            var characterCell = new Vector2Int(CharacterColumn, row);
            var characterPosition = new Vector3(characterCell.x, 0f, characterCell.y) * cell;
            Vector3 focus = characterPosition + LookFromCharacter * cell;

            var world = new GameObject(WorldName);

            // El generador necesita un jugador: este no se mueve ni tiene entrada ni colisiones.
            var anchor = new GameObject("PersonajePortada");
            anchor.transform.SetParent(world.transform, false);
            anchor.transform.position = characterPosition;
            Transform visual = Shapes.CreateEmpty("Visual", anchor.transform, Vector3.zero);
            // Casi de frente a la cámara, en tres cuartos.
            visual.localRotation = Quaternion.Euler(0f, style.MenuCharacterTurn, 0f) *
                Quaternion.LookRotation(new Vector3(CameraOffset.x, 0f, CameraOffset.z));

            Transform hop = Shapes.CreateEmpty("Salto", visual, Vector3.zero);
            Transform model = Shared.Child(Shared.Child(Load<GameObject>(PlayerPrefab).transform, "Visual"), "Model");
            GameObject copy = Object.Instantiate(model.gameObject, hop, false);
            copy.name = "Model";
            copy.transform.localScale = model.localScale * style.MenuCharacterSize;
            AddIdle(hop.gameObject, copy.transform.GetChild(0).gameObject, style);

            GridMovement movement = anchor.AddComponent<GridMovement>();
            Shared.Set(movement, "_config", grid);
            Shared.Set(movement, "_visual", visual);
            var serialized = new SerializedObject(movement);
            serialized.FindProperty("_initialCell").vector2IntValue = characterCell;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var lanesObject = new GameObject("CarrilesPortada");
            lanesObject.transform.SetParent(world.transform, false);
            LaneGenerator generator = lanesObject.AddComponent<LaneGenerator>();
            Shared.Set(generator, "_player", movement);
            Shared.Set(generator, "_camera", camera);
            for (int i = 0; i < fields.Length; i++) Shared.Set(generator, fields[i], references[i]);

            // Mismas medidas que el suelo de fondo de la tarea 11; aquí no necesita seguir a la cámara.
            Renderer ground = Shapes.CreateBox("SueloPortada", world.transform,
                new Vector3(0f, -0.26f, focus.z), new Vector3(90f, 0.1f, 90f), Load<Material>(GroundPath));
            ground.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            camera.orthographic = true;
            camera.orthographicSize = style.MenuCameraSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Sky;
            camera.transform.SetPositionAndRotation(focus + CameraOffset,
                Quaternion.LookRotation(-CameraOffset, Vector3.up));
            RenderSettings.fogColor = Sky;

            MenuCameraDrift drift = camera.GetComponent<MenuCameraDrift>();
            if (drift == null) drift = camera.gameObject.AddComponent<MenuCameraDrift>();
            Shared.Set(drift, "_style", style);
            EditorUtility.SetDirty(camera);
            Debug.Log("Tarea 17: personaje en la fila " + row + ".");
        }

        // Las rutas del clip parten de la raíz del FBX, que es el hijo de "Model".
        private static void AddIdle(GameObject hop, GameObject modelRoot, UIStyleSO style)
        {
            AnimationClip idle = LoadIdleClip(modelRoot.name);
            // También se aplica al guardar, para que la pose se vea sin entrar en Play Mode.
            idle.SampleAnimation(modelRoot, 0f);

            Animator animator = modelRoot.GetComponent<Animator>();
            if (animator == null) animator = modelRoot.AddComponent<Animator>();
            animator.applyRootMotion = false;

            MenuCharacterIdle behaviour = hop.AddComponent<MenuCharacterIdle>();
            Shared.Set(behaviour, "_style", style);
            Shared.Set(behaviour, "_animator", animator);
            Shared.Set(behaviour, "_idle", idle);
        }

        private static AnimationClip LoadIdleClip(string modelName)
        {
            string path = CharacterFolder + modelName + ".fbx";
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is AnimationClip clip && clip.name == "idle") return clip;
            throw new InvalidOperationException("No se encontró la animación 'idle' en " + path);
        }

        // Una fila de pasto con calles justo delante; mejor si además se ve una vía.
        private static int FindCharacterRow(LaneConfigSO lanes)
        {
            lanes.ClearLayout();
            int best = 0;
            int bestScore = -1;
            for (int row = 3; row <= 40; row++)
            {
                if (lanes.GetLaneType(row) != LaneType.Safe || lanes.GetLaneType(row - 1) != LaneType.Safe) continue;
                int score = lanes.GetLaneType(row + 1) == LaneType.Safe ? 2 : 0;
                for (int ahead = 1; ahead <= 5; ahead++)
                    if (lanes.GetLaneType(row + ahead) == LaneType.Road) score += 2;
                for (int offset = -4; offset <= 7; offset++)
                    if (lanes.GetLaneType(row + offset) == LaneType.Train)
                    {
                        score += 5;
                        break;
                    }
                if (score <= bestScore) continue;
                best = row;
                bestScore = score;
            }
            lanes.ClearLayout();
            if (bestScore < 0) throw new InvalidOperationException("No hay una fila de pasto para el personaje.");
            return best;
        }

        // ---------- Interfaz ----------

        private static void BuildInterface(Scene scene, UIStyleSO style)
        {
            Ui.Look look = Ui.LoadLook();
            var title = Require(scene, "MenuTitle").GetComponent<TMP_Text>();
            var warning = Require(scene, "MenuReviewWarning").GetComponent<TMP_Text>();
            var play = (RectTransform)Require(scene, "PlayButton").transform;
            var quit = (RectTransform)Require(scene, "QuitButton").transform;
            var canvas = (RectTransform)title.transform.parent;

            var top = new Vector2(0.5f, 1f);
            Place(title.rectTransform, top, top, new Vector2(0f, -70f), new Vector2(1760f, 170f));
            title.alignment = TextAlignmentOptions.Center;
            // Lilita One ya es gruesa: la negrita simulada la empasta.
            title.fontStyle = FontStyles.Normal;
            title.enableAutoSizing = true;
            title.fontSizeMin = 56f;
            title.fontSizeMax = 128f;
            title.color = style.TitleColor;
            TMP_FontAsset font = TitleFont();
            title.font = font;
            title.fontSharedMaterial = TitleMaterial(font, style);
            title.UpdateMeshPadding();
            Dirty(title);

            // Los botones van sobre un panel a la izquierda; queda sitio para elegir modo (tarea 18).
            var left = new Vector2(0f, 0.5f);
            var center = new Vector2(0.5f, 0.5f);
            RectTransform panel = Panel(canvas, "PortadaPanel", look, style);
            Place(panel, left, center, new Vector2(370f, -80f), new Vector2(500f, 300f));
            RectTransform shadow = Ui.StylePanel(panel, look, true);
            panel.GetComponent<Image>().color = style.MenuPanel;
            Place(play, left, center, new Vector2(370f, -26f), play.sizeDelta);
            Place(quit, left, center, new Vector2(370f, -134f), quit.sizeDelta);

            // La advertencia necesita fondo propio para leerse sobre el mundo.
            var bottom = new Vector2(0.5f, 0f);
            RectTransform strip = Panel(canvas, "PortadaAviso", look, style);
            Place(strip, bottom, bottom, new Vector2(0f, 24f), new Vector2(1560f, 64f));
            Ui.StylePanel(strip, look, false);
            strip.GetComponent<Image>().color = style.MenuPanel;
            Place(warning.rectTransform, bottom, bottom, new Vector2(0f, 32f), new Vector2(1520f, 48f));
            warning.alignment = TextAlignmentOptions.Center;
            Dirty(warning);

            // Los paneles se dibujan primero para quedar detrás del texto y los botones.
            shadow.SetAsFirstSibling();
            panel.SetSiblingIndex(1);
            strip.SetSiblingIndex(2);
        }

        private static RectTransform Panel(RectTransform canvas, string name, Ui.Look look, UIStyleSO style)
        {
            Image image = Ui.Layer(canvas, name, look.Panel, style.MenuPanel);
            return image.rectTransform;
        }

        // Atlas fijo con ASCII y español: no depende de generar letras durante la partida.
        private static TMP_FontAsset TitleFont()
        {
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
            if (existing != null) return existing;

            TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(Load<Font>(TitleTtfPath), 90, 9,
                GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            if (created == null) throw new InvalidOperationException("No se pudo crear la fuente del título.");
            AssetDatabase.CreateAsset(created, TitleFontPath);
            // La textura y el material tienen que guardarse dentro del asset de la fuente.
            created.atlasTexture.name = "LilitaOne Atlas";
            created.material.name = "LilitaOne Material";
            AssetDatabase.AddObjectToAsset(created.atlasTexture, created);
            AssetDatabase.AddObjectToAsset(created.material, created);

            var characters = new StringBuilder("áéíóúüñÁÉÍÓÚÜÑ¿¡«»");
            for (char c = ' '; c <= '~'; c++) characters.Append(c);
            if (!created.TryAddCharacters(characters.ToString(), out string missing))
            {
                AssetDatabase.DeleteAsset(TitleFontPath);
                throw new InvalidOperationException("A la fuente del título le faltan: " + missing);
            }
            created.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(created.atlasTexture);
            EditorUtility.SetDirty(created.material);
            EditorUtility.SetDirty(created);
            AssetDatabase.SaveAssets();
            return created;
        }

        private static Material TitleMaterial(TMP_FontAsset font, UIStyleSO style)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(TitleMaterialPath);
            if (material == null)
            {
                material = new Material(font.material);
                AssetDatabase.CreateAsset(material, TitleMaterialPath);
            }
            else
            {
                material.shader = font.material.shader;
                material.CopyPropertiesFromMaterial(font.material);
            }
            if (!material.HasProperty("_OutlineWidth") || !material.HasProperty("_UnderlayColor"))
                throw new InvalidOperationException("El shader de la fuente no admite contorno y sombra.");

            // El contorno invade la letra: se engorda para compensar.
            material.SetFloat("_FaceDilate", 0.18f);
            material.SetColor("_OutlineColor", style.TitleOutline);
            material.SetFloat("_OutlineWidth", 0.22f);
            material.EnableKeyword("OUTLINE_ON");
            material.SetColor("_UnderlayColor", style.TitleShadow);
            material.SetFloat("_UnderlayOffsetX", 0.5f);
            material.SetFloat("_UnderlayOffsetY", -0.6f);
            material.SetFloat("_UnderlayDilate", 0.35f);
            material.SetFloat("_UnderlaySoftness", 0.2f);
            material.EnableKeyword("UNDERLAY_ON");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Dirty(rect);
        }

        private static void Dirty(Object target)
        {
            EditorUtility.SetDirty(target);
            Shared.Record(target);
        }

        private static GameObject Require(Scene scene, string name)
        {
            GameObject found = Shared.FindObject(scene, name);
            if (found == null) throw new InvalidOperationException("MainMenu no tiene " + name);
            return found;
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("No se encontró " + path);
            return asset;
        }
    }
}
