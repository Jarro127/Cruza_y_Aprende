using UnityEngine;

namespace CruzaYAprende
{
    // Gira el modelo hacia donde salta. Solo es visual: no cambia el colisionador.
    [RequireComponent(typeof(GridMovement))]
    public sealed class PlayerFacing : MonoBehaviour
    {
        [SerializeField] private Transform _visual;

        private GridMovement _movement;

        private void Awake() => _movement = GetComponent<GridMovement>();

        private void OnEnable()
        {
            _movement.OnMoveStarted += Face;
            _movement.OnPlaced += FaceForward;
        }

        private void OnDisable()
        {
            _movement.OnMoveStarted -= Face;
            _movement.OnPlaced -= FaceForward;
        }

        private void Face(Vector2Int destination)
        {
            Vector2Int step = destination - _movement.Cell;
            if (step != Vector2Int.zero)
                _visual.localRotation = Quaternion.LookRotation(new Vector3(step.x, 0f, step.y), Vector3.up);
        }

        private void FaceForward() => _visual.localRotation = Quaternion.identity;
    }
}
