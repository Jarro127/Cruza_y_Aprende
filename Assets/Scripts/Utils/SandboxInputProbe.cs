using System.Globalization;
using UnityEngine;

namespace CruzaYAprende
{
    public sealed class SandboxInputProbe : MonoBehaviour
    {
        [Header("Datos y acciones")]
        [SerializeField] private TextCatalogSO _texts;
        [SerializeField] private UnityEngine.InputSystem.InputActionReference _move;
        [SerializeField] private UnityEngine.InputSystem.InputActionReference _brake;
        [SerializeField] private UnityEngine.InputSystem.InputActionReference _pause;

        [Header("Interfaz de diagnóstico")]
        [SerializeField] private TMPro.TMP_Text _status;
        [SerializeField] private UnityEngine.UI.Button _testButton;
        [SerializeField] private GridMovement _movement;
        [SerializeField] private SandboxPoolProbe _pool;
        [SerializeField] private EventBus _events;

        private UnityEngine.InputSystem.InputActionMap _map;
        private UnityEngine.InputSystem.InputAction _moveAction;
        private UnityEngine.InputSystem.InputAction _brakeAction;
        private UnityEngine.InputSystem.InputAction _pauseAction;
        private UnityEngine.Localization.LocalizedString _statusText;
        private string _format;

        public Vector2 LastMove { get; private set; }
        public bool IsBraking { get; private set; }
        public int PausePresses { get; private set; }
        public int ButtonPresses { get; private set; }

        private void Awake()
        {
            // Una copia evita que el diagnóstico habilite acciones de otros controladores.
            _map = _move.action.actionMap.Clone();
            _moveAction = _map.FindAction(_move.action.name, true);
            _brakeAction = _map.FindAction(_brake.action.name, true);
            _pauseAction = _map.FindAction(_pause.action.name, true);
            _statusText = _texts.GetText("sandbox.status");
        }

        private void OnEnable()
        {
            _moveAction.performed += OnMove;
            _moveAction.canceled += OnMove;
            _brakeAction.performed += OnBrake;
            _brakeAction.canceled += OnBrake;
            _pauseAction.performed += OnPause;
            _testButton.onClick.AddListener(OnTestButton);
            if (_movement != null) _movement.OnMoved += OnGridMoved;
            if (_events != null) _events.OnStateChanged += OnSessionStateChanged;
            _statusText.StringChanged += OnStatusLocalized;
            _map.Enable();
        }

        private void OnDisable()
        {
            _map.Disable();
            _moveAction.performed -= OnMove;
            _moveAction.canceled -= OnMove;
            _brakeAction.performed -= OnBrake;
            _brakeAction.canceled -= OnBrake;
            _pauseAction.performed -= OnPause;
            _testButton.onClick.RemoveListener(OnTestButton);
            if (_movement != null) _movement.OnMoved -= OnGridMoved;
            if (_events != null) _events.OnStateChanged -= OnSessionStateChanged;
            _statusText.StringChanged -= OnStatusLocalized;
            LastMove = Vector2.zero;
            IsBraking = false;
        }

        private void OnDestroy()
        {
            _map?.Dispose();
        }

        private void OnMove(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            LastMove = context.ReadValue<Vector2>();
            RefreshStatus();
        }

        private void OnBrake(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            IsBraking = context.ReadValueAsButton();
            RefreshStatus();
        }

        private void OnPause(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            PausePresses++;
            RefreshStatus();
        }

        private void OnTestButton()
        {
            ButtonPresses++;
            RefreshStatus();
        }

        private void OnSessionStateChanged(SessionStateChangedEvent value)
        {
            if (value.State == GameSessionState.Playing)
            {
                LastMove = Vector2.zero;
                IsBraking = false;
                RefreshStatus();
            }
        }

        private void OnGridMoved(Vector2Int cell)
        {
            RefreshStatus();
        }

        private void OnStatusLocalized(string value)
        {
            _format = value;
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            if (string.IsNullOrEmpty(_format))
                return;

            Vector2Int cell = _movement == null ? Vector2Int.zero : _movement.Cell;
            _status.text = string.Format(CultureInfo.GetCultureInfo("es-MX"), _format,
                LastMove.x, LastMove.y, IsBraking ? 1 : 0, PausePresses, ButtonPresses,
                cell.x, cell.y, _pool == null ? 0 : _pool.CountActive,
                _pool == null ? 0 : _pool.CountAll);
        }
    }
}
