using System;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;

namespace CruzaYAprende.EditorTools
{
    // Agrega el resumen de infracciones a la pantalla final de Game sin regenerar la escena.
    public static class Tarea9Setup
    {
        private const string CatalogPath = "Assets/Data/Texts/Texts_esMX.asset";
        private const string SummaryName = "ResultSummary";

        // Valores iniciales de la tabla es-MX; si la clave ya tiene texto, no se pisa.
        private static readonly string[,] Texts =
        {
            { "result.summary.title", "Infracciones: {0}" },
            { "result.summary.entry", "{0} × {1}\n<size=80%>{2}</size>" },
            { "result.summary.none", "No se registraron infracciones. Los choques no cuentan como infracción." }
        };

        [MenuItem("Tools/CruzaYAprende/7. Armar tarea 9")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 9.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            AddTexts();
            // La escena se abre antes de cargar assets: abrirla puede descargar los que no estén en uso.
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            BuildSummary(game);
            EditorSceneManager.MarkSceneDirty(game);
            EditorSceneManager.SaveScene(game);
            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 9 armada: resumen de infracciones en la pantalla final de Game.");
        }

        private static void AddTexts()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(Shared.Table);
            if (collection == null) throw new InvalidOperationException("No existe la tabla " + Shared.Table);
            StringTable table = collection.GetTable("es-MX") as StringTable;
            if (table == null) throw new InvalidOperationException("No existe la tabla es-MX de " + Shared.Table);

            var catalog = AssetDatabase.LoadAssetAtPath<TextCatalogSO>(CatalogPath);
            if (catalog == null) throw new InvalidOperationException("No se encontró " + CatalogPath);
            var serialized = new SerializedObject(catalog);
            SerializedProperty entries = serialized.FindProperty("_entries");

            for (int i = 0; i < Texts.GetLength(0); i++)
            {
                string key = Texts[i, 0];
                if (table.GetEntry(key) == null) table.AddEntry(key, Texts[i, 1]);
                if (HasEntry(entries, key)) continue;

                entries.arraySize++;
                SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
                entry.FindPropertyRelative("_key").stringValue = key;
                entry.FindPropertyRelative("_text.m_TableReference.m_TableCollectionName").stringValue = Shared.Table;
                entry.FindPropertyRelative("_text.m_TableEntryReference.m_KeyId").longValue = 0;
                entry.FindPropertyRelative("_text.m_TableEntryReference.m_Key").stringValue = key;
            }

            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
        }

        private static bool HasEntry(SerializedProperty entries, string key)
        {
            for (int i = 0; i < entries.arraySize; i++)
                if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("_key").stringValue == key) return true;
            return false;
        }

        private static void BuildSummary(Scene scene)
        {
            ResultPanel result = Shared.Find<ResultPanel>(scene);
            GameSession session = Shared.Find<GameSession>(scene);
            EventBus events = Shared.Find<EventBus>(scene);
            InfractionSystem infractions = Shared.Find<InfractionSystem>(scene);

            var root = Shared.Get<GameObject>(result, "_root");
            var card = (RectTransform)Shared.Child(root.transform, "ResultCard");
            card.sizeDelta = new Vector2(card.sizeDelta.x, 780f);
            // La tarjeta viene de un prefab: sin esto el cambio no se guarda en la escena.
            PrefabUtility.RecordPrefabInstancePropertyModifications(card);

            // Repetible: el texto anterior se quita antes de volver a crearlo.
            Transform old = card.Find(SummaryName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var score = Shared.Get<TMP_Text>(result, "_scoreLabel");
            TMP_Text summary = Object.Instantiate(score, card, false);
            summary.name = SummaryName;
            summary.text = string.Empty;
            summary.richText = true;
            summary.textWrappingMode = TextWrappingModes.Normal;
            summary.alignment = TextAlignmentOptions.TopLeft;
            summary.enableAutoSizing = true;
            summary.fontSizeMax = score.fontSize * 0.85f;
            summary.fontSizeMin = score.fontSize * 0.5f;
            RectTransform rect = summary.rectTransform;
            rect.sizeDelta = new Vector2(card.sizeDelta.x - 48f, 380f);
            rect.anchoredPosition = new Vector2(24f, -196f);

            var retry = Shared.Get<Button>(result, "_retry");
            var menu = Shared.Get<Button>(result, "_menu");
            Shared.Move(retry.gameObject, new Vector2(242f, -596f));
            Shared.Move(menu.gameObject, new Vector2(242f, -684f));

            InfractionSummary component = result.GetComponent<InfractionSummary>();
            if (component == null) component = result.gameObject.AddComponent<InfractionSummary>();
            Shared.Set(component, "_session", session);
            Shared.Set(component, "_events", events);
            Shared.Set(component, "_infractions", infractions);
            Shared.Set(component, "_texts", Shared.Get<TextCatalogSO>(result, "_texts"));
            Shared.Set(component, "_label", summary);
        }
    }
}
