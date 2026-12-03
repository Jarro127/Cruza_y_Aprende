using UnityEngine;

namespace CruzaYAprende
{
    [RequireComponent(typeof(Camera))]
    public sealed class IsometricFollowCamera : MonoBehaviour
    {
        [Header("Objetivo y encuadre")]
        [SerializeField] private GridMovement _target;
        [SerializeField] private Vector3 _offset = new Vector3(10f, 14f, -10f);
        [SerializeField, Min(0.01f)] private float _smoothTime = 0.18f;
        [SerializeField, Min(0.1f)] private float _orthographicSize = 8f;

        private Camera _camera;
        private Vector3 _anchor;
        private Vector3 _velocity;
        // La sacudida se suma aparte para no alterar el suavizado del seguimiento.
        private Vector3 _followPosition;
        private Vector2 _shake;

        // Encuadre fijo en una columna (modo Conductor); sin él se sigue al objetivo.
        private bool _fixedColumn;
        private float _column;
        private float _lookAhead;

        public float FurthestForwardZ => _anchor.z;

        // column y lookAhead van en casillas. Llamar antes de ResetFollow.
        public void SetFraming(Vector3 offset, float orthographicSize, float column, float lookAhead)
        {
            _offset = offset;
            _orthographicSize = orthographicSize;
            _fixedColumn = true;
            _column = column;
            _lookAhead = lookAhead;
            GetComponent<Camera>().orthographicSize = orthographicSize;
        }

        private Vector3 Focus()
        {
            Vector3 focus = _target.WorldCellPosition;
            if (!_fixedColumn) return focus;
            float cell = _target.Config.CellSize;
            focus.x = _target.CellToWorld(Vector2Int.zero).x + _column * cell;
            focus.z += _lookAhead * cell;
            return focus;
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = _orthographicSize;
        }

        private void Start()
        {
            ResetFollow();
        }

        public void ResetFollow()
        {
            _anchor = Focus();
            _velocity = Vector3.zero;
            _followPosition = _anchor + _offset;
            _shake = Vector2.zero;
            transform.position = _followPosition;
            transform.rotation = Quaternion.LookRotation(-_offset, Vector3.up);
        }

        // Desplazamiento en el plano de la pantalla; en cero la cámara vuelve a su sitio.
        public void SetShake(Vector2 offset) => _shake = offset;

        private void LateUpdate()
        {
            // Esperar ante una señal no cambia el ancla ni genera muerte.
            _anchor.z = Mathf.Max(_anchor.z, Focus().z);
            _followPosition = Vector3.SmoothDamp(_followPosition, _anchor + _offset,
                ref _velocity, Mathf.Max(0.01f, _smoothTime), Mathf.Infinity, Time.deltaTime);
            transform.position = _followPosition + transform.right * _shake.x + transform.up * _shake.y;
        }
    }
}
