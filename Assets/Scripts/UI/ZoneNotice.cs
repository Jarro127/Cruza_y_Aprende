using System.Globalization;
using UnityEngine;

namespace CruzaYAprende
{
    // Aviso temporal «Zona N» al llegar a un tramo más difícil.
    public sealed class ZoneNotice : MonoBehaviour
    {
        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private GridMovement _player;
        [SerializeField] private LaneGenerator _lanes;
        [SerializeField] private TextCatalogSO _texts;
        [SerializeField] private GameObject _root;
        [SerializeField] private TMPro.TMP_Text _label;

        private UnityEngine.Localization.LocalizedString _zoneText;
        private string _format;
        private int _zone = 1;
        // Con timeScale 0 el aviso se congela junto con la partida.
        private float _remaining;

        public event System.Action OnZoneReached;

        private void Awake() => _zoneText = _texts.GetText("hud.zone");

        private void OnEnable()
        {
            _events.OnScoreChanged += OnScoreChanged;
            _events.OnStateChanged += OnStateChanged;
            _zoneText.StringChanged += OnLocalized;
            Refresh();
        }

        private void OnDisable()
        {
            _events.OnScoreChanged -= OnScoreChanged;
            _events.OnStateChanged -= OnStateChanged;
            _zoneText.StringChanged -= OnLocalized;
        }

        private void OnScoreChanged(ScoreChangedEvent value)
        {
            DifficultySO difficulty = _lanes.Config.Difficulty;
            if (difficulty == null) return;
            int zone = difficulty.GetZone(_player.Cell.y);
            // Cada zona se anuncia una sola vez por partida.
            if (zone <= _zone) return;
            _zone = zone;
            _remaining = difficulty.NoticeTime;
            Write();
            Refresh();
            OnZoneReached?.Invoke();
        }

        private void OnStateChanged(SessionStateChangedEvent value)
        {
            if (value.State == GameSessionState.Booting)
            {
                _zone = 1;
                _remaining = 0f;
            }
            Refresh();
        }

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) Refresh();
        }

        private void OnLocalized(string value)
        {
            _format = value;
            Write();
        }

        private void Write()
        {
            if (!string.IsNullOrEmpty(_format))
                _label.text = string.Format(CultureInfo.GetCultureInfo("es-MX"), _format, _zone);
        }

        // Los paneles de pausa, infracción y fin tienen prioridad sobre el aviso.
        private void Refresh() =>
            _root.SetActive(_remaining > 0f && _session.State == GameSessionState.Playing);
    }
}
