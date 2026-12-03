using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;
using Ui = CruzaYAprende.EditorTools.Tarea16Setup;

namespace CruzaYAprende.EditorTools
{
    // Arma la pantalla «Fin del recorrido» en Game. Va después del menú 20.
    // La pantalla anterior queda desactivada, no borrada: los menús 3, 7 y 17 parten de ella.
    public static class Tarea26Setup
    {
        private const string PanelName = "RunSummaryPanel";
        private const string CardName = "RunSummaryCard";
        // Una por norma distinta del modo con más normas (Peatón).
        private const int CardCount = 5;
        private const float CardWidth = 1640f;
        private const float CardHeight = 1000f;
        private const float RuleWidth = 508f;
        private const float RuleHeight = 536f;

        private static readonly Color Gold = new Color(1f, 0.82f, 0.2f);
        private static readonly Color Inset = new Color(1f, 1f, 1f, 0.07f);

        // Valores iniciales de la tabla es-MX; si la clave ya tiene texto, no se pisa.
        private static readonly string[,] Texts =
        {
            { "result.runTitle", "Fin del recorrido" },
            { "result.stat.score", "Puntaje (filas avanzadas)\n<size=150%><b>{0}</b></size>" },
            { "result.stat.record", "Récord\n<size=150%><b>{0}</b></size>" },
            { "result.stat.infractions", "Infracciones\n<size=150%><b>{0}</b></size>" },
            { "result.stat.crashes", "Choques\n<size=150%><b>{0}</b></size>" },
            { "result.card.times", "Veces: {0}" },
            { "result.card.entry", "Fila {0}: {1}" },
            { "result.card.correct", "Lo correcto" },
            { "result.review", "Norma a repasar: {0}" },
            {
                "result.clean",
                "¡Felicidades! No cometiste ninguna infracción.\n<size=70%>Los choques no cuentan como infracción.</size>"
            },
            { "result.brochure", "Ver folleto" },
            { "result.event.r01.pedestrian", "Entraste a la calle con el semáforo peatonal en rojo." },
            { "result.event.r01.driver", "Entraste al cruce con el semáforo en rojo." },
            { "result.event.r02", "Pisaste la calle fuera de la cebra." },
            { "result.event.r04", "Entraste al cruce sin completar el alto." },
            { "result.event.r06", "Entraste a las vías cuando la barrera estaba bajando o abajo." },
            { "result.event.r07", "Entraste a la avenida sin usar el puente peatonal." },
            { "result.event.r08.green", "Aunque tenías verde, entraste mientras se acercaba un vehículo de emergencia." },
            { "result.event.r08.red", "Entraste con el semáforo en rojo mientras se acercaba un vehículo de emergencia." }
        };

        [MenuItem("Tools/CruzaYAprende/21. Armar tarea 26")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 26.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            for (int i = 0; i < Texts.GetLength(0); i++) Tarea12Setup.AddText(Texts[i, 0], Texts[i, 1]);

            // La escena se abre antes de cargar assets: abrirla puede descargar los que no estén en uso.
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            Build(game);
            EditorSceneManager.MarkSceneDirty(game);
            if (!EditorSceneManager.SaveScene(game))
                throw new InvalidOperationException("No se pudo guardar " + game.path);
            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 26 armada: pantalla «Fin del recorrido» en Game.");
        }

        private static void Build(Scene scene)
        {
            Ui.Look look = Ui.LoadLook();
            ResultPanel result = Shared.Find<ResultPanel>(scene);
            GameSession session = Shared.Find<GameSession>(scene);
            var oldRoot = Shared.Get<GameObject>(result, "_root");
            Transform oldCard = Shared.Child(oldRoot.transform, "ResultCard");
            var texts = Shared.Get<TextCatalogSO>(result, "_texts");
            var textSource = Shared.Child(oldCard, "ResultScore").GetComponent<TMP_Text>();
            var titleSource = Shared.Child(oldCard, "ResultTitle").GetComponent<TMP_Text>();
            var retrySource = Shared.Get<Button>(result, "_retry");
            var menuSource = Shared.Get<Button>(result, "_menu");

            // Repetible: el panel anterior se quita antes de volver a crearlo.
            Transform previous = oldRoot.transform.parent.Find(PanelName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);

            // Se copia el panel para conservar el fondo oscuro, el fundido y la animación.
            GameObject root = Object.Instantiate(oldRoot, oldRoot.transform.parent, false);
            root.name = PanelName;
            root.transform.SetSiblingIndex(oldRoot.transform.GetSiblingIndex() + 1);
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

            RectTransform card = NewRect(root.transform, CardName, typeof(Image));
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(CardWidth, CardHeight);

            TMP_Text title = Object.Instantiate(titleSource, card, false);
            title.name = "RunTitle";
            Shared.SetKey(title.gameObject, "result.runTitle");
            Style(title, titleSource.fontSize, TextAlignmentOptions.Center);
            Stretch(title.rectTransform, 24f, 76f, 32f);

            TMP_Text record = Label(textSource, card, "RunNewRecord", 32f, TextAlignmentOptions.Center);
            record.color = Gold;
            record.fontStyle = FontStyles.Bold;
            Stretch(record.rectTransform, 102f, 44f, 32f);
            record.gameObject.SetActive(false);

            RectTransform stats = Row(card, "RunStats", 154f, 100f, true);
            TMP_Text score = Stat(look, textSource, stats, "StatScore");
            TMP_Text best = Stat(look, textSource, stats, "StatRecord");
            TMP_Text infractionTotal = Stat(look, textSource, stats, "StatInfractions");
            TMP_Text crashes = Stat(look, textSource, stats, "StatCrashes");

            RectTransform rules = Row(card, "RunRules", 272f, RuleHeight, false);
            var cards = new RuleResultCard[CardCount];
            for (int i = 0; i < cards.Length; i++)
                cards[i] = BuildRuleCard(look, textSource, titleSource, rules, "RuleCard" + (i + 1));

            TMP_Text clean = Label(textSource, card, "RunClean", 48f, TextAlignmentOptions.Center);
            clean.color = Gold;
            Stretch(clean.rectTransform, 272f, RuleHeight, 120f);
            clean.gameObject.SetActive(false);

            TMP_Text review = Label(textSource, card, "RunReview", 36f, TextAlignmentOptions.Center);
            review.color = Gold;
            review.fontStyle = FontStyles.Bold;
            Stretch(review.rectTransform, 822f, 52f, 32f);

            RectTransform buttons = NewRect(card, "RunButtons", typeof(HorizontalLayoutGroup));
            Stretch(buttons, 892f, 76f, 32f);
            var layout = buttons.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 48f;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            Button retry = Copy(retrySource, buttons, "RunRetryButton");
            Button brochure = Copy(menuSource, buttons, "RunBrochureButton");
            Shared.SetKey(brochure.GetComponentInChildren<LocalizeStringEvent>(true).gameObject, "result.brochure");
            // El folleto llega en la tarea 27; hasta entonces el botón no se muestra.
            brochure.gameObject.SetActive(false);
            Button menu = Copy(menuSource, buttons, "RunMenuButton");

            RectTransform shadow = Ui.StylePanel(card, look, true);
            PopupAnimator animator = root.GetComponent<PopupAnimator>();
            if (animator == null) throw new InvalidOperationException("Ejecuta antes el menú 12 (tarea 16)");
            SetArray(animator, "_targets", shadow, card);
            root.SetActive(false);

            RunSummaryScreen screen = result.GetComponent<RunSummaryScreen>();
            if (screen == null) screen = result.gameObject.AddComponent<RunSummaryScreen>();
            Shared.Set(screen, "_session", session);
            Shared.Set(screen, "_events", Shared.Find<EventBus>(scene));
            Shared.Set(screen, "_infractions", Shared.Find<InfractionSystem>(scene));
            Shared.Set(screen, "_texts", texts);
            Shared.Set(screen, "_eventSystem", Shared.Find<UnityEngine.EventSystems.EventSystem>(scene));
            Shared.Set(screen, "_root", root);
            Shared.Set(screen, "_score", score);
            Shared.Set(screen, "_record", best);
            Shared.Set(screen, "_recordBox", best.transform.parent.gameObject);
            Shared.Set(screen, "_infractionTotal", infractionTotal);
            Shared.Set(screen, "_crashes", crashes);
            Shared.Set(screen, "_clean", clean);
            Shared.Set(screen, "_review", review);
            Shared.Set(screen, "_retry", retry);
            Shared.Set(screen, "_menu", menu);
            SetArray(screen, "_cards", cards);

            RecordNotice notice = result.GetComponent<RecordNotice>();
            if (notice == null) throw new InvalidOperationException("Ejecuta antes el menú 17 (tarea 21)");
            Shared.Set(notice, "_label", record);

            // La pantalla anterior deja de actuar; la nueva la sustituye.
            Disable(result);
            InfractionSummary summary = result.GetComponent<InfractionSummary>();
            if (summary != null) Disable(summary);
            oldRoot.SetActive(false);
            Shared.Record(oldRoot);
        }

        private static void Disable(Behaviour component)
        {
            component.enabled = false;
            EditorUtility.SetDirty(component);
            Shared.Record(component);
        }

        private static RuleResultCard BuildRuleCard(Ui.Look look, TMP_Text textSource, TMP_Text titleSource,
            RectTransform parent, string name)
        {
            RectTransform rect = NewRect(parent, name, typeof(Image), typeof(LayoutElement), typeof(RuleResultCard));
            Sliced(rect.GetComponent<Image>(), look.Panel, Inset);
            // Con muchas tarjetas se encogen por igual; con pocas no se estiran.
            var element = rect.GetComponent<LayoutElement>();
            element.minWidth = 0f;
            element.preferredWidth = RuleWidth;
            element.flexibleWidth = 0f;

            RectTransform frame = NewRect(rect, "Frame", typeof(Image));
            frame.anchorMin = Vector2.zero;
            frame.anchorMax = Vector2.one;
            frame.offsetMin = frame.offsetMax = Vector2.zero;
            var frameImage = frame.GetComponent<Image>();
            Sliced(frameImage, look.Border, Color.white);

            RectTransform band = NewRect(rect, "Band", typeof(Image));
            Stretch(band, 10f, 12f, 24f);
            var bandImage = band.GetComponent<Image>();
            Sliced(bandImage, look.Panel, Color.white);
            bandImage.pixelsPerUnitMultiplier = 5f;

            RectTransform icon = NewRect(rect, "Icon", typeof(Image));
            icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0f, 1f);
            icon.anchoredPosition = new Vector2(20f, -36f);
            icon.sizeDelta = new Vector2(96f, 96f);
            var iconImage = icon.GetComponent<Image>();
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;

            TMP_Text ruleName = Label(textSource, rect, "RuleName", 32f, TextAlignmentOptions.Left);
            ruleName.fontStyle = FontStyles.Bold;
            Stretch(ruleName.rectTransform, 36f, 96f, 20f);
            ruleName.rectTransform.offsetMin = new Vector2(130f, ruleName.rectTransform.offsetMin.y);

            TMP_Text times = Label(textSource, rect, "Times", 28f, TextAlignmentOptions.Center);
            times.fontStyle = FontStyles.Bold;
            Stretch(times.rectTransform, 142f, 36f, 20f);

            TMP_Text happened = Label(textSource, rect, "Happened", 26f, TextAlignmentOptions.TopLeft);
            Stretch(happened.rectTransform, 186f, 160f, 22f);

            TMP_Text heading = Object.Instantiate(titleSource, rect, false);
            heading.name = "CorrectTitle";
            Shared.SetKey(heading.gameObject, "result.card.correct");
            Style(heading, 28f, TextAlignmentOptions.Left);
            heading.color = Gold;
            Stretch(heading.rectTransform, 356f, 36f, 22f);

            TMP_Text correct = Label(textSource, rect, "Correct", 26f, TextAlignmentOptions.TopLeft);
            Stretch(correct.rectTransform, 396f, RuleHeight - 412f, 22f);

            var view = rect.GetComponent<RuleResultCard>();
            SetArray(view, "_accents", bandImage, frameImage);
            Shared.Set(view, "_icon", iconImage);
            Shared.Set(view, "_name", ruleName);
            Shared.Set(view, "_times", times);
            Shared.Set(view, "_happened", happened);
            Shared.Set(view, "_correct", correct);
            rect.gameObject.SetActive(false);
            return view;
        }

        private static TMP_Text Stat(Ui.Look look, TMP_Text source, RectTransform parent, string name)
        {
            RectTransform box = NewRect(parent, name, typeof(Image));
            Sliced(box.GetComponent<Image>(), look.Panel, Inset);
            TMP_Text label = Label(source, box, "Value", 28f, TextAlignmentOptions.Center);
            RectTransform rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(12f, 6f);
            rect.offsetMax = new Vector2(-12f, -6f);
            return label;
        }

        // Fila centrada. Con expand las cajas se reparten el ancho aunque se oculte alguna.
        private static RectTransform Row(RectTransform card, string name, float top, float height, bool expand)
        {
            RectTransform rect = NewRect(card, name, typeof(HorizontalLayoutGroup));
            Stretch(rect, top, height, 38f);
            var layout = rect.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 20f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = expand;
            layout.childForceExpandHeight = true;
            return rect;
        }

        private static TMP_Text Label(TMP_Text source, Transform parent, string name, float size,
            TextAlignmentOptions alignment)
        {
            TMP_Text label = Object.Instantiate(source, parent, false);
            label.name = name;
            var localize = label.GetComponent<LocalizeStringEvent>();
            if (localize != null) Object.DestroyImmediate(localize);
            label.gameObject.SetActive(true);
            label.text = string.Empty;
            Style(label, size, alignment);
            return label;
        }

        private static void Style(TMP_Text label, float size, TextAlignmentOptions alignment)
        {
            label.richText = true;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.alignment = alignment;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = size * 0.6f;
            label.raycastTarget = false;
            EditorUtility.SetDirty(label);
        }

        private static Button Copy(Button source, Transform parent, string name)
        {
            Button button = Object.Instantiate(source, parent, false);
            button.name = name;
            button.gameObject.SetActive(true);
            button.interactable = true;
            return button;
        }

        private static RectTransform NewRect(Transform parent, string name, params Type[] components)
        {
            var created = new GameObject(name, typeof(RectTransform));
            created.layer = parent.gameObject.layer;
            created.transform.SetParent(parent, false);
            foreach (Type type in components) created.AddComponent(type);
            return (RectTransform)created.transform;
        }

        // Ancho completo menos un margen lateral; top es la distancia desde el borde superior.
        private static void Stretch(RectTransform rect, float top, float height, float side)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(side, -top - height);
            rect.offsetMax = new Vector2(-side, -top);
            EditorUtility.SetDirty(rect);
        }

        private static void Sliced(Image image, Sprite sprite, Color color)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
        }

        private static void SetArray(Object target, string field, params Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null) throw new InvalidOperationException(target.GetType().Name + " sin campo " + field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Shared.Record(target);
        }
    }
}
