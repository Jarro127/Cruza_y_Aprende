using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;

namespace CruzaYAprende.EditorTools
{
    // Genera los sprites de la interfaz y los aplica a Game y MainMenu. Se puede ejecutar de nuevo.
    public static class Tarea16Setup
    {
        private const string SpriteFolder = "Assets/Art/UI";
        private const string DataFolder = "Assets/Data/UI";
        private const string StylePath = DataFolder + "/UIStyle_Default.asset";
        private const string MenuScene = "Assets/Scenes/MainMenu.unity";
        private const string SessionPath = "Assets/Data/Session/Session_Default.asset";
        private const string RulesFolder = "Assets/Data/Rules";

        private const int ShadowMargin = 24;
        private const float FocusMargin = 6f;

        internal sealed class Look
        {
            public UIStyleSO Style;
            public Sprite Panel, Shadow, Border, Button, HeartFull, HeartEmpty;
        }

        [MenuItem("Tools/CruzaYAprende/12. Armar tarea 16")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 16.");
                return;
            }
            if (!File.Exists(Shared.GameScene) || !File.Exists(MenuScene))
            {
                Debug.LogError("Ejecuta primero 'Armar tarea 4'.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            CreateSprites();
            CreateStyle();

            // Cada escena se abre antes de cargar assets: abrirla puede descargar los que no estén en uso.
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            SetRuleColors();
            StyleGame(game, LoadLook());
            Save(game);

            Scene menu = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            StyleButtons(menu, LoadLook());
            Save(menu);

            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 16 armada: sprites, paneles, botones, corazones y popups en Game y MainMenu.");
        }

        private static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("No se pudo guardar " + scene.path);
        }

        // ---------- Sprites procedurales (blancos, para teñirlos desde el estilo) ----------

        private static void CreateSprites()
        {
            Directory.CreateDirectory(SpriteFolder);

            CreateSprite("UI_Panel", 96, 32, (x, y) => White(Coverage(RoundedBox(x, y, 96, 0f, 28f))));

            CreateSprite("UI_Border", 96, 32, (x, y) =>
            {
                float distance = RoundedBox(x, y, 96, 0f, 28f);
                return White(Coverage(distance) - Coverage(distance + 3f));
            });

            CreateSprite("UI_Shadow", 128, 56, (x, y) =>
            {
                float distance = RoundedBox(x, y, 128, ShadowMargin, 28f);
                float alpha = Mathf.Clamp01(1f - (distance + 6f) / (ShadowMargin + 6f));
                return White(alpha * alpha);
            });

            // La franja inferior más oscura da volumen; el tinte del botón la conserva.
            CreateSprite("UI_Button", 96, 32, (x, y) =>
            {
                float face = Coverage(RoundedBox(x, y - 3.5f, 96, 96 - 7, 0f, 24f));
                float shade = Mathf.Lerp(0.68f, 1f, face);
                return new Color(shade, shade, shade, Coverage(RoundedBox(x, y, 96, 0f, 24f)));
            });

            CreateSprite("UI_HeartFull", 64, 0, (x, y) => White(Supersample(x, y, (px, py) => InHeart(px, py, 1f))));
            CreateSprite("UI_HeartEmpty", 64, 0, (x, y) => White(Supersample(x, y,
                (px, py) => InHeart(px, py, 1f) && !InHeart(px, py, 0.74f))));
        }

        private static Color White(float alpha) => new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));

        private static float Coverage(float distance) => Mathf.Clamp01(0.5f - distance);

        // Distancia con signo a un rectángulo redondeado centrado en una textura cuadrada.
        private static float RoundedBox(float x, float y, int size, float inset, float radius)
        {
            float half = size * 0.5f - inset;
            return Box(x - size * 0.5f, y - size * 0.5f, half, half, radius);
        }

        // Igual, con alto propio: la cara del botón es más baja que la textura.
        private static float RoundedBox(float x, float y, int width, int height, float inset, float radius)
        {
            return Box(x - width * 0.5f, y - width * 0.5f, width * 0.5f - inset, height * 0.5f - inset, radius);
        }

        private static float Box(float x, float y, float halfWidth, float halfHeight, float radius)
        {
            float qx = Mathf.Abs(x) - halfWidth + radius;
            float qy = Mathf.Abs(y) - halfHeight + radius;
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        private static float Supersample(float x, float y, Func<float, float, bool> inside)
        {
            int hits = 0;
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                    if (inside(x - 0.375f + i * 0.25f, y - 0.375f + j * 0.25f)) hits++;
            return hits / 16f;
        }

        // Curva del corazón: (x² + y² − 1)³ − x²y³ ≤ 0.
        private static bool InHeart(float px, float py, float scale)
        {
            float x = (px / 64f - 0.5f) * 2.5f / scale;
            float y = ((py / 64f - 0.5f) * 2.5f + 0.12f - 0.12f * (1f - scale)) / scale;
            float a = x * x + y * y - 1f;
            return a * a * a - x * x * y * y * y <= 0f;
        }

        // El color se pide en el centro de cada píxel; la fila 0 es la de abajo.
        private static void CreateSprite(string name, int size, int border, Func<float, float, Color> pixel)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = pixel(x + 0.5f, y + 0.5f);
            texture.SetPixels(pixels);
            string path = SpritePath(name);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = new Vector4(border, border, border, border);
            settings.spritePixelsPerUnit = 100f;
            settings.alphaIsTransparency = true;
            settings.mipmapEnabled = false;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.filterMode = FilterMode.Bilinear;
            importer.SetTextureSettings(settings);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static string SpritePath(string name) => SpriteFolder + "/" + name + ".png";

        // ---------- Datos ----------

        private static void CreateStyle()
        {
            if (AssetDatabase.LoadAssetAtPath<UIStyleSO>(StylePath) != null) return;
            if (!AssetDatabase.IsValidFolder(DataFolder)) AssetDatabase.CreateFolder("Assets/Data", "UI");
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<UIStyleSO>(), StylePath);
            AssetDatabase.SaveAssets();
        }

        // Colores iniciales solo para distinguir las reglas; un color ya elegido no se pisa.
        private static void SetRuleColors()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:TrafficRuleSO", new[] { RulesFolder }))
            {
                var rule = AssetDatabase.LoadAssetAtPath<TrafficRuleSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (rule.Color.a > 0f) continue;
                var serialized = new SerializedObject(rule);
                serialized.FindProperty("_color").colorValue = DefaultColor(rule.Kind);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rule);
            }
            AssetDatabase.SaveAssets();
        }

        private static Color DefaultColor(RuleKind kind)
        {
            switch (kind)
            {
                case RuleKind.TrafficLight: return new Color(0.92f, 0.24f, 0.24f);
                case RuleKind.Crosswalk: return new Color(0.2f, 0.55f, 0.95f);
                case RuleKind.RailBarrier: return new Color(0.97f, 0.57f, 0.12f);
                case RuleKind.EmergencyYield: return new Color(0.05f, 0.62f, 0.6f);
                case RuleKind.PedestrianBridge: return new Color(0.64f, 0.39f, 0.9f);
                default: return Color.white;
            }
        }

        internal static Look LoadLook()
        {
            return new Look
            {
                Style = Load<UIStyleSO>(StylePath),
                Panel = Load<Sprite>(SpritePath("UI_Panel")),
                Shadow = Load<Sprite>(SpritePath("UI_Shadow")),
                Border = Load<Sprite>(SpritePath("UI_Border")),
                Button = Load<Sprite>(SpritePath("UI_Button")),
                HeartFull = Load<Sprite>(SpritePath("UI_HeartFull")),
                HeartEmpty = Load<Sprite>(SpritePath("UI_HeartEmpty"))
            };
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("No se encontró " + path);
            return asset;
        }

        // ---------- Escenas ----------

        private static void StyleGame(Scene scene, Look look)
        {
            ResultPanel result = Shared.Find<ResultPanel>(scene);
            PauseController pause = Shared.Find<PauseController>(scene);
            InfractionPopup popup = Shared.Find<InfractionPopup>(scene);
            HUDController hud = Shared.Find<HUDController>(scene);
            ZoneNotice notice = Shared.Find<ZoneNotice>(scene);

            StylePopup(Shared.Get<GameObject>(result, "_root"), look);
            StylePopup(Shared.Get<GameObject>(pause, "_root"), look);
            GameObject infraction = Shared.Get<GameObject>(popup, "_root");
            RectTransform infractionCard = StylePopup(infraction, look);
            AddRuleAccents(popup, infractionCard, look);

            var hudRoot = (RectTransform)Shared.Get<TMPro.TMP_Text>(hud, "_scoreLabel").transform.parent;
            StylePanel(hudRoot, look, true);

            GameObject info = Shared.FindObject(scene, "InfoPanel");
            if (info != null && info.GetComponent<Image>() != null)
                StylePanel((RectTransform)info.transform, look, true);

            // El aviso se activa y desactiva solo: una sombra hermana quedaría suelta.
            StylePanel((RectTransform)Shared.Get<GameObject>(notice, "_root").transform, look, false);

            AddHearts(scene, hud, hudRoot, look);
            StyleButtons(scene, look);
        }

        private static RectTransform StylePopup(GameObject root, Look look)
        {
            var card = (RectTransform)Shared.Child(root.transform, "ResultCard");
            RectTransform shadow = StylePanel(card, look, true);

            PopupAnimator animator = root.GetComponent<PopupAnimator>();
            if (animator == null) animator = root.AddComponent<PopupAnimator>();
            var serialized = new SerializedObject(animator);
            serialized.FindProperty("_style").objectReferenceValue = look.Style;
            SetArray(serialized.FindProperty("_targets"), shadow, card);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Shared.Record(animator);
            return card;
        }

        // Devuelve la sombra, o null si el panel no la lleva.
        internal static RectTransform StylePanel(RectTransform panel, Look look, bool withShadow)
        {
            var image = panel.GetComponent<Image>();
            if (image == null) throw new InvalidOperationException(panel.name + " sin Image");
            SetSliced(image, look.Panel, look.Style.Panel);

            Image border = Layer(panel, "UIBorder", look.Border, look.Style.Border);
            Stretch(border.rectTransform, 0f);
            border.rectTransform.SetAsLastSibling();

            if (!withShadow) return null;
            // La sombra es hermana y va justo detrás: un hijo se dibujaría encima del panel.
            Image shadow = Layer((RectTransform)panel.parent, panel.name + "Shadow", look.Shadow, look.Style.Shadow);
            RectTransform rect = shadow.rectTransform;
            rect.anchorMin = panel.anchorMin;
            rect.anchorMax = panel.anchorMax;
            rect.pivot = panel.pivot;
            var margin = new Vector2(ShadowMargin, ShadowMargin);
            rect.offsetMin = panel.offsetMin - margin + look.Style.ShadowOffset;
            rect.offsetMax = panel.offsetMax + margin + look.Style.ShadowOffset;
            int index = panel.GetSiblingIndex();
            if (rect.GetSiblingIndex() < index) index--;
            rect.SetSiblingIndex(index);
            return rect;
        }

        private static void AddRuleAccents(InfractionPopup popup, RectTransform card, Look look)
        {
            Image band = Layer(card, "RuleBand", look.Panel, Color.white);
            // Con los bordes reducidos, la franja delgada conserva las puntas redondas.
            band.pixelsPerUnitMultiplier = 5f;
            RectTransform rect = band.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(-64f, 14f);
            rect.anchoredPosition = new Vector2(0f, -8f);

            // Copia del borde propia, para teñirla sin cambiar el estilo de los demás paneles.
            Image frame = Layer(card, "RuleFrame", look.Border, Color.white);
            Stretch(frame.rectTransform, 0f);

            var serialized = new SerializedObject(popup);
            SetArray(serialized.FindProperty("_accents"), band, frame);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Shared.Record(popup);
        }

        private static void AddHearts(Scene scene, HUDController hud, RectTransform hudRoot, Look look)
        {
            // Los corazones sustituyen a la etiqueta de texto de la tarea 4.
            Transform label = hudRoot.Find("HUDLives");
            Shared.Set(hud, "_livesLabel", null);
            if (label != null) Object.DestroyImmediate(label.gameObject);

            RectTransform container = Rect(hudRoot, "HUDHearts");
            container.anchorMin = container.anchorMax = container.pivot = new Vector2(0f, 1f);
            container.anchoredPosition = new Vector2(24f, -64f);
            container.sizeDelta = new Vector2(372f, 46f);

            LivesHearts hearts = hud.GetComponent<LivesHearts>();
            if (hearts == null) hearts = hud.gameObject.AddComponent<LivesHearts>();
            Shared.Set(hearts, "_session", Shared.Find<GameSession>(scene));
            Shared.Set(hearts, "_events", Shared.Find<EventBus>(scene));
            Shared.Set(hearts, "_config", Load<SessionConfigSO>(SessionPath));
            Shared.Set(hearts, "_style", look.Style);
            Shared.Set(hearts, "_container", container);
            Shared.Set(hearts, "_full", look.HeartFull);
            Shared.Set(hearts, "_empty", look.HeartEmpty);
        }

        private static void StyleButtons(Scene scene, Look look)
        {
            var buttons = new List<Button>();
            foreach (GameObject root in scene.GetRootGameObjects())
                buttons.AddRange(root.GetComponentsInChildren<Button>(true));
            if (buttons.Count == 0) throw new InvalidOperationException(scene.name + " no tiene botones");
            foreach (Button button in buttons) StyleButton(button, look);
        }

        private static void StyleButton(Button button, Look look)
        {
            var image = button.GetComponent<Image>();
            if (image == null) return;
            UIStyleSO style = look.Style;
            // El color visible sale solo del bloque de estados; la imagen queda en blanco.
            SetSliced(image, look.Button, Color.white);

            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = style.ButtonNormal;
            colors.highlightedColor = style.ButtonHighlighted;
            colors.selectedColor = style.ButtonHighlighted;
            colors.pressedColor = style.ButtonPressed;
            colors.disabledColor = style.ButtonDisabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            Shared.Record(button);

            // Pivote central para que el rebote crezca desde el medio, sin mover el botón.
            var rect = (RectTransform)button.transform;
            var center = new Vector2(0.5f, 0.5f);
            Vector2 shift = Vector2.Scale(center - rect.pivot, rect.sizeDelta);
            Vector2 position = rect.anchoredPosition + shift;
            rect.pivot = center;
            rect.anchoredPosition = position;
            Shared.Record(rect);

            Image focus = Layer(rect, "UIFocus", look.Border, style.FocusRing);
            focus.pixelsPerUnitMultiplier = 1f;
            Stretch(focus.rectTransform, FocusMargin);
            focus.gameObject.SetActive(false);

            UIButtonFeedback feedback = button.GetComponent<UIButtonFeedback>();
            if (feedback == null) feedback = button.gameObject.AddComponent<UIButtonFeedback>();
            Shared.Set(feedback, "_style", style);
            Shared.Set(feedback, "_focus", focus.gameObject);
        }

        private static void SetSliced(Image image, Sprite sprite, Color color)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            EditorUtility.SetDirty(image);
            Shared.Record(image);
        }

        // Reutiliza el hijo si ya existe: así el menú se puede repetir.
        private static RectTransform Rect(RectTransform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return (RectTransform)existing;
            var created = new GameObject(name, typeof(RectTransform));
            created.layer = parent.gameObject.layer;
            created.transform.SetParent(parent, false);
            return (RectTransform)created.transform;
        }

        internal static Image Layer(RectTransform parent, string name, Sprite sprite, Color color)
        {
            RectTransform rect = Rect(parent, name);
            Image image = rect.GetComponent<Image>();
            if (image == null) image = rect.gameObject.AddComponent<Image>();
            SetSliced(image, sprite, color);
            image.raycastTarget = false;
            return image;
        }

        private static void Stretch(RectTransform rect, float margin)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(-margin, -margin);
            rect.offsetMax = new Vector2(margin, margin);
        }

        private static void SetArray(SerializedProperty array, params Object[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
