using System.Globalization;
using UnityEngine;

namespace CruzaYAprende
{
    // Infracciones de la partida en curso. Un choque sin norma violada no cuenta.
    public sealed class InfractionCounter : MonoBehaviour
    {
        [SerializeField] private EventBus _events;
        [SerializeField] private InfractionSystem _infractions;
        [SerializeField] private TextCatalogSO _texts;
        [SerializeField] private TMPro.TMP_Text _label;

        private UnityEngine.Localization.LocalizedString _text;
        private string _format;

        private void Awake() => _text = _texts.GetText("hud.infractions");

        private void OnEnable()
        {
            _events.OnInfraction += OnInfraction;
            _events.OnStateChanged += OnStateChanged;
            _text.StringChanged += OnLocalized;
            Refresh();
        }

        private void OnDisable()
        {
            _events.OnInfraction -= OnInfraction;
            _events.OnStateChanged -= OnStateChanged;
            _text.StringChanged -= OnLocalized;
        }

        private void OnInfraction(InfractionEvent value) => Refresh();

        // El historial se vacía al arrancar; el siguiente cambio de estado ya muestra el cero.
        private void OnStateChanged(SessionStateChangedEvent value) => Refresh();

        private void OnLocalized(string value)
        {
            _format = value;
            Refresh();
        }

        private void Refresh()
        {
            if (string.IsNullOrEmpty(_format)) return;
            _label.text = string.Format(CultureInfo.GetCultureInfo("es-MX"), _format, _infractions.History.Count);
        }
    }
}
