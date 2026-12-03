using UnityEngine;

namespace CruzaYAprende
{
    // Detecta la entrada a calle o vías: toma la foto al iniciar el salto y la evalúa al aterrizar.
    public sealed class CrossingMonitor : MonoBehaviour
    {
        [SerializeField] private GridMovement _player;
        [SerializeField] private LaneGenerator _lanes;
        [SerializeField] private InfractionSystem _infractions;
        [SerializeField] private GameSession _session;
        [Tooltip("Solo se usa en las calles con ALTO del modo Conductor.")]
        [SerializeField] private DriverMode _driver;

        private CrossingContext _context;
        private bool _pending;
        private int _row;
        private PlayerCollision _collision;

        private void Awake() => _collision = _player.GetComponent<PlayerCollision>();

        private void OnEnable()
        {
            _player.OnMoveStarted += OnMoveStarted;
            _player.OnEntered += OnEntered;
            _collision.OnTrainHit += OnTrainHit;
            _collision.OnVehicleHit += OnVehicleHit;
        }

        private void OnDisable()
        {
            _player.OnMoveStarted -= OnMoveStarted;
            _player.OnEntered -= OnEntered;
            _collision.OnTrainHit -= OnTrainHit;
            _collision.OnVehicleHit -= OnVehicleHit;
            _pending = false;
        }

        private void OnMoveStarted(Vector2Int destination)
        {
            // Un salto cancelado (choque o reinicio) no deja evaluaciones pendientes.
            _pending = false;
            _row = destination.y;
            LaneSegment lane = _lanes.GetLane(destination.y);
            if (lane == null || lane.Type == LaneType.Safe) return;

            if (lane.Type == LaneType.Train)
            {
                // Cada vía es de una sola fila: moverse de lado sobre ella no es entrar de nuevo.
                if (destination.y == _player.Cell.y) return;
                _context = CrossingContext.Rail(lane.IsBarrierDown);
                _pending = true;
                return;
            }

            LaneSegment origin = _lanes.GetLane(_player.Cell.y);
            bool onStreet = origin != null && origin.Type == LaneType.Road;
            bool onCrosswalk = lane.IsOnPass(destination.x);
            // Ya dentro y sobre la cebra, un cambio de señal no convierte en infracción seguir cruzando.
            // En una avenida, esa misma columna es la del puente.
            if (onStreet && onCrosswalk) return;

            if (lane.IsStopStreet)
                _context = CrossingContext.StopStreet(_driver != null && _driver.HasStopped);
            else if (lane.IsBridge) _context = CrossingContext.Avenue(onCrosswalk);
            else _context = CrossingContext.Street(onCrosswalk, !lane.IsWalkSignal, lane.IsEmergencyActive);
            _pending = true;
        }

        private void OnEntered(Vector2Int cell)
        {
            if (!_pending) return;
            _pending = false;
            _infractions.EvaluateEntry(_context, _row);
        }

        // La emergencia puede alcanzar al jugador antes de aterrizar: si entró mal, se explica R08.
        // Cualquier otro choque solo quita una vida.
        private void OnVehicleHit()
        {
            if (_pending && _context.Type == CrossingType.Street && _context.Emergency)
            {
                _pending = false;
                if (_infractions.EvaluateEntry(_context, _row)) return;
            }
            _session.TryLoseLife();
        }

        // El tren puede alcanzar al jugador antes de aterrizar: si entró mal, se explica R06.
        // En ambos casos se pierde una sola vida.
        private void OnTrainHit()
        {
            if (_pending && _context.Type == CrossingType.Rail)
            {
                _pending = false;
                if (_infractions.EvaluateEntry(_context, _row)) return;
            }
            _session.TryLoseLife();
        }
    }
}
