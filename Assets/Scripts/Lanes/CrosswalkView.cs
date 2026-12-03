using UnityEngine;

namespace CruzaYAprende
{
    // Solo dibuja: la fase la decide el reloj de semáforos.
    public sealed class CrosswalkView : MonoBehaviour
    {
        [SerializeField] private Transform _root;
        [SerializeField] private GameObject _signal;
        // La posición (arriba rojo, abajo verde) distingue la señal además del color.
        [SerializeField] private Renderer _redLamp;
        [SerializeField] private Renderer _greenLamp;
        [SerializeField] private Material _redOn;
        [SerializeField] private Material _greenOn;
        [SerializeField] private Material _off;

        private bool _walk;
        private bool _greenLit;

        public void Configure(bool visible, float localX, bool showSignal, bool walk, bool greenLit)
        {
            // En las avenidas con puente no hay cebra ni semáforo.
            _root.gameObject.SetActive(visible);
            Vector3 position = _root.localPosition;
            position.x = localX;
            _root.localPosition = position;
            // Un solo poste por calle, aunque tenga dos filas.
            _signal.SetActive(showSignal);
            Apply(walk, greenLit);
        }

        public void SetSignal(bool walk, bool greenLit)
        {
            if (walk != _walk || greenLit != _greenLit) Apply(walk, greenLit);
        }

        // El rojo sigue apagado mientras el verde parpadea.
        private void Apply(bool walk, bool greenLit)
        {
            _walk = walk;
            _greenLit = greenLit;
            _redLamp.sharedMaterial = walk ? _off : _redOn;
            _greenLamp.sharedMaterial = greenLit ? _greenOn : _off;
        }
    }
}
