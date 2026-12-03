using UnityEngine;

namespace CruzaYAprende
{
    // Paso del auto: líneas de alto y semáforo vehicular o señal de ALTO. Solo dibuja.
    public sealed class DriverCrossingView : MonoBehaviour
    {
        [SerializeField] private Transform _root;
        [Tooltip("Línea de alto en el borde trasero (primera fila) y delantero (última fila).")]
        [SerializeField] private GameObject _lineBack;
        [SerializeField] private GameObject _lineFront;
        [SerializeField] private GameObject _signal;
        [SerializeField] private GameObject _stopSign;
        [SerializeField] private Renderer _redLamp;
        [SerializeField] private Renderer _greenLamp;
        [SerializeField] private Material _redOn;
        [SerializeField] private Material _greenOn;
        [SerializeField] private Material _off;

        private bool _walk;
        private bool _greenLit;

        public void Hide() => _root.gameObject.SetActive(false);

        public void Configure(float localX, bool isStop, bool firstRow, bool lastRow, bool walk, bool greenLit)
        {
            _root.gameObject.SetActive(true);
            Vector3 position = _root.localPosition;
            position.x = localX;
            _root.localPosition = position;
            _lineBack.SetActive(firstRow);
            _lineFront.SetActive(lastRow);
            // Una sola señal por calle.
            _signal.SetActive(firstRow && !isStop);
            _stopSign.SetActive(firstRow && isStop);
            Apply(walk, greenLit);
        }

        public void SetSignal(bool walk, bool greenLit)
        {
            if (walk != _walk || greenLit != _greenLit) Apply(walk, greenLit);
        }

        private void Apply(bool walk, bool greenLit)
        {
            _walk = walk;
            _greenLit = greenLit;
            _redLamp.sharedMaterial = walk ? _off : _redOn;
            _greenLamp.sharedMaterial = greenLit ? _greenOn : _off;
        }
    }
}
