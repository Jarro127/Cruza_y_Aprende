using System;
using System.Collections.Generic;
using UnityEngine;

namespace CruzaYAprende
{
    public sealed class VehicleSpawner : MonoBehaviour
    {
        private readonly List<Vehicle> _active = new List<Vehicle>();
        private ObjectPool<Vehicle> _pool;
        private LaneConfigSO _config;
        private Camera _camera;
        private Action<Vehicle> _returnVehicle;
        private PedestrianSignalClock _signals;
        private int _streetStart;
        // Medidos en el sentido de marcha, como Vehicle.Progress.
        private float _stopProgress;
        private float _exitProgress;
        private int _row;
        private float _rowZ;
        private float _speed;
        // Escala de la separación según la dificultad de la calle.
        private float _gapScale;
        private float _timer;
        private uint _randomState;
        private bool _configured;
        // Fila por la que pasa el vehículo de emergencia de su calle.
        private bool _emergencyLane;
        private float _emergencyDuration;
        private int _lastEmergency;

        public int ActiveCount => _active.Count;
        public int SpawnedTotal { get; private set; }
        public int ExitedTotal { get; private set; }
        public float LaneSpeed => _speed;

        private void Awake()
        {
            _returnVehicle = ReturnVehicle;
        }

        // Un vehículo en marcha que va hacia esa posición y está a menos de esa distancia.
        public bool HasVehicleApproaching(float x, float distance)
        {
            if (!_configured) return false;
            for (int i = 0; i < _active.Count; i++)
            {
                Vehicle vehicle = _active[i];
                float ahead = (x - vehicle.transform.position.x) * Mathf.Sign(_speed);
                if (vehicle.IsAdvancing && ahead > 0f && ahead <= distance) return true;
            }
            return false;
        }

        public void Configure(int row, float rowZ, LaneConfigSO config, ObjectPool<Vehicle> pool, Camera camera,
            PedestrianSignalClock signals, int streetStart, float passX, float passWidth, bool emergencyLane)
        {
            StopAndRelease();
            _row = row;
            _rowZ = rowZ;
            _config = config;
            _pool = pool;
            _camera = camera;
            _randomState = unchecked((uint)config.Seed ^ (uint)row * 0x9e3779b9u);
            // Todas las filas de una calle usan la dificultad de la primera, igual que el semáforo.
            LaneDifficulty difficulty = config.GetDifficulty(streetStart);
            _speed = Mathf.Lerp(config.MinSpeed, config.MaxSpeed, config.RowValue(row, 1)) * difficulty.SpeedScale;
            _gapScale = difficulty.GapScale;
            if (config.RowValue(row, 2) < 0.5f) _speed = -_speed;
            if (_active.Capacity < config.VehiclesPerLane) _active.Capacity = config.VehiclesPerLane;
            _signals = signals;
            _streetStart = streetStart;
            _emergencyLane = emergencyLane && signals != null;
            _emergencyDuration = config.GetEmergencyDuration(passWidth);
            _lastEmergency = int.MinValue;
            float direction = Mathf.Sign(_speed);
            float halfZone = (passWidth + config.VehicleLength) * 0.5f;
            _stopProgress = passX * direction - halfZone - config.StopMargin;
            _exitProgress = passX * direction + halfZone;
            _configured = true;
            GetBounds(out float left, out float right);
            float start = _speed > 0f ? left : right;
            float end = _speed > 0f ? right : left;
            int count = config.InitialVehiclesPerLane;
            float spacing = Mathf.Abs(end - start) / (count + 1);
            if (!IsReserved() && spacing >= config.VehicleLength + config.MinGap * _gapScale)
                // La lista va del primero al último de la fila: se crea antes el más adelantado.
                for (int i = count - 1; i >= 0; i--)
                {
                    float x = start + direction * spacing * (i + 1);
                    // Con el paso cerrado no puede aparecer ninguno sobre la cebra ni rebasando el alto.
                    float progress = x * direction;
                    if (MustStop() && progress > _stopProgress && progress < _exitProgress) continue;
                    SpawnAt(x, end);
                }
            _timer = NextDelay();
        }

        // Sin semáforo (avenida con puente) no hay línea de alto.
        private bool MustStop() => _signals != null && _signals.GetPhase(_streetStart) != StreetPhase.VehiclesGo;

        // Desde un poco antes de la sirena hasta que pasa la emergencia no entran autos normales.
        private bool IsReserved() =>
            _emergencyLane && _signals.GetEmergencyTime(_streetStart, out _) < _emergencyDuration;

        private void FixedUpdate()
        {
            if (!_configured) return;
            bool emergency = false;
            if (_emergencyLane)
            {
                float since = _signals.GetEmergencyTime(_streetStart, out int number);
                emergency = since >= 0f && since < _emergencyDuration;
                if (emergency && number != _lastEmergency) TrySpawnEmergency(since, number);
            }
            // El vehículo de emergencia y quienes van delante conservan la prisa hasta salir.
            int lastHurried = -1;
            for (int i = 0; i < _active.Count; i++)
                if (_active[i].IsEmergency) lastHurried = i;
            bool stop = MustStop();
            for (int i = 0; i < _active.Count; i++)
            {
                Vehicle vehicle = _active[i];
                // Durante la emergencia el carril entero avanza sin alto: los de delante le abren paso.
                bool hurried = emergency || i <= lastHurried;
                // Quien ya rebasó la línea de alto termina de pasar; los demás frenan en ella.
                float limit = stop && !hurried && vehicle.Progress <= _stopProgress + 0.001f
                    ? _stopProgress : float.PositiveInfinity;
                if (i > 0)
                    limit = Mathf.Min(limit, _active[i - 1].Progress - _config.VehicleLength - _config.QueueGap);
                int count = _active.Count;
                vehicle.Advance(limit, hurried ? _config.EmergencySpeed : Mathf.Abs(_speed));
                if (_active.Count < count)
                {
                    if (i <= lastHurried) lastHurried--;
                    i--;
                }
            }
        }

        // Aparece cuando, a su velocidad, puede llegar a la cebra en el momento previsto.
        private void TrySpawnEmergency(float since, int number)
        {
            GetBounds(out float left, out float right);
            float start = _speed > 0f ? left : right;
            float end = _speed > 0f ? right : left;
            float direction = Mathf.Sign(_speed);
            float arrival = _stopProgress + _config.StopMargin;
            float progress = arrival - (_config.EmergencyArrivalTime - since) * _config.EmergencySpeed;
            if (progress < start * direction) return;
            if (_active.Count > 0)
                progress = Mathf.Min(progress,
                    _active[_active.Count - 1].Progress - _config.VehicleLength - _config.QueueGap);
            // Ambulancia y patrulla se alternan.
            if (SpawnAt(progress * direction, end, true, number + _streetStart)) _lastEmergency = number;
        }

        private void Update()
        {
            if (!_configured || IsReserved()) return;
            _timer -= Time.deltaTime;
            if (_timer > 0f || _active.Count >= _config.VehiclesPerLane) return;
            GetBounds(out float left, out float right);
            float start = _speed > 0f ? left : right;
            float end = _speed > 0f ? right : left;
            // La fila puede llegar hasta la entrada: se mide desde el último.
            if (_active.Count > 0 && _active[_active.Count - 1].Progress - start * Mathf.Sign(_speed) <
                _config.VehicleLength + _config.MinGap * _gapScale) return;
            if (SpawnAt(start, end)) _timer = NextDelay();
        }

        private bool SpawnAt(float start, float end, bool emergency = false, int variant = 0)
        {
            if (!_pool.TryGet(out Vehicle vehicle)) return false;
            vehicle.Configure(_row, _rowZ, start, end, _speed, _camera,
                _config.ViewportMargin, _returnVehicle, emergency, variant);
            _active.Add(vehicle);
            SpawnedTotal++;
            return true;
        }

        private float NextDelay()
        {
            _randomState = unchecked(_randomState * 1664525u + 1013904223u);
            float value = (_randomState & 0x00ffffffu) / 16777216f;
            float gap = Mathf.Lerp(_config.MinGap, _config.MaxGap, value) * _gapScale;
            return (_config.VehicleLength + gap) / Mathf.Abs(_speed);
        }

        private void GetBounds(out float left, out float right)
        {
            Vector3 axis = _camera.transform.right;
            float extent = _camera.orthographicSize * _camera.aspect * (1f + 2f * _config.ViewportMargin);
            if (!_camera.orthographic || Mathf.Abs(axis.x) < 0.01f)
            {
                left = -_config.VisualHalfWidth;
                right = _config.VisualHalfWidth;
                return;
            }
            float center = _camera.transform.position.x -
                (axis.z * (_rowZ - _camera.transform.position.z) - axis.y * _camera.transform.position.y) / axis.x;
            extent /= Mathf.Abs(axis.x);
            left = center - extent;
            right = center + extent;
        }

        private void ReturnVehicle(Vehicle vehicle)
        {
            if (!_active.Remove(vehicle)) return;
            _pool.Release(vehicle);
            ExitedTotal++;
        }

        public void StopAndRelease()
        {
            _configured = false;
            while (_active.Count > 0)
            {
                int last = _active.Count - 1;
                Vehicle vehicle = _active[last];
                _active.RemoveAt(last);
                _pool.Release(vehicle);
            }
            _pool = null;
            _signals = null;
            _emergencyLane = false;
            _timer = 0f;
        }

        private void OnDisable()
        {
            StopAndRelease();
        }
    }
}
