using UnityEngine;

namespace CruzaYAprende
{
    // Modo Conductor: cambia el modelo y las instrucciones, y mide el alto total.
    // Con el modo Peatón no hace nada.
    public sealed class DriverMode : MonoBehaviour
    {
        [Header("Dependencias")]
        [SerializeField] private DriverConfigSO _config;
        [SerializeField] private GameSession _session;
        [SerializeField] private GridMovement _player;
        [SerializeField] private LaneGenerator _lanes;
        [SerializeField] private UnityEngine.InputSystem.InputActionReference _brake;
        [SerializeField] private IsometricFollowCamera _camera;

        [Header("Modelos del jugador")]
        [SerializeField] private GameObject _pedestrianModel;
        [SerializeField] private GameObject _carModel;

        [Header("Textos que cambian con el modo")]
        [SerializeField] private UnityEngine.Localization.Components.LocalizeStringEvent _instructions;
        [SerializeField] private UnityEngine.Localization.Components.LocalizeStringEvent _modeLabel;
        [SerializeField] private string _instructionsKey = "game.instructions.driver";
        [SerializeField] private string _modeKey = "hud.mode.driver";

        private UnityEngine.InputSystem.InputActionMap _map;
        private UnityEngine.InputSystem.InputAction _brakeAction;
        private Vector2Int _stopCell;
        private float _held;
        private bool _stopped;

        public bool IsActive => GameModeSelection.Current == GameModes.Driver;
        public DriverConfigSO Config => _config;
        public float StopProgress => _stopped ? 1f : Mathf.Clamp01(_held / _config.StopHoldTime);

        // El alto solo vale en la casilla donde se completó.
        public bool HasStopped => _stopped && _stopCell == _player.Cell;

        // La casilla de delante es la entrada de una calle con ALTO. No hay reversa.
        public bool IsStopAhead => IsStopEntry(_player.Cell + Vector2Int.up);

        private void Awake()
        {
            // Copia propia: no la afecta que el movimiento se deshabilite.
            _map = _brake.action.actionMap.Clone();
            _brakeAction = _map.FindAction(_brake.action.name, true);
            _pedestrianModel.SetActive(!IsActive);
            _carModel.SetActive(IsActive);
            if (!IsActive) return;
            _player.SetHopScale(_config.HopScale);
            // El auto cambia de carril sin girar: siempre mira por la avenida.
            PlayerFacing facing = _player.GetComponent<PlayerFacing>();
            if (facing != null) facing.enabled = false;
            if (_camera != null)
                _camera.SetFraming(_config.CameraOffset, _config.CameraSize, _config.AvenueCenter,
                    _config.CameraLookAhead);
            SetKey(_instructions, _instructionsKey);
            SetKey(_modeLabel, _modeKey);
        }

        // Los vehículos nacen según el encuadre: la cámara debe estar en su sitio antes de crear carriles.
        public void SnapCamera()
        {
            if (IsActive && _camera != null) _camera.ResetFollow();
        }

        private static void SetKey(UnityEngine.Localization.Components.LocalizeStringEvent target, string key)
        {
            if (target != null) target.StringReference.TableEntryReference = key;
        }

        private void OnEnable()
        {
            _player.OnMoved += OnMoved;
            _player.OnPlaced += ResetStop;
            _brakeAction.Enable();
        }

        private void OnDisable()
        {
            _player.OnMoved -= OnMoved;
            _player.OnPlaced -= ResetStop;
            _brakeAction.Disable();
            ResetStop();
        }

        private void OnDestroy() => _map?.Dispose();

        // OnMoved llega después de evaluar las reglas: el alto sigue disponible al entrar.
        private void OnMoved(Vector2Int cell) => ResetStop();

        private void ResetStop()
        {
            _held = 0f;
            _stopped = false;
        }

        private void Update()
        {
            // Fuera de la partida (pausa, mensaje o fin) el contador no avanza.
            if (!IsActive || _stopped || _session.State != GameSessionState.Playing) return;
            // Frenar lejos de la línea no cuenta; soltar antes de tiempo reinicia el contador.
            if (_player.IsMoving || !_brakeAction.IsPressed() || !IsStopAhead)
            {
                _held = 0f;
                return;
            }
            _held += Time.deltaTime;
            if (_held < _config.StopHoldTime) return;
            _stopped = true;
            _stopCell = _player.Cell;
        }

        private bool IsStopEntry(Vector2Int cell)
        {
            LaneSegment here = _lanes.GetLane(_player.Cell.y);
            LaneSegment lane = _lanes.GetLane(cell.y);
            return here != null && here.Type != LaneType.Road && lane != null && lane.IsStopStreet &&
                lane.IsOnPass(cell.x);
        }
    }
}
