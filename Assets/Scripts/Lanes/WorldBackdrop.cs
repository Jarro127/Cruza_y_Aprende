using UnityEngine;

namespace CruzaYAprende
{
    // Suelo bajo los carriles que tapa el vacío delante y detrás de la ventana generada.
    public sealed class WorldBackdrop : MonoBehaviour
    {
        [SerializeField] private IsometricFollowCamera _camera;

        // Es de un solo color: puede saltar con el ancla de la cámara sin que se note.
        private void LateUpdate()
        {
            Vector3 position = transform.position;
            position.z = _camera.FurthestForwardZ;
            transform.position = position;
        }
    }
}
