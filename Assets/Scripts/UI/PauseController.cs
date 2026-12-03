using UnityEngine;

namespace CruzaYAprende
{
    public sealed class PauseController : MonoBehaviour
    {
        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private UnityEngine.InputSystem.InputActionReference _pause;
        [SerializeField] private GameObject _root;
        [SerializeField] private UnityEngine.UI.Button _resume;
        [SerializeField] private UnityEngine.UI.Button _restart;
        [SerializeField] private UnityEngine.UI.Button _menu;
        [SerializeField] private UnityEngine.EventSystems.EventSystem _eventSystem;
        [Tooltip("Opcional: con el folleto abierto, Esc retrocede en él y no reanuda.")]
        [SerializeField] private BrochureScreen _brochure;

        private UnityEngine.InputSystem.InputActionMap _map;
        private UnityEngine.InputSystem.InputAction _pauseAction;

        private void Awake()
        {
            // Copia propia: deshabilitar el movimiento no debe apagar la pausa.
            _map = _pause.action.actionMap.Clone();
            _pauseAction = _map.FindAction(_pause.action.name, true);
        }

        private void OnEnable()
        {
            _pauseAction.performed += OnPause;
            _events.OnStateChanged += OnStateChanged;
            _resume.onClick.AddListener(_session.Resume);
            _restart.onClick.AddListener(_session.RestartRun);
            _menu.onClick.AddListener(_session.ReturnToMenu);
            _root.SetActive(_session.State == GameSessionState.Paused);
            _pauseAction.Enable();
        }

        private void OnDisable()
        {
            _pauseAction.Disable();
            _pauseAction.performed -= OnPause;
            _events.OnStateChanged -= OnStateChanged;
            _resume.onClick.RemoveListener(_session.Resume);
            _restart.onClick.RemoveListener(_session.RestartRun);
            _menu.onClick.RemoveListener(_session.ReturnToMenu);
        }

        private void OnDestroy()
        {
            _map?.Dispose();
        }

        private void OnPause(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (_brochure != null && _brochure.IsOpen) _brochure.Back();
            else _session.TogglePause();
        }

        private void OnStateChanged(SessionStateChangedEvent value)
        {
            bool visible = value.State == GameSessionState.Paused;
            if (visible == _root.activeSelf) return;
            _root.SetActive(visible);
            _eventSystem.SetSelectedGameObject(visible ? _resume.gameObject : null);
        }
    }
}
