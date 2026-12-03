using UnityEngine;

namespace CruzaYAprende
{
    public sealed class LaneSegment : MonoBehaviour, IPoolable
    {
        [SerializeField] private LaneType _type;
        [SerializeField] private Transform _visual;
        [SerializeField] private BoxCollider _floor;
        [SerializeField] private Transform[] _rails;
        [SerializeField] private VehicleSpawner _traffic;
        [SerializeField, Min(0.01f)] private float _thickness = 0.2f;
        [SerializeField] private CrosswalkView _crosswalk;
        [Tooltip("Paso del auto en el modo Conductor.")]
        [SerializeField] private DriverCrossingView _driverCrossing;
        [SerializeField] private RailCrossingView _railCrossing;

        [Header("Avenida del auto (solo visual, solo en modo Conductor)")]
        [Tooltip("Tramo de avenida de los carriles seguros y de las vías.")]
        [SerializeField] private GameObject _driverAvenue;
        [Tooltip("Banquetas transversales abiertas donde pasa la avenida.")]
        [SerializeField] private GameObject _driverSidewalkBack;
        [SerializeField] private GameObject _driverSidewalkFront;
        [Tooltip("Adornos fuera de la zona jugable; cada hijo es una variante.")]
        [SerializeField] private Transform _decor;

        [Header("Suelo de carriles seguros (solo visual, sin colisionador)")]
        [SerializeField] private Renderer _ground;
        [Tooltip("Tonos de pasto que se alternan por fila.")]
        [SerializeField] private Material[] _groundTones;
        [SerializeField] private GameObject _sidewalkBack;
        [SerializeField] private GameObject _sidewalkFront;

        [Header("Puente peatonal (solo visual, sin colisionador)")]
        [SerializeField] private Transform _bridge;
        [Tooltip("Escalera y pilares del extremo trasero y delantero.")]
        [SerializeField] private GameObject _bridgeStairsBack;
        [SerializeField] private GameObject _bridgeStairsFront;

        private PedestrianSignalClock _signals;
        // Solo tiene valor en las calles del modo Conductor.
        private DriverConfigSO _driverConfig;

        public LaneType Type => _type;
        public int StreetStart { get; private set; }
        // En una avenida, la columna de la cebra es la del puente.
        // En modo Conductor es el carril izquierdo de la avenida del auto.
        public int CrosswalkColumn { get; private set; }
        public bool IsBridge { get; private set; }
        public bool IsDriverStreet => _driverConfig != null;
        // El paso del peatón es una columna; el del auto, los dos carriles de la avenida.
        public bool IsOnPass(int column) =>
            IsDriverStreet ? _driverConfig.IsAvenueColumn(column) : column == CrosswalkColumn;
        public bool IsStopStreet { get; private set; }
        // Calle con cebra por la que pasan ambulancias o patrullas (solo Peatón).
        public bool HasEmergencies { get; private set; }
        public bool IsEmergencyActive =>
            HasEmergencies && _signals != null && _signals.IsEmergencyActive(StreetStart);
        public bool IsWalkSignal => _signals != null && _signals.GetPhase(StreetStart) == StreetPhase.Walk;
        public bool IsGreenLampLit => _signals != null && _signals.IsGreenLampLit(StreetStart);
        // Calles con cebra y semáforo: ni avenidas con puente ni calles del modo Conductor.
        public bool HasPedestrianSignal =>
            _type == LaneType.Road && _signals != null && !IsBridge && !IsDriverStreet;

        public bool TryGetRailPhase(out RailPhase phase)
        {
            phase = RailPhase.Open;
            if (_type != LaneType.Train || _signals == null) return false;
            phase = _signals.GetRailPhase(Row, out _);
            return true;
        }

        public bool IsBarrierDown=> _type == LaneType.Train && _signals != null &&
            _signals.GetRailPhase(Row, out _) >= RailPhase.Closed;
        public int Row { get; private set; }
        public int LeaseCount { get; private set; }
        public VehicleSpawner Traffic => _traffic;

        public void Configure(int row, Vector3 position, float cellSize, LaneConfigSO config,
            ObjectPool<Vehicle> vehicles, Camera camera, PedestrianSignalClock signals, DriverMode driver = null)
        {
            Row = row;
            transform.position = position;
            float width = config.VisualHalfWidth * 2f * cellSize;
            _visual.localPosition = Vector3.down * (_thickness * 0.5f);
            _visual.localScale = new Vector3(width, _thickness, cellSize);
            _floor.center = _visual.localPosition;
            _floor.size = _visual.localScale;
            if (_rails != null)
                foreach (Transform rail in _rails)
                {
                    Vector3 scale = rail.localScale;
                    scale.x = width;
                    rail.localScale = scale;
                }
            ShowDecor(row, config);
            bool isDriver = driver != null && driver.IsActive;
            if (_driverAvenue != null) _driverAvenue.SetActive(isDriver);
            ShowGround(row, config, isDriver);
            float passX = position.x;
            float passWidth = cellSize;
            if (_type == LaneType.Road)
            {
                _signals = signals;
                StreetStart = config.GetStreetStart(row);
                _driverConfig = isDriver ? driver.Config : null;
                CrosswalkColumn = isDriver
                    ? _driverConfig.AvenueFirstColumn : config.GetCrosswalkColumn(StreetStart);
                passX += (isDriver ? _driverConfig.AvenueCenter : CrosswalkColumn) * cellSize;
                // Ningún vehículo transversal se detiene sobre ninguno de los carriles.
                if (isDriver) passWidth = DriverConfigSO.AvenueLanes * cellSize;
                IsStopStreet = IsDriverStreet && driver.Config.IsStopStreet(config, StreetStart);
                // El auto no usa el puente: en modo Conductor la avenida lleva semáforo.
                IsBridge = !IsDriverStreet && _bridge != null && config.IsBridgeStreet(StreetStart);
                if (_crosswalk != null)
                    _crosswalk.Configure(!IsBridge && !IsDriverStreet, CrosswalkColumn * cellSize,
                        row == StreetStart, IsWalkSignal, IsGreenLampLit);
                HasEmergencies = !isDriver && GameModeSelection.Current == GameModes.Pedestrian &&
                    config.IsEmergencyStreet(StreetStart);
                ShowDriverCrossing(row, config, cellSize);
                ShowBridge(row, config, cellSize);
            }
            if (_type == LaneType.Train)
            {
                _signals = signals;
                if (_railCrossing != null) _railCrossing.Configure(row, position, cellSize, config, signals);
            }
            // Sin reloj de semáforo (avenida o ALTO), los vehículos nunca se detienen.
            if (_traffic != null)
                _traffic.Configure(row, position.z, config, vehicles, camera, IsBridge || IsStopStreet ? null : _signals,
                    StreetStart,
                    passX, passWidth, HasEmergencies && row == config.GetEmergencyRow(StreetStart));
        }

        private void ShowDriverCrossing(int row, LaneConfigSO config, float cellSize)
        {
            if (_driverCrossing == null) return;
            if (!IsDriverStreet)
            {
                _driverCrossing.Hide();
                return;
            }
            _driverCrossing.Configure(_driverConfig.AvenueCenter * cellSize, IsStopStreet, row == StreetStart,
                config.GetLaneType(row + 1) != LaneType.Road, IsWalkSignal, IsGreenLampLit);
        }

        private void ShowBridge(int row, LaneConfigSO config, float cellSize)
        {
            if (_bridge == null) return;
            _bridge.gameObject.SetActive(IsBridge);
            if (!IsBridge) return;
            Vector3 position = _bridge.localPosition;
            position.x = CrosswalkColumn * cellSize;
            _bridge.localPosition = position;
            _bridgeStairsBack.SetActive(row == StreetStart);
            _bridgeStairsFront.SetActive(config.GetLaneType(row + 1) != LaneType.Road);
        }

        // La banqueta solo aparece en el borde que da a una calle. Se decide en cada reutilización.
        private void ShowGround(int row, LaneConfigSO config, bool isDriver)
        {
            // "& 1" también alterna bien en filas negativas.
            if (_ground != null && _groundTones != null && _groundTones.Length > 0)
                _ground.sharedMaterial = _groundTones[(row & 1) % _groundTones.Length];
            bool back = config.GetLaneType(row - 1) == LaneType.Road;
            bool front = config.GetLaneType(row + 1) == LaneType.Road;
            // Sin el arte de la tarea 19 se conservan las banquetas completas.
            bool split = isDriver && _driverSidewalkBack != null && _driverSidewalkFront != null;
            if (_sidewalkBack != null) _sidewalkBack.SetActive(back && !split);
            if (_sidewalkFront != null) _sidewalkFront.SetActive(front && !split);
            if (_driverSidewalkBack != null) _driverSidewalkBack.SetActive(back && split);
            if (_driverSidewalkFront != null) _driverSidewalkFront.SetActive(front && split);
        }

        // La variante depende de la fila: se repite igual en cada partida.
        private void ShowDecor(int row, LaneConfigSO config)
        {
            if (_decor == null || _decor.childCount == 0) return;
            int chosen = Mathf.Min((int)(config.RowValue(row, 7) * _decor.childCount), _decor.childCount - 1);
            for (int i = 0; i < _decor.childCount; i++)
                _decor.GetChild(i).gameObject.SetActive(i == chosen);
        }

        private void Update()
        {
            if (_signals == null) return;
            if (_crosswalk != null) _crosswalk.SetSignal(IsWalkSignal, IsGreenLampLit);
            if (IsDriverStreet && _driverCrossing != null) _driverCrossing.SetSignal(IsWalkSignal, IsGreenLampLit);
        }

        public void OnPoolGet()
        {
            Row = int.MinValue;
            LeaseCount++;
        }

        public void OnPoolRelease()
        {
            if (_traffic != null) _traffic.StopAndRelease();
            if (_railCrossing != null) _railCrossing.Release();
            _signals = null;
            IsBridge = false;
            _driverConfig = null;
            IsStopStreet = false;
            HasEmergencies = false;
            Row = int.MinValue;
        }
    }
}
