using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace CruzaYAprende
{
    // Pantalla «Fin del recorrido»: cifras de la partida y una tarjeta por cada norma violada.
    public sealed class RunSummaryScreen : MonoBehaviour
    {
        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private InfractionSystem _infractions;
        [SerializeField] private TextCatalogSO _texts;
        [SerializeField] private UnityEngine.EventSystems.EventSystem _eventSystem;
        [SerializeField] private GameObject _root;

        [Header("Cifras")]
        [SerializeField] private TMPro.TMP_Text _score;
        [SerializeField] private TMPro.TMP_Text _record;
        [SerializeField] private GameObject _recordBox;
        [SerializeField] private TMPro.TMP_Text _infractionTotal;
        [SerializeField] private TMPro.TMP_Text _crashes;

        [Header("Repaso")]
        [Tooltip("Una por cada norma distinta que se pueda violar en un modo.")]
        [SerializeField] private RuleResultCard[] _cards;
        [SerializeField] private TMPro.TMP_Text _clean;
        [SerializeField] private TMPro.TMP_Text _review;

        [Header("Botones")]
        [SerializeField] private Button _retry;
        [SerializeField] private Button _menu;
        [Tooltip("Los asigna el menú de la tarea 27.")]
        [SerializeField] private Button _openBrochure;
        [SerializeField] private BrochureScreen _brochure;

        private readonly List<TrafficRuleSO> _rules = new List<TrafficRuleSO>(5);
        private readonly StringBuilder _builder = new StringBuilder(256);
        private TrafficRuleSO _reviewRule;

        private void OnEnable()
        {
            _events.OnStateChanged += OnStateChanged;
            _retry.onClick.AddListener(_session.RestartRun);
            _menu.onClick.AddListener(_session.ReturnToMenu);
            if (_openBrochure != null) _openBrochure.onClick.AddListener(OpenBrochure);
            Show(_session.State);
        }

        private void OnDisable()
        {
            _events.OnStateChanged -= OnStateChanged;
            _retry.onClick.RemoveListener(_session.RestartRun);
            _menu.onClick.RemoveListener(_session.ReturnToMenu);
            if (_openBrochure != null) _openBrochure.onClick.RemoveListener(OpenBrochure);
        }

        private void OnStateChanged(SessionStateChangedEvent value) => Show(value.State);

        // Abre en la norma a repasar; sin infracciones, en el índice.
        private void OpenBrochure() => _brochure.Open(_reviewRule);

        private void Show(GameSessionState state)
        {
            bool visible = state == GameSessionState.GameOver;
            bool wasVisible = _root.activeSelf;
            _root.SetActive(visible);
            if (visible)
            {
                Refresh();
                _eventSystem.SetSelectedGameObject(_retry.gameObject);
            }
            // Solo toca la selección si este panel cambia, para no pisar al panel de pausa.
            else if (wasVisible) _eventSystem.SetSelectedGameObject(null);
        }

        private void Refresh()
        {
            IReadOnlyList<InfractionRecord> history = _infractions.History;
            _score.text = Format("result.stat.score", _session.Score);
            _infractionTotal.text = Format("result.stat.infractions", history.Count);
            _crashes.text = Format("result.stat.crashes", _session.Crashes);

            // El récord solo existe para el Peatón. El máximo evita depender de quién lo guarda primero.
            bool hasRecord = GameModeSelection.Current != GameModes.Driver;
            _recordBox.SetActive(hasRecord);
            if (hasRecord)
                _record.text = Format("result.stat.record",
                    Mathf.Max(_session.Score, PlayerPrefs.GetInt(RecordNotice.PrefsKey, 0)));

            ShowCards(history);
        }

        private void ShowCards(IReadOnlyList<InfractionRecord> history)
        {
            // Conserva el orden de la primera vez que ocurrió cada infracción.
            _rules.Clear();
            foreach (InfractionRecord record in history)
                if (!_rules.Contains(record.Rule)) _rules.Add(record.Rule);

            TrafficRuleSO review = null;
            int reviewCount = 0;
            for (int i = 0; i < _cards.Length; i++)
            {
                if (i >= _rules.Count)
                {
                    _cards[i].Hide();
                    continue;
                }

                TrafficRuleSO rule = _rules[i];
                int count = 0;
                _builder.Clear();
                foreach (InfractionRecord record in history)
                {
                    if (record.Rule != rule) continue;
                    count++;
                    if (_builder.Length > 0) _builder.Append('\n');
                    _builder.Append(Format("result.card.entry", record.Row, Text(EventKey(record))));
                }
                _cards[i].Show(rule, Format("result.card.times", count), _builder.ToString(),
                    rule.HowToDoIt.GetLocalizedString());

                // En un empate gana la que ocurrió primero.
                if (count <= reviewCount) continue;
                review = rule;
                reviewCount = count;
            }

            _reviewRule = review;
            _clean.gameObject.SetActive(review == null);
            _review.gameObject.SetActive(review != null);
            if (review == null) _clean.text = Text("result.clean");
            else _review.text = Format("result.review", review.DisplayName.GetLocalizedString());
        }

        // Qué pasó en concreto, según la situación guardada al entrar.
        private static string EventKey(in InfractionRecord record)
        {
            switch (record.Rule.Kind)
            {
                case RuleKind.TrafficLight:
                    return GameModeSelection.Current == GameModes.Driver
                        ? "result.event.r01.driver" : "result.event.r01.pedestrian";
                case RuleKind.Crosswalk: return "result.event.r02";
                case RuleKind.StopSign: return "result.event.r04";
                case RuleKind.RailBarrier: return "result.event.r06";
                case RuleKind.PedestrianBridge: return "result.event.r07";
                default:
                    return record.Context.SignalRed ? "result.event.r08.red" : "result.event.r08.green";
            }
        }

        // La pantalla se arma con las tablas ya cargadas por el HUD: la lectura directa basta.
        private string Text(string key) => _texts.GetText(key).GetLocalizedString();

        private string Format(string key, params object[] values) =>
            string.Format(CultureInfo.GetCultureInfo("es-MX"), Text(key), values);
    }
}
