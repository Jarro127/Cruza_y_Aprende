using UnityEngine;

namespace CruzaYAprende
{
    // Dibuja barrera, luces y tren a partir del reloj común; no guarda temporizadores propios.
    public sealed class RailCrossingView : MonoBehaviour
    {
        [Header("Barrera (sin colisionador: se puede cometer la infracción)")]
        [SerializeField] private Transform _barriers;
        [SerializeField] private float _raisedHeight = 1.5f;
        [SerializeField] private float _loweredHeight = 0.35f;

        [Header("Luces: alternan dos posiciones, no dependen solo del color")]
        [SerializeField] private Renderer[] _lampsA;
        [SerializeField] private Renderer[] _lampsB;
        [SerializeField] private Material _lampOn;
        [SerializeField] private Material _lampOff;

        [Header("Tren: un solo objeto por carril")]
        [SerializeField] private Rigidbody _train;

        private LaneConfigSO _config;
        private PedestrianSignalClock _signals;
        private Vector3 _lanePosition;
        private float _travelHalf;
        private float _direction;
        private int _row;
        private int _litSide;

        public void Configure(int row, Vector3 lanePosition, float cellSize, LaneConfigSO config,
            PedestrianSignalClock signals)
        {
            _row = row;
            _lanePosition = lanePosition;
            _config = config;
            _signals = signals;
            _travelHalf = config.GetTrainTravelHalfDistance(cellSize);
            _direction = config.RowValue(row, 6) < 0.5f ? -1f : 1f;
            _train.gameObject.SetActive(false);
            // Obliga a repintar las luces al reutilizar el carril.
            _litSide = int.MinValue;
            Refresh();
        }

        public void Release()
        {
            _signals = null;
            _train.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_signals != null) Refresh();
        }

        private void FixedUpdate()
        {
            if (_signals == null) return;
            bool passing = _signals.GetRailPhase(_row, out float phaseTime) == RailPhase.Train;
            GameObject train = _train.gameObject;
            if (!passing)
            {
                if (train.activeSelf) train.SetActive(false);
                return;
            }
            float x = _direction * (phaseTime * _config.GetTrainSpeed(_row) - _travelHalf);
            Vector3 position = _lanePosition + Vector3.right * x;
            if (train.activeSelf)
            {
                _train.MovePosition(position);
                return;
            }
            // Se coloca antes de activarlo para que no barra desde su posición anterior.
            train.transform.position = position;
            train.SetActive(true);
            _train.position = position;
        }

        private void Refresh()
        {
            RailPhase phase = _signals.GetRailPhase(_row, out float phaseTime);
            ApplyBarrier(phase, phaseTime);
            ApplyLamps(phase);
        }

        // La barrera cuenta como abajo desde que empieza a bajar hasta que empieza a subir.
        private void ApplyBarrier(RailPhase phase, float phaseTime)
        {
            float lowered = 0f;
            if (phase == RailPhase.Closed) lowered = Mathf.Clamp01(phaseTime / _config.BarrierMoveTime);
            else if (phase > RailPhase.Closed) lowered = 1f;
            // Al arrancar la partida no hubo un cierre previo: no se anima la subida.
            else if (phase == RailPhase.Open && _signals.Time + _config.GetRailStartOffset(_row) > phaseTime + 0.5f)
                lowered = 1f - Mathf.Clamp01(phaseTime / _config.BarrierMoveTime);
            Vector3 position = _barriers.localPosition;
            position.y = Mathf.Lerp(_raisedHeight, _loweredHeight, lowered);
            _barriers.localPosition = position;
        }

        private void ApplyLamps(RailPhase phase)
        {
            int side = phase == RailPhase.Open ? -1 : (int)(_signals.Time / _config.WarningBlinkTime) % 2;
            if (side == _litSide) return;
            _litSide = side;
            foreach (Renderer lamp in _lampsA) lamp.sharedMaterial = side == 0 ? _lampOn : _lampOff;
            foreach (Renderer lamp in _lampsB) lamp.sharedMaterial = side == 1 ? _lampOn : _lampOff;
        }
    }
}
