using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace CruzaYAprende
{
    // Repaso anterior a la tarea 26; el menú 21 lo desactiva. Se conserva para el menú 7.
    public sealed class InfractionSummary : MonoBehaviour
    {
        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private InfractionSystem _infractions;
        [SerializeField] private TextCatalogSO _texts;
        [SerializeField] private TMPro.TMP_Text _label;

        private readonly List<TrafficRuleSO> _rules = new List<TrafficRuleSO>(4);
        private readonly List<int> _counts = new List<int>(4);
        private readonly StringBuilder _builder = new StringBuilder(512);

        private void OnEnable()
        {
            _events.OnStateChanged += OnStateChanged;
            if (_session.State == GameSessionState.GameOver) Refresh();
        }

        private void OnDisable() => _events.OnStateChanged -= OnStateChanged;

        private void OnStateChanged(SessionStateChangedEvent value)
        {
            if (value.State == GameSessionState.GameOver) Refresh();
        }

        private void Refresh()
        {
            Group();
            if (_rules.Count == 0)
            {
                _label.text = Text("result.summary.none");
                return;
            }

            CultureInfo culture = CultureInfo.GetCultureInfo("es-MX");
            _builder.Clear();
            _builder.AppendFormat(culture, Text("result.summary.title"), _infractions.History.Count);
            string entry = Text("result.summary.entry");
            for (int i = 0; i < _rules.Count; i++)
            {
                _builder.Append('\n');
                _builder.AppendFormat(culture, entry, _rules[i].DisplayName.GetLocalizedString(),
                    _counts[i], _rules[i].Message.GetLocalizedString());
            }
            _label.text = _builder.ToString();
        }

        // Conserva el orden de la primera vez que ocurrió cada infracción.
        private void Group()
        {
            _rules.Clear();
            _counts.Clear();
            foreach (InfractionRecord record in _infractions.History)
            {
                TrafficRuleSO rule = record.Rule;
                int index = _rules.IndexOf(rule);
                if (index >= 0) _counts[index]++;
                else
                {
                    _rules.Add(rule);
                    _counts.Add(1);
                }
            }
        }

        // Para la pantalla final las tablas ya están cargadas por el HUD: la lectura directa basta.
        private string Text(string key) => _texts.GetText(key).GetLocalizedString();
    }
}
