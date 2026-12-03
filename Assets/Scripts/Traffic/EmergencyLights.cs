using UnityEngine;

namespace CruzaYAprende
{
    // Torreta de bloques: roja y azul se alternan. Con timeScale 0 se congela.
    public sealed class EmergencyLights : MonoBehaviour
    {
        [SerializeField] private Renderer _redLamp;
        [SerializeField] private Renderer _blueLamp;
        [SerializeField] private Material _redOn;
        [SerializeField] private Material _blueOn;
        [SerializeField] private Material _off;
        [SerializeField, Min(0.05f)] private float _blinkInterval = 0.18f;

        private int _shown = -1;

        // Al reutilizarse desde el pool se vuelve a aplicar el estado.
        private void OnEnable() => _shown = -1;

        private void Update()
        {
            int step = (int)(Time.time / _blinkInterval) & 1;
            if (step == _shown) return;
            _shown = step;
            _redLamp.sharedMaterial = step == 0 ? _redOn : _off;
            _blueLamp.sharedMaterial = step == 1 ? _blueOn : _off;
        }
    }
}
