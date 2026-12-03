using UnityEngine;

namespace CruzaYAprende
{
    public sealed class InfractionPopup : MonoBehaviour
    {
        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private GameObject _root;
        [SerializeField] private TMPro.TMP_Text _ruleLabel;
        [SerializeField] private TMPro.TMP_Text _messageLabel;
        [SerializeField] private UnityEngine.UI.Button _continue;
        [SerializeField] private UnityEngine.EventSystems.EventSystem _eventSystem;
        [Tooltip("Elementos que toman el color de la regla.")]
        [SerializeField] private UnityEngine.UI.Graphic[] _accents;

        private TrafficRuleSO _rule;

        private void OnEnable()
        {
            _events.OnInfraction += OnInfraction;
            _events.OnStateChanged += OnStateChanged;
            _continue.onClick.AddListener(_session.CompleteFeedback);
            Refresh();
        }

        private void OnDisable()
        {
            _events.OnInfraction -= OnInfraction;
            _events.OnStateChanged -= OnStateChanged;
            _continue.onClick.RemoveListener(_session.CompleteFeedback);
            Unbind();
        }

        private void OnInfraction(InfractionEvent value)
        {
            Unbind();
            _rule = value.Rule;
            if (_accents != null)
                foreach (UnityEngine.UI.Graphic accent in _accents)
                    if (accent != null) accent.color = _rule.Color;
            _ruleLabel.text = string.Empty;
            _messageLabel.text = string.Empty;
            _rule.DisplayName.StringChanged += OnRuleName;
            _rule.Message.StringChanged += OnMessage;
            Refresh();
        }

        private void OnStateChanged(SessionStateChangedEvent value)
        {
            // En pausa el mensaje se oculta, pero se conserva para al reanudar.
            if (value.State != GameSessionState.Hit && value.State != GameSessionState.Paused) Unbind();
            Refresh();
        }

        private void Refresh()
        {
            _root.SetActive(_rule != null && _session.State == GameSessionState.Hit && _session.AwaitingFeedback);
        }

        private void Update()
        {
            // El panel de pausa limpia la selección al cerrarse; se recupera para usar el teclado.
            if (_root.activeSelf && _eventSystem.currentSelectedGameObject == null)
                _eventSystem.SetSelectedGameObject(_continue.gameObject);
        }

        private void Unbind()
        {
            if (_rule == null) return;
            _rule.DisplayName.StringChanged -= OnRuleName;
            _rule.Message.StringChanged -= OnMessage;
            _rule = null;
        }

        private void OnRuleName(string value) => _ruleLabel.text = value;
        private void OnMessage(string value) => _messageLabel.text = value;
    }
}
