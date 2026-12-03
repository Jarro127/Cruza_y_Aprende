using UnityEngine;

namespace CruzaYAprende
{
    [CreateAssetMenu(fileName = "Grid_Default", menuName = "Cruza y Aprende/Cuadrícula")]
    public sealed class GridConfigSO : ScriptableObject
    {
        [Header("Movimiento")]
        [SerializeField, Min(0.01f)] private float _cellSize = 1f;
        [SerializeField, Min(0.01f)] private float _moveDuration = 0.14f;
        [SerializeField, Min(0f)] private float _hopHeight = 0.22f;
        [SerializeField] private Vector2Int _minCell = new Vector2Int(-5, -5);
        [SerializeField] private Vector2Int _maxCell = new Vector2Int(5, 5);

        [Header("Volumen libre requerido")]
        [Tooltip("Altura del centro del volumen sobre el suelo; no incluye el salto visual.")]
        [SerializeField] private Vector3 _obstacleCenter = new Vector3(0f, 0.45f, 0f);
        [SerializeField] private Vector3 _obstacleHalfExtents = new Vector3(0.3f, 0.4f, 0.3f);
        [SerializeField] private LayerMask _obstacleMask = ~0;
        [SerializeField, Min(1)] private int _queryCapacity = 16;

        public float CellSize => Mathf.Max(0.01f, _cellSize);
        public float MoveDuration => Mathf.Max(0.01f, _moveDuration);
        public float HopHeight => Mathf.Max(0f, _hopHeight);
        public Vector3 ObstacleCenter => _obstacleCenter;
        public Vector3 ObstacleHalfExtents => _obstacleHalfExtents;
        public LayerMask ObstacleMask => _obstacleMask;
        public int QueryCapacity => Mathf.Max(1, _queryCapacity);

        public bool Contains(Vector2Int cell)
        {
            return cell.x >= _minCell.x && cell.x <= _maxCell.x &&
                   cell.y >= _minCell.y && cell.y <= _maxCell.y;
        }
    }
}
