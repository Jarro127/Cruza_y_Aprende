using System;
using UnityEngine;

namespace CruzaYAprende
{
    public sealed class GridMovement : MonoBehaviour
    {
        [Header("Cuadrícula")]
        [SerializeField] private GridConfigSO _config;
        [SerializeField] private Transform _visual;
        [SerializeField] private Vector2Int _initialCell;

        private Vector3 _origin;
        private Vector3 _visualRestPosition;
        private Vector3 _moveStart;
        private Vector3 _moveEnd;
        private Vector2Int _nextCell;
        private Collider[] _overlaps;
        private RaycastHit[] _hits;
        private float _elapsed;
        // Altura del modelo al salir y al llegar. La lógica de la cuadrícula sigue en el suelo.
        private float _startHeight;
        private float _endHeight;

        public Vector2Int Cell { get; private set; }
        public bool IsMoving { get; private set; }
        public GridConfigSO Config => _config;
        // Incluye el salto de subida o bajada: arriba del puente los vehículos pasan por debajo.
        public bool IsElevated => _startHeight > 0f || _endHeight > 0f;
        public Vector3 WorldCellPosition => CellToWorld(Cell);
        public event Action<Vector2Int> OnMoveStarted;
        // Se avisa antes que OnMoved: las reglas se resuelven antes de puntuar o repetir el input.
        public event Action<Vector2Int> OnEntered;
        public event Action<Vector2Int> OnMoved;
        // Reaparición o reinicio: no cuenta como movimiento.
        public event Action OnPlaced;

        private void Awake()
        {
            Cell = _initialCell;
            _origin = transform.position - new Vector3(Cell.x, 0f, Cell.y) * _config.CellSize;
            _visualRestPosition = _visual.localPosition;
            _overlaps = new Collider[_config.QueryCapacity];
            _hits = new RaycastHit[_config.QueryCapacity];
        }

        public Vector3 CellToWorld(Vector2Int cell)
        {
            return _origin + new Vector3(cell.x, 0f, cell.y) * _config.CellSize;
        }

        private Func<Vector2Int, bool> _cellAvailability;

        public void SetCellAvailability(Func<Vector2Int, bool> availability)
        {
            _cellAvailability = availability;
        }

        private Func<Vector2Int, float> _cellHeight;

        public void SetCellHeight(Func<Vector2Int, float> height)
        {
            _cellHeight = height;
        }

        private float _hopScale = 1f;

        // El auto del modo Conductor salta mucho menos que el peatón.
        public void SetHopScale(float scale) => _hopScale = Mathf.Max(0f, scale);

        private float HeightOf(Vector2Int cell) => _cellHeight != null ? _cellHeight(cell) : 0f;

        private void Settle()
        {
            _startHeight = _endHeight = HeightOf(Cell);
            _visual.localPosition = _visualRestPosition + Vector3.up * _endHeight;
        }

        public static Vector2Int CardinalDirection(Vector2 value)
        {
            if (value == Vector2.zero) return Vector2Int.zero;
            // En empate elegimos adelante/atrás, nunca desplazamiento diagonal.
            return Mathf.Abs(value.y) >= Mathf.Abs(value.x)
                ? new Vector2Int(0, value.y > 0f ? 1 : -1)
                : new Vector2Int(value.x > 0f ? 1 : -1, 0);
        }

        private bool _movementAllowed = true;

        public void SetMovementAllowed(bool allowed)
        {
            _movementAllowed = allowed;
            if (!allowed) CancelMovement();
        }

        public void ResetToInitialCell() => ResetToCell(_initialCell);

        public void ResetToCell(Vector2Int cell)
        {
            Cell = cell;
            _nextCell = Cell;
            CancelMovement();
            OnPlaced?.Invoke();
        }

        private void CancelMovement()
        {
            IsMoving = false;
            _elapsed = 0f;
            transform.position = WorldCellPosition;
            Settle();
        }

        public bool TryMove(Vector2Int requestedDirection)
        {
            if (!isActiveAndEnabled || IsMoving || !_movementAllowed) return false;
            Vector2Int direction = CardinalDirection(requestedDirection);
            if (direction == Vector2Int.zero) return false;
            Vector2Int destination = Cell + direction;
            if (!_config.Contains(destination)) return false;
            if (_cellAvailability != null && !_cellAvailability(destination)) return false;

            Vector3 start = WorldCellPosition;
            Vector3 end = CellToWorld(destination);
            Physics.SyncTransforms();
            int count = Physics.OverlapBoxNonAlloc(end + _config.ObstacleCenter,
                _config.ObstacleHalfExtents, _overlaps, Quaternion.identity,
                _config.ObstacleMask, QueryTriggerInteraction.Ignore);
            if (count == _overlaps.Length) return false;
            for (int i = 0; i < count; i++)
                if (!_overlaps[i].transform.IsChildOf(transform)) return false;

            Vector3 delta = end - start;
            count = Physics.BoxCastNonAlloc(start + _config.ObstacleCenter,
                _config.ObstacleHalfExtents, delta.normalized, _hits, Quaternion.identity,
                delta.magnitude, _config.ObstacleMask, QueryTriggerInteraction.Ignore);
            if (count == _hits.Length) return false;
            for (int i = 0; i < count; i++)
                if (!_hits[i].collider.transform.IsChildOf(transform)) return false;

            _moveStart = start;
            _moveEnd = end;
            _nextCell = destination;
            _startHeight = HeightOf(Cell);
            _endHeight = HeightOf(destination);
            _elapsed = 0f;
            IsMoving = true;
            OnMoveStarted?.Invoke(destination);
            return true;
        }

        private void Update()
        {
            if (!IsMoving) return;
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _config.MoveDuration);
            float smooth = t * t * (3f - 2f * t);
            transform.position = Vector3.LerpUnclamped(_moveStart, _moveEnd, smooth);
            float height = Mathf.Lerp(_startHeight, _endHeight, smooth) + 4f * t * (1f - t) * _config.HopHeight * _hopScale;
            _visual.localPosition = _visualRestPosition + Vector3.up * height;
            if (t < 1f) return;

            // El destino se calcula desde enteros, no acumulando pequeños deltas.
            transform.position = _moveEnd;
            Cell = _nextCell;
            IsMoving = false;
            _startHeight = _endHeight;
            _visual.localPosition = _visualRestPosition + Vector3.up * _endHeight;
            OnEntered?.Invoke(Cell);
            OnMoved?.Invoke(Cell);
        }

        private void OnDisable()
        {
            if (_config == null || _visual == null) return;
            IsMoving = false;
            transform.position = WorldCellPosition;
            Settle();
        }
    }
}
