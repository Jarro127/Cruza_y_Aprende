using System;
using System.Collections.Generic;
using UnityEngine;

namespace CruzaYAprende
{
    public sealed class LaneGenerator : MonoBehaviour
    {
        [Header("Dependencias")]
        [SerializeField] private GridMovement _player;
        [SerializeField] private Camera _camera;
        [SerializeField] private LaneConfigSO _config;
        [Tooltip("Opcional: recorrido fijo que reemplaza al anterior en la práctica guiada.")]
        [SerializeField] private LaneConfigSO _practiceConfig;
        [SerializeField] private LaneSegment _safePrefab;
        [SerializeField] private LaneSegment _roadPrefab;
        [SerializeField] private LaneSegment _trainPrefab;
        [SerializeField] private Vehicle _vehiclePrefab;
        [Tooltip("Opcional: sin asignar (portada), los carriles son los del peatón.")]
        [SerializeField] private DriverMode _driver;

        private ObjectPool<LaneSegment>[] _pools;
        private ObjectPool<Vehicle> _vehicles;
        private Dictionary<int, LaneSegment> _active;
        private Func<Vector2Int, bool> _availability;
        private PedestrianSignalClock _signals;
        private bool _started;
        private int _furthestRow;

        public LaneConfigSO Config => _config;
        public int LaneCount => _active == null ? 0 : _active.Count;
        public int VehicleCount => _vehicles == null ? 0 : _vehicles.CountActive;
        public int VehiclePoolCount => _vehicles == null ? 0 : _vehicles.CountAll;
        public int LanePoolCount => _pools == null ? 0 : _pools[0].CountAll + _pools[1].CountAll + _pools[2].CountAll;
        public int LowestRow => _furthestRow - _config.RowsBehind;
        public int HighestRow => _furthestRow + _config.RowsAhead;
        public int GeneratedTotal { get; private set; }
        public int RecycledTotal { get; private set; }
        public event Action<LaneSegment> OnLaneGenerated;

        private void Awake()
        {
            _active = new Dictionary<int, LaneSegment>(_config.WindowCapacity);
            _availability = ContainsCell;
            if (GameModeSelection.Practice && _practiceConfig != null) _config = _practiceConfig;
            _config.ClearLayout();
            float cellSize = _player.Config.CellSize;
            // El despeje antes del verde depende del ancho que los vehículos deben dejar libre.
            _signals = new PedestrianSignalClock(_config, cellSize,
                IsDriverMode ? DriverConfigSO.AvenueLanes * cellSize : cellSize);
            int capacity = _config.WindowCapacity;
            _pools = new[]
            {
                new ObjectPool<LaneSegment>(_safePrefab, transform, capacity, capacity, 1, false),
                new ObjectPool<LaneSegment>(_roadPrefab, transform, capacity, capacity, 1, false),
                new ObjectPool<LaneSegment>(_trainPrefab, transform, capacity, capacity, 1, false)
            };
            _vehicles = new ObjectPool<Vehicle>(_vehiclePrefab, transform,
                _config.VehicleCapacity, _config.VehicleCapacity, 1, false);
        }

        private void OnEnable()
        {
            _player.OnMoved += OnMoved;
            _player.SetCellAvailability(_availability);
            _player.SetCellHeight(GetDeckHeight);
            if (_started) FillWindow();
        }

        private void Start()
        {
            _furthestRow = _player.Cell.y;
            _started = true;
            if (_driver != null) _driver.SnapCamera();
            FillWindow();
        }

        private void OnMoved(Vector2Int cell)
        {
            if (cell.y <= _furthestRow) return;
            int previousLowest = LowestRow;
            _furthestRow = cell.y;
            for (int row = previousLowest; row < LowestRow; row++)
                if (_active.TryGetValue(row, out LaneSegment lane))
                {
                    _active.Remove(row);
                    _pools[(int)lane.Type].Release(lane);
                    RecycledTotal++;
                }
            FillWindow();
        }

        private void FillWindow()
        {
            for (int row = LowestRow; row <= HighestRow; row++)
            {
                if (_active.ContainsKey(row)) continue;
                LaneType type = _config.GetLaneType(row);
                LaneSegment lane = _pools[(int)type].Get();
                _active.Add(row, lane);
                lane.Configure(row, _player.CellToWorld(new Vector2Int(0, row)),
                    _player.Config.CellSize, _config, _vehicles, _camera, _signals, _driver);
                GeneratedTotal++;
                OnLaneGenerated?.Invoke(lane);
            }
        }

        public void ResetAtPlayer()
        {
            foreach (LaneSegment lane in _active.Values) _pools[(int)lane.Type].Release(lane);
            _active.Clear();
            _signals.Reset();
            _furthestRow = _player.Cell.y;
            GeneratedTotal = 0;
            RecycledTotal = 0;
            _started = true;
            FillWindow();
        }

        // Con timeScale 0 (pausa, mensaje o fin) los semáforos también se detienen.
        private void FixedUpdate() => _signals.Advance(Time.fixedDeltaTime);

        public LaneSegment GetLane(int row)
        {
            return _active != null && _active.TryGetValue(row, out LaneSegment lane) ? lane : null;
        }

        public bool IsDeckCell(Vector2Int cell)
        {
            LaneSegment lane = GetLane(cell.y);
            return lane != null && lane.IsBridge && cell.x == lane.CrosswalkColumn;
        }

        private float GetDeckHeight(Vector2Int cell) =>
            IsDeckCell(cell) ? _config.BridgeHeight * _player.Config.CellSize : 0f;

        public bool ContainsCell(Vector2Int cell)
        {
            // El barandal impide salir del puente por los lados.
            if (cell.x != _player.Cell.x && IsDeckCell(_player.Cell)) return false;
            if (IsDriverMode && !IsDriverMove(cell)) return false;
            return isActiveAndEnabled && Mathf.Abs(cell.x) <= _config.HalfWidthCells &&
                _active != null && _active.ContainsKey(cell.y);
        }

        private bool IsDriverMode => _driver != null && _driver.IsActive;

        // Restricción de juego, no regla legal: el auto avanza o cambia de carril dentro de su
        // avenida, sin reversa, y no cambia de carril sobre una calle o unas vías.
        private bool IsDriverMove(Vector2Int cell)
        {
            Vector2Int current = _player.Cell;
            if (!_driver.Config.IsAvenueColumn(cell.x) || cell.y < current.y) return false;
            if (cell.x == current.x) return true;
            LaneSegment here = GetLane(current.y);
            return cell.y == current.y && here != null && here.Type == LaneType.Safe;
        }

        private void OnDisable()
        {
            _player.OnMoved -= OnMoved;
            // Mantener la consulta bloquea el paso a suelo inexistente mientras está apagado.
            if (_active == null) return;
            foreach (LaneSegment lane in _active.Values) _pools[(int)lane.Type].Release(lane);
            _active.Clear();
        }

        private void OnDestroy()
        {
            if (_player != null)
            {
                _player.SetCellAvailability(null);
                _player.SetCellHeight(null);
            }
            if (_pools != null) foreach (ObjectPool<LaneSegment> pool in _pools) pool.Dispose();
            _vehicles?.Dispose();
        }
    }
}
