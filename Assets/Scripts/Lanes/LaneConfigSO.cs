using System.Collections.Generic;
using UnityEngine;

namespace CruzaYAprende
{
    public enum LaneType { Safe, Road, Train }

    [CreateAssetMenu(fileName = "Lanes_Default", menuName = "Cruza y Aprende/Carriles")]
    public sealed class LaneConfigSO : ScriptableObject
    {
        [Header("Ventana y distribución")]
        [SerializeField] private int _seed = 42;
        [SerializeField, Min(1)] private int _rowsAhead = 12;
        [SerializeField, Min(1)] private int _rowsBehind = 7;
        [SerializeField, Min(1)] private int _halfWidthCells = 5;
        [SerializeField, Min(1f)] private float _visualHalfWidth = 24f;
        [SerializeField, Min(0f)] private float _safeWeight = 0.3f;
        [SerializeField, Min(0f)] private float _roadWeight = 0.55f;
        [SerializeField, Min(0f)] private float _trainWeight = 0.15f;

        [Tooltip("Tras estos bloques sin vía, el siguiente es una vía: R06 aparece pronto. 0 = sin garantía.")]
        [SerializeField, Min(0)] private int _maxBlocksWithoutTrain = 5;

        [Header("Dificultad progresiva")]
        [Tooltip("Sin asignar, se usan los valores fijos de este asset y las calles tienen hasta 2 filas.")]
        [SerializeField] private DifficultySO _difficulty;

        [Header("Tráfico: unidades de juego, no valores legales")]
        [SerializeField, Min(0.1f)] private float _minSpeed = 2.2f;
        [SerializeField, Min(0.1f)] private float _maxSpeed = 3.4f;
        [SerializeField, Min(0.1f)] private float _vehicleLength = 1.6f;
        [SerializeField, Min(0.1f)] private float _minGap = 2f;
        [SerializeField, Min(0.1f)] private float _maxGap = 3f;
        [SerializeField, Min(1)] private int _vehiclesPerLane = 6;
        [SerializeField, Min(0)] private int _initialVehiclesPerLane = 3;
        [SerializeField, Min(0.1f)] private float _viewportMargin = 0.1f;

        [Header("Cebra y semáforo peatonal: unidades de juego, no valores legales")]
        [Tooltip("La cebra aparece en una columna entre -valor y +valor.")]
        [SerializeField, Min(0)] private int _crosswalkColumnRange = 3;
        [SerializeField, Min(0.5f)] private float _vehiclesGoTime = 3f;
        [Tooltip("Rojo peatonal con vehículos ya frenando. Se alarga si no alcanza para despejar la cebra.")]
        [SerializeField, Min(0f)] private float _clearBeforeWalkTime = 1.5f;
        [SerializeField, Min(0.5f)] private float _walkTime = 4f;
        [Tooltip("Rojo peatonal con vehículos todavía detenidos, para terminar de cruzar.")]
        [SerializeField, Min(0f)] private float _clearAfterWalkTime = 1f;
        [Tooltip("Últimos segundos del verde en que el foco parpadea. Es solo aviso: entrar no es infracción. 0 = sin parpadeo.")]
        [SerializeField, Min(0f)] private float _walkBlinkTime = 1.5f;
        [Tooltip("Segundos que el foco verde pasa apagado y luego encendido al parpadear.")]
        [SerializeField, Min(0.05f)] private float _walkBlinkInterval = 0.25f;
        [Tooltip("Distancia entre la cebra y el frente del vehículo detenido.")]
        [SerializeField, Min(0.05f)] private float _stopMargin = 0.3f;
        [Tooltip("Separación entre vehículos en fila.")]
        [SerializeField, Min(0.1f)] private float _queueGap = 0.6f;

        [Header("Puente peatonal: unidades de juego, no valores legales")]
        [Tooltip("Una calle con al menos estas filas es avenida: puente en lugar de cebra y semáforo.")]
        [SerializeField, Min(2)] private int _bridgeMinWidth = 3;
        [Tooltip("Altura del piso del puente. Los vehículos pasan por debajo.")]
        [SerializeField, Min(1f)] private float _bridgeHeight = 1.35f;

        [Header("Tren y barrera: unidades de juego, no valores legales")]
        [SerializeField, Min(0.5f)] private float _railOpenTime = 6f;
        // TODO-REGLA: verificar qué exige el reglamento con las luces encendidas y la barrera arriba.
        [Tooltip("Luces parpadeando con la barrera todavía arriba. Entrar aquí no es infracción.")]
        [SerializeField, Min(0f)] private float _railWarningTime = 1.5f;
        [Tooltip("Barrera abajo antes de que aparezca el tren. Debe dar tiempo de terminar un salto ya iniciado.")]
        [SerializeField, Min(0.5f)] private float _railClosedTime = 1.5f;
        [Tooltip("Barrera abajo después de que salió el tren.")]
        [SerializeField, Min(0f)] private float _railClearTime = 0.8f;
        [Tooltip("Duración de la animación de la barrera al bajar y al subir.")]
        [SerializeField, Min(0.05f)] private float _barrierMoveTime = 0.4f;
        [SerializeField, Min(1f)] private float _trainSpeed = 14f;
        [SerializeField, Min(1f)] private float _trainLength = 9f;
        [SerializeField, Min(0.05f)] private float _warningBlinkTime = 0.25f;

        [Header("Vehículos de emergencia (solo Peatón): unidades de juego, no valores legales")]
        [Tooltip("Primera fila en la que una calle puede tener emergencias.")]
        [SerializeField, Min(0)] private int _emergencyFirstRow = 10;
        [Tooltip("1 de cada tantas calles con cebra; la primera siempre. 0 = sin emergencias.")]
        [SerializeField, Min(0)] private int _emergencyStreetInterval = 2;
        [Tooltip("La sirena suena en 1 de cada tantos ciclos del semáforo.")]
        [SerializeField, Min(1)] private int _emergencyCycleInterval = 2;
        [Tooltip("La sirena empieza estos segundos antes del verde peatonal.")]
        [SerializeField, Min(0f)] private float _sirenBeforeWalkTime = 1f;
        [Tooltip("Segundos desde que empieza la sirena hasta que el vehículo llega a la cebra.")]
        [SerializeField, Min(1f)] private float _emergencyArrivalTime = 3.5f;
        [SerializeField, Min(1f)] private float _emergencySpeed = 7f;
        [Tooltip("Antes de la sirena, el carril deja de generar autos estos segundos.")]
        [SerializeField, Min(0f)] private float _emergencyDrainTime = 4f;

        [Header("Recorrido fijo (solo práctica guiada)")]
        [Tooltip("Vacío = recorrido sorteado. Con filas, se usa tal cual y lo que sigue es pasto.")]
        [SerializeField] private LaneType[] _fixedLayout = new LaneType[0];
        [Tooltip("X = primera fila de la calle, Y = columna de su cebra o puente.")]
        [SerializeField] private Vector2Int[] _fixedColumns = new Vector2Int[0];

        public float EmergencyArrivalTime => Mathf.Max(1f, _emergencyArrivalTime);
        public float EmergencySpeed => Mathf.Max(1f, _emergencySpeed);

        // Desde que empieza la sirena hasta que el vehículo termina de salir del paso.
        public float GetEmergencyDuration(float passWidth) =>
            EmergencyArrivalTime + (passWidth + VehicleLength) / EmergencySpeed;

        // Se cuentan las calles con cebra desde la primera fila permitida. Llamar al armar el carril.
        public bool IsEmergencyStreet(int streetStart)
        {
            if (_emergencyStreetInterval <= 0 || streetStart < _emergencyFirstRow ||
                !IsCrosswalkStreetStart(streetStart)) return false;
            int previous = 0;
            for (int row = _emergencyFirstRow; row < streetStart; row++)
                if (IsCrosswalkStreetStart(row)) previous++;
            return previous % _emergencyStreetInterval == 0;
        }

        private bool IsCrosswalkStreetStart(int row) =>
            GetLaneType(row) == LaneType.Road && GetLaneType(row - 1) != LaneType.Road && !IsBridgeStreet(row);

        // El vehículo usa siempre la misma fila de la calle.
        public int GetEmergencyRow(int streetStart)
        {
            int width = GetStreetWidth(streetStart);
            return streetStart + Mathf.Min((int)(RowValue(streetStart, 9) * width), width - 1);
        }

        // Segundos desde que empezó la sirena de la emergencia actual o, si son negativos, los que
        // faltan para la siguiente. Valores menores que la duración reservan el carril.
        public float GetEmergencyTime(int streetStart, float time, float passWidth, out int number)
        {
            float go = Mathf.Max(0.5f, _vehiclesGoTime);
            float before = GetClearBeforeWalkTime(streetStart, passWidth);
            float walk = Mathf.Max(0.5f, GetDifficulty(streetStart).WalkTime);
            float cycle = go + before + walk + Mathf.Max(0f, _clearAfterWalkTime);
            float period = cycle * Mathf.Max(1, _emergencyCycleInterval);
            float siren = Mathf.Max(0f, go + before - Mathf.Max(0f, _sirenBeforeWalkTime));
            float drain = Mathf.Max(0f, _emergencyDrainTime);
            // Mismo desfase que el semáforo de la calle.
            float since = time + RowValue(streetStart, 4) * go - siren;
            number = Mathf.FloorToInt((since + drain) / period);
            return since - number * period;
        }

        public float BarrierMoveTime => Mathf.Max(0.05f, _barrierMoveTime);
        public DifficultySO Difficulty => _difficulty;
        public float TrainLength => Mathf.Max(1f, _trainLength);
        public float WarningBlinkTime => Mathf.Max(0.05f, _warningBlinkTime);

        public float BridgeHeight => Mathf.Max(1f, _bridgeHeight);

        public float StopMargin => Mathf.Max(0.05f, _stopMargin);
        public float QueueGap => Mathf.Max(0.1f, _queueGap);

        public int Seed => _seed;
        public int RowsAhead => Mathf.Max(1, _rowsAhead);
        public int RowsBehind => Mathf.Max(1, _rowsBehind);
        public int HalfWidthCells => Mathf.Max(1, _halfWidthCells);
        public float VisualHalfWidth => Mathf.Max(_halfWidthCells + 1f, _visualHalfWidth);
        public int WindowCapacity => RowsAhead + RowsBehind + 1;
        public float MinSpeed => Mathf.Max(0.1f, _minSpeed);
        public float MaxSpeed => Mathf.Max(MinSpeed, _maxSpeed);
        public float VehicleLength => Mathf.Max(0.1f, _vehicleLength);
        public float MinGap => Mathf.Max(0.1f, _minGap);
        public float MaxGap => Mathf.Max(MinGap, _maxGap);
        public int VehiclesPerLane => Mathf.Max(1, _vehiclesPerLane);
        public int InitialVehiclesPerLane => Mathf.Clamp(_initialVehiclesPerLane, 0, VehiclesPerLane);
        public float ViewportMargin => Mathf.Max(0.01f, _viewportMargin);
        public int VehicleCapacity => WindowCapacity * VehiclesPerLane;

        public float RowValue(int row, int salt)
        {
            // Hash estable: no consume Random global ni reserva memoria por fila.
            uint value = unchecked((uint)_seed ^ (uint)row * 0x9e3779b9u ^ (uint)salt * 0x85ebca6bu);
            value ^= value >> 16;
            value *= 0x7feb352du;
            value ^= value >> 15;
            value *= 0x846ca68bu;
            value ^= value >> 16;
            return (value & 0x00ffffffu) / 16777216f;
        }

        private const int FirstGeneratedRow = 3;
        private const int FixedMaxStreetWidth = 2;

        // Reparto ya calculado desde la fila 0. No se guarda en el asset.
        private readonly List<LaneType> _layout = new List<LaneType>(256);

        private void OnEnable() => ClearLayout();
        private void OnValidate() => ClearLayout();

        // Llamar al empezar la escena: la dificultad pudo cambiar en el Inspector.
        public void ClearLayout()
        {
            _layout.Clear();
            _blocksWithoutTrain = 0;
        }

        private int _blocksWithoutTrain;

        public LaneDifficulty GetDifficulty(int row) => _difficulty != null
            ? _difficulty.Sample(row)
            : new LaneDifficulty(1f, 1f, _walkTime, _railOpenTime, _trainSpeed, _trainWeight, FixedMaxStreetWidth);

        public LaneType GetLaneType(int row)
        {
            if (_fixedLayout != null && _fixedLayout.Length > 0)
                return row >= 0 && row < _fixedLayout.Length ? _fixedLayout[row] : LaneType.Safe;
            if (row < FirstGeneratedRow) return LaneType.Safe;
            while (_layout.Count <= row) AppendBlock();
            return _layout[row];
        }

        // Un bloque es un contenido (pasto, calle o vía) seguido siempre de una fila segura.
        // Se genera en orden, así el recorrido es igual en cada partida.
        private void AppendBlock()
        {
            if (_layout.Count < FirstGeneratedRow)
            {
                _layout.Add(LaneType.Safe);
                return;
            }
            int row = _layout.Count;
            LaneDifficulty difficulty = GetDifficulty(row);
            float safe = Mathf.Max(0f, _safeWeight);
            float road = Mathf.Max(0f, _roadWeight);
            float train = difficulty.TrainWeight;
            float total = safe + road + train;
            float value = RowValue(row, 0) * total;
            bool forceTrain = _maxBlocksWithoutTrain > 0 && train > 0f &&
                _blocksWithoutTrain >= _maxBlocksWithoutTrain;
            bool isTrain = forceTrain || (total > 0f && value >= safe + road);
            _blocksWithoutTrain = isTrain ? 0 : _blocksWithoutTrain + 1;
            if (isTrain) _layout.Add(LaneType.Train);
            else if (total > 0f && value >= safe)
            {
                int max = difficulty.MaxStreetWidth;
                int width = 1 + Mathf.Min((int)(RowValue(row, 8) * max), max - 1);
                for (int i = 0; i < width; i++) _layout.Add(LaneType.Road);
            }
            else _layout.Add(LaneType.Safe);
            _layout.Add(LaneType.Safe);
        }

        // Filas de calle seguidas forman una sola calle: misma cebra y mismo semáforo.
        public int GetStreetStart(int row)
        {
            while (GetLaneType(row - 1) == LaneType.Road) row--;
            return row;
        }

        public int GetStreetWidth(int streetStart)
        {
            int width = 0;
            while (GetLaneType(streetStart + width) == LaneType.Road) width++;
            return width;
        }

        // El puente usa la misma columna que tendría la cebra.
        public bool IsBridgeStreet(int streetStart) =>
            _difficulty != null && GetStreetWidth(streetStart) >= Mathf.Max(2, _bridgeMinWidth);

        public int GetCrosswalkColumn(int streetStart)
        {
            if (_fixedColumns != null)
                foreach (Vector2Int entry in _fixedColumns)
                    if (entry.x == streetStart) return Mathf.Clamp(entry.y, -HalfWidthCells, HalfWidthCells);
            int range = Mathf.Clamp(_crosswalkColumnRange, 0, HalfWidthCells);
            return Mathf.FloorToInt(RowValue(streetStart, 3) * (range * 2 + 1)) - range;
        }

        // Tiempo mínimo para que salga un vehículo que ya había rebasado la línea de alto.
        public float GetClearBeforeWalkTime(int streetStart, float passWidth)
        {
            float slowest = MinSpeed * GetDifficulty(streetStart).SpeedScale;
            float needed = (StopMargin + passWidth + VehicleLength) / slowest + 0.1f;
            return Mathf.Max(_clearBeforeWalkTime, needed);
        }

        // El tren entra y sale por los extremos de la vía visible: el centro recorre ± este valor.
        public float GetTrainTravelHalfDistance(float cellSize) => VisualHalfWidth * cellSize + TrainLength * 0.5f;

        // Cada vía arranca en un punto distinto, siempre con la barrera abierta.
        public float GetRailStartOffset(int row) => RowValue(row, 5) * GetRailOpenTime(row);

        private float GetRailOpenTime(int row) => Mathf.Max(0.5f, GetDifficulty(row).RailOpenTime);

        public float GetTrainSpeed(int row) => Mathf.Max(1f, GetDifficulty(row).TrainSpeed);

        // phaseTime son los segundos transcurridos dentro de la fase devuelta.
        public RailPhase GetRailPhase(int row, float time, float cellSize, out float phaseTime)
        {
            float open = GetRailOpenTime(row);
            float warning = Mathf.Max(0f, _railWarningTime);
            float closed = Mathf.Max(0.5f, _railClosedTime);
            float train = GetTrainTravelHalfDistance(cellSize) * 2f / GetTrainSpeed(row);
            float clear = Mathf.Max(0f, _railClearTime);
            phaseTime = Mathf.Repeat(time + GetRailStartOffset(row), open + warning + closed + train + clear);
            if (phaseTime < open) return RailPhase.Open;
            phaseTime -= open;
            if (phaseTime < warning) return RailPhase.Warning;
            phaseTime -= warning;
            if (phaseTime < closed) return RailPhase.Closed;
            phaseTime -= closed;
            if (phaseTime < train) return RailPhase.Train;
            phaseTime -= train;
            return RailPhase.Clearing;
        }

        public StreetPhase GetStreetPhase(int streetStart, float time, float passWidth) =>
            GetStreetPhase(streetStart, time, passWidth, out _);

        // El parpadeo ocurre dentro de la fase Walk: las reglas no lo distinguen del verde fijo.
        public bool IsGreenLampLit(int streetStart, float time, float passWidth)
        {
            if (GetStreetPhase(streetStart, time, passWidth, out float remaining) != StreetPhase.Walk) return false;
            float blink = Mathf.Max(0f, _walkBlinkTime);
            if (remaining > blink) return true;
            // Empieza apagado para que el aviso se note de inmediato.
            return ((int)((blink - remaining) / Mathf.Max(0.05f, _walkBlinkInterval)) & 1) == 1;
        }

        // remaining son los segundos que faltan para terminar la fase devuelta.
        private StreetPhase GetStreetPhase(int streetStart, float time, float passWidth, out float remaining)
        {
            float go = Mathf.Max(0.5f, _vehiclesGoTime);
            float before = GetClearBeforeWalkTime(streetStart, passWidth);
            float walk = Mathf.Max(0.5f, GetDifficulty(streetStart).WalkTime);
            float after = Mathf.Max(0f, _clearAfterWalkTime);
            // Cada calle arranca en un punto distinto, siempre con los vehículos circulando.
            float t = Mathf.Repeat(time + RowValue(streetStart, 4) * go, go + before + walk + after);
            StreetPhase phase;
            float end;
            if (t < go) { phase = StreetPhase.VehiclesGo; end = go; }
            else if (t < go + before) { phase = StreetPhase.ClearBeforeWalk; end = go + before; }
            else if (t < go + before + walk) { phase = StreetPhase.Walk; end = go + before + walk; }
            else { phase = StreetPhase.ClearAfterWalk; end = go + before + walk + after; }
            remaining = end - t;
            return phase;
        }
    }
}
