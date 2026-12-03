using UnityEngine;

namespace CruzaYAprende
{
    // Guarda el mejor puntaje del Peatón y avisa en la pantalla final cuando se supera.
    public sealed class RecordNotice : MonoBehaviour
    {
        public const string PrefsKey = "cruza.record.peaton";

        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private TextCatalogSO _texts;
        [SerializeField] private TMPro.TMP_Text _label;

        private UnityEngine.Localization.LocalizedString _text;

        private void Awake() => _text = _texts.GetText("result.newRecord");

        private void OnEnable()
        {
            _label.gameObject.SetActive(false);
            _events.OnStateChanged += OnStateChanged;
            _text.StringChanged += OnLocalized;
        }

        private void OnDisable()
        {
            _events.OnStateChanged -= OnStateChanged;
            _text.StringChanged -= OnLocalized;
        }

        private void OnLocalized(string value) => _label.text = value;

        // Solo cuentan las partidas terminadas: reiniciar o salir desde la pausa no guarda.
        private void OnStateChanged(SessionStateChangedEvent value)
        {
            if (value.State == GameSessionState.Booting) _label.gameObject.SetActive(false);
            if (value.State != GameSessionState.GameOver || GameModeSelection.Current == GameModes.Driver) return;
            if (_session.Score <= PlayerPrefs.GetInt(PrefsKey, 0)) return;
            PlayerPrefs.SetInt(PrefsKey, _session.Score);
            PlayerPrefs.Save();
            _label.gameObject.SetActive(true);
        }
    }
}
