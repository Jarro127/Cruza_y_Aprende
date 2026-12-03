using UnityEngine;

namespace CruzaYAprende
{
    // Vaivén vertical de la flecha que marca la entrada del puente.
    public sealed class BobbingArrow : MonoBehaviour
    {
        [SerializeField] private PolishConfigSO _config;
        [Tooltip("Tamaño de una casilla, para convertir el recorrido.")]
        [SerializeField, Min(0.01f)] private float _cellSize = 1f;

        private Vector3 _rest;

        private void Awake() => _rest = transform.localPosition;

        // Tiempo de juego: se detiene con la pausa.
        private void Update()
        {
            float wave = Mathf.Sin(Time.time / _config.ArrowPeriod * Mathf.PI * 2f);
            transform.localPosition = _rest + Vector3.up * (wave * _config.ArrowBob * _cellSize);
        }
    }
}
