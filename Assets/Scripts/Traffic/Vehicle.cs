using System;
using UnityEngine;

namespace CruzaYAprende
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class Vehicle : MonoBehaviour, IPoolable
    {
        [Tooltip("Cada hijo es un modelo distinto; solo se muestra uno.")]
        [SerializeField] private Transform _models;
        [Tooltip("Ambulancia y patrulla con sus luces; solo para emergencias.")]
        [SerializeField] private Transform _emergencyModels;

        private Rigidbody _body;
        private Camera _camera;
        private Action<Vehicle> _returnToPool;
        private float _startX;
        private float _endX;
        private float _rowZ;
        private float _viewportMargin;
        private bool _configured;

        public float Speed { get; private set; }
        public float DistanceTravelled { get; private set; }
        public int Row { get; private set; }
        public bool IsEmergency { get; private set; }
        // Falso mientras espera en la línea de alto o en la fila.
        public bool IsAdvancing { get; private set; }

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
        }

        public void Configure(int row, float rowZ, float startX, float endX, float speed,
            Camera camera, float viewportMargin, Action<Vehicle> returnToPool,
            bool emergency = false, int variant = 0)
        {
            if (_body == null) _body = GetComponent<Rigidbody>();
            Row = row;
            _rowZ = rowZ;
            _startX = startX;
            _endX = endX;
            Speed = speed;
            _camera = camera;
            _viewportMargin = viewportMargin;
            _returnToPool = returnToPool;
            DistanceTravelled = 0f;
            // Con interpolación, Rigidbody.position solo se aplica en el siguiente paso de física:
            // el auto se veía un cuadro en su posición vieja (el origen, donde nace el jugador).
            // Mover también el Transform lo teletransporta ya y reinicia la interpolación.
            Vector3 spawn = new Vector3(startX, 0f, rowZ);
            transform.position = spawn;
            _body.position = spawn;
            IsEmergency = emergency;
            ShowModel(speed, emergency, variant);
            _configured = true;
        }

        private void ShowModel(float speed, bool emergency, int variant)
        {
            bool useEmergency = emergency && _emergencyModels != null && _emergencyModels.childCount > 0;
            if (_emergencyModels != null) _emergencyModels.gameObject.SetActive(useEmergency);
            if (_models != null) _models.gameObject.SetActive(!useEmergency);
            Transform set = useEmergency ? _emergencyModels : _models;
            if (set == null || set.childCount == 0) return;
            // Los modelos miran hacia +Z y los carriles corren sobre X.
            set.localRotation = Quaternion.Euler(0f, speed > 0f ? 90f : -90f, 0f);
            int count = set.childCount;
            int chosen = useEmergency ? (variant % count + count) % count : UnityEngine.Random.Range(0, count);
            for (int i = 0; i < count; i++)
                set.GetChild(i).gameObject.SetActive(i == chosen);
        }

        // Posición medida en el sentido de marcha: siempre crece al avanzar.
        public float Progress => _startX * Mathf.Sign(Speed) + DistanceTravelled;

        // Lo mueve el spawner, en orden de fila. No retrocede aunque el límite quede atrás.
        // moveSpeed es la rapidez de este paso: en una emergencia el carril va más rápido.
        public void Advance(float maxProgress, float moveSpeed)
        {
            if (!_configured) return;
            float step = Mathf.Min(moveSpeed * Time.fixedDeltaTime, maxProgress - Progress);
            DistanceTravelled += Mathf.Max(0f, step);
            IsAdvancing = step > 0.0001f;
            float x = _startX + Mathf.Sign(Speed) * DistanceTravelled;
            Vector3 position = new Vector3(x, 0f, _rowZ);
            if (DistanceTravelled >= Mathf.Abs(_endX - _startX))
            {
                float viewportX = _camera.WorldToViewportPoint(position).x;
                bool right = Speed * _camera.transform.right.x > 0f;
                if (right ? viewportX > 1f + _viewportMargin : viewportX < -_viewportMargin)
                {
                    _returnToPool(this);
                    return;
                }
            }
            _body.MovePosition(position);
        }

        public void OnPoolGet()
        {
            _configured = false;
            Speed = 0f;
            DistanceTravelled = 0f;
            Row = 0;
            IsAdvancing = false;
            IsEmergency = false;
            _camera = null;
            _returnToPool = null;
        }

        public void OnPoolRelease()
        {
            OnPoolGet();
        }
    }
}
