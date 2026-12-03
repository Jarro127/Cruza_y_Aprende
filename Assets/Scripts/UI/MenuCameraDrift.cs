using UnityEngine;

namespace CruzaYAprende
{
    // Vaivén lento de la cámara de la portada. No avanza: así el mundo no necesita generar más filas.
    public sealed class MenuCameraDrift : MonoBehaviour
    {
        [SerializeField] private UIStyleSO _style;

        private Vector3 _origin;
        private float _time;

        private void Awake() => _origin = transform.position;

        private void LateUpdate()
        {
            _time += Time.deltaTime;
            float angle = _time * Mathf.PI * 2f / _style.MenuDriftPeriod;
            // El lateral va a la mitad de ritmo para que el recorrido no sea una línea.
            transform.position = _origin + new Vector3(Mathf.Sin(angle * 0.5f) * _style.MenuDriftSide, 0f,
                Mathf.Sin(angle) * _style.MenuDriftForward);
        }
    }
}
