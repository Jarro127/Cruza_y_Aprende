using UnityEngine;

namespace CruzaYAprende
{
    // Aviso en pantalla mientras se acerca una emergencia: la sirena puede estar silenciada.
    public sealed class EmergencyNotice : MonoBehaviour
    {
        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private GridMovement _player;
        [SerializeField] private LaneGenerator _lanes;
        [SerializeField] private TextCatalogSO _texts;
        [SerializeField] private GameObject _root;
        [SerializeField] private TMPro.TMP_Text _label;
        [Tooltip("Filas por delante del jugador en las que se avisa.")]
        [SerializeField, Min(1)] private int _rowsAhead = 4;

        private UnityEngine.Localization.LocalizedString _text;
        private bool _active;

        private void Awake() => _text = _texts.GetText("hud.emergency");

        private void OnEnable()
        {
            _events.OnStateChanged += OnStateChanged;
            _text.StringChanged += OnLocalized;
            Refresh();
        }

        private void OnDisable()
        {
            _events.OnStateChanged -= OnStateChanged;
            _text.StringChanged -= OnLocalized;
        }

        private void OnStateChanged(SessionStateChangedEvent value)
        {
            if (value.State == GameSessionState.Booting) _active = false;
            Refresh();
        }

        private void Update()
        {
            bool active = IsEmergencyNear();
            if (active == _active) return;
            _active = active;
            Refresh();
        }

        // También la fila anterior: el jugador puede estar dentro de la calle.
        private bool IsEmergencyNear()
        {
            for (int offset = -1; offset <= _rowsAhead; offset++)
            {
                LaneSegment lane = _lanes.GetLane(_player.Cell.y + offset);
                if (lane != null && lane.IsEmergencyActive) return true;
            }
            return false;
        }

        private void OnLocalized(string value) => _label.text = value;

        // Los paneles de pausa, infracción y fin tienen prioridad sobre el aviso.
        private void Refresh() => _root.SetActive(_active && _session.State == GameSessionState.Playing);
    }
}
