using UnityEngine;

namespace CruzaYAprende
{
    // Ajustes de los efectos del modo Peatón (tarea 21). Solo cambian lo que se ve.
    [CreateAssetMenu(fileName = "Polish_Default", menuName = "Cruza y Aprende/Pulido")]
    public sealed class PolishConfigSO : ScriptableObject
    {
        [Header("Salto")]
        [SerializeField, Range(0f, 0.5f)] private float _jumpStretch = 0.18f;
        [SerializeField, Range(0f, 0.5f)] private float _landSquash = 0.24f;
        [SerializeField, Min(0.01f)] private float _landDuration = 0.14f;
        [SerializeField, Min(0)] private int _dustCount = 7;

        [Header("Choque (tiempo real: la partida se detiene al chocar)")]
        [SerializeField, Min(0.01f)] private float _shakeDuration = 0.35f;
        [Tooltip("Desplazamiento máximo de la cámara, en unidades.")]
        [SerializeField, Min(0f)] private float _shakeAmplitude = 0.28f;
        [SerializeField, Min(0.1f)] private float _shakeFrequency = 14f;
        [SerializeField, Min(0.01f)] private float _flashDuration = 0.4f;
        [SerializeField] private Color _flashColor = new Color(0.9f, 0.1f, 0.08f, 0.45f);

        [Header("Consejos")]
        [SerializeField, Min(0.5f)] private float _tipDuration = 6f;
        [Tooltip("Filas por delante del jugador que activan el consejo.")]
        [SerializeField, Min(1)] private int _tipRows = 2;

        [Header("Flecha del puente")]
        [Tooltip("Recorrido del vaivén, en casillas.")]
        [SerializeField, Min(0f)] private float _arrowBob = 0.14f;
        [SerializeField, Min(0.1f)] private float _arrowPeriod = 1f;

        public float JumpStretch => _jumpStretch;
        public float LandSquash => _landSquash;
        public float LandDuration => _landDuration;
        public int DustCount => _dustCount;
        public float ShakeDuration => _shakeDuration;
        public float ShakeAmplitude => _shakeAmplitude;
        public float ShakeFrequency => _shakeFrequency;
        public float FlashDuration => _flashDuration;
        public Color FlashColor => _flashColor;
        public float TipDuration => _tipDuration;
        public int TipRows => _tipRows;
        public float ArrowBob => _arrowBob;
        public float ArrowPeriod => _arrowPeriod;
    }
}
