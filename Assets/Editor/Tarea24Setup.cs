using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;
using Ui = CruzaYAprende.EditorTools.Tarea16Setup;

namespace CruzaYAprende.EditorTools
{
    // Título nuevo y HUD limpio: solo vidas e infracciones. Se puede ejecutar de nuevo.
    // Va al final: repetirlo si se repiten los menús 1, 3 o 12, o se regenera Game.
    public static class Tarea24Setup
    {
        private const string GameTitle = "Cruza y Aprende";
        private const string TitleKey = "game.title";
        private const string CounterName = "HUDInfractions";

        // La etiqueta de puntaje se oculta, no se borra: otros menús copian su estilo.
        private static readonly string[] Hidden = { "InfoPanel", "InfoPanelShadow", "HUDScore", "HUDMode" };

        [MenuItem("Tools/CruzaYAprende/19. Armar tarea 24")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 24.");
                return;
            }
            if (!File.Exists(Shared.GameScene))
            {
                Debug.LogError("Ejecuta primero 'Armar tarea 4'.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Tarea12Setup.AddText("hud.infractions", "Infracciones: {0}");
            SetTitle();
            // Nombre de la ventana y del producto en el build.
            PlayerSettings.productName = GameTitle;

            // La escena se abre antes de cargar assets: abrirla puede descargar los que no estén en uso.
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            BuildHud(game);
            EditorSceneManager.MarkSceneDirty(game);
            if (!EditorSceneManager.SaveScene(game))
                throw new InvalidOperationException("No se pudo guardar " + game.path);

            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 24 armada: título «" + GameTitle + "» y HUD con vidas e infracciones.");
        }

        // El título ya existe en la tabla: aquí sí se reemplaza su texto.
        private static void SetTitle()
        {
            StringTable table = Tarea12Setup.GetTable(out StringTableCollection collection);
            StringTableEntry entry = table.GetEntry(TitleKey);
            if (entry == null) table.AddEntry(TitleKey, GameTitle);
            else entry.Value = GameTitle;
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
        }

        private static void BuildHud(Scene scene)
        {
            Ui.Look look = Ui.LoadLook();
            HUDController hud = Shared.Find<HUDController>(scene);
            ResultPanel result = Shared.Find<ResultPanel>(scene);
            var texts = Shared.Get<TextCatalogSO>(result, "_texts");
            var score = Shared.Get<TMP_Text>(hud, "_scoreLabel");
            var panel = (RectTransform)score.transform.parent;

            foreach (string name in Hidden)
            {
                GameObject target = Shared.FindObject(scene, name);
                if (target == null) throw new InvalidOperationException("Game sin el objeto " + name);
                target.SetActive(false);
                EditorUtility.SetDirty(target);
                Shared.Record(target);
            }

            // Panel compacto en la misma esquina: corazones arriba y contador debajo.
            panel.sizeDelta = new Vector2(340f, 136f);
            EditorUtility.SetDirty(panel);
            Shared.Record(panel);
            // Se aplica de nuevo para que la sombra tome el tamaño nuevo.
            Ui.StylePanel(panel, look, true);

            var hearts = (RectTransform)Shared.Child(panel, "HUDHearts");
            hearts.anchoredPosition = new Vector2(24f, -18f);
            hearts.sizeDelta = new Vector2(292f, 46f);
            EditorUtility.SetDirty(hearts);

            Transform old = panel.Find(CounterName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            TMP_Text label = Object.Instantiate(score, panel, false);
            label.name = CounterName;
            label.gameObject.SetActive(true);
            label.text = string.Empty;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMax = score.fontSize;
            label.fontSizeMin = score.fontSize * 0.6f;
            RectTransform rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(24f, -76f);
            rect.sizeDelta = new Vector2(292f, 44f);
            // El borde del panel se dibuja encima de todo lo demás.
            Shared.Child(panel, "UIBorder").SetAsLastSibling();

            InfractionCounter counter = hud.GetComponent<InfractionCounter>();
            if (counter == null) counter = hud.gameObject.AddComponent<InfractionCounter>();
            Shared.Set(counter, "_events", Shared.Find<EventBus>(scene));
            Shared.Set(counter, "_infractions", Shared.Find<InfractionSystem>(scene));
            Shared.Set(counter, "_texts", texts);
            Shared.Set(counter, "_label", label);
        }
    }
}
