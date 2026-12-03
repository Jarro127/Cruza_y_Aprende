using UnityEngine;

namespace CruzaYAprende
{
    // Unidades de juego, no valores legales.
    [CreateAssetMenu(fileName = "Driver_Default", menuName = "Cruza y Aprende/Conductor")]
    public sealed class DriverConfigSO : ScriptableObject
    {
        [Header("Alto total")]
        // TODO-REGLA: verificar cómo define el reglamento el alto total; la duración es solo de juego.
        [Tooltip("Segundos seguidos con el freno presionado, en la casilla previa, para completar el alto.")]
        [SerializeField, Min(0.1f)] private float _stopHoldTime = 1f;

        [Header("Calles")]
        [Tooltip("Proporción de calles con ALTO; las demás tienen semáforo.")]
        [SerializeField, Range(0f, 1f)] private float _stopStreetShare = 0.5f;
        [Tooltip("Las calles más anchas siempre tienen semáforo: en un ALTO el tráfico no se detiene.")]
        [SerializeField, Min(1)] private int _maxStopStreetWidth = 2;

        [Header("Auto")]
        [Tooltip("Multiplica la altura del salto del peatón.")]
        [SerializeField, Range(0f, 1f)] private float _hopScale = 0.2f;

        [Header("Avenida del auto")]
        [Tooltip("Columna del carril izquierdo; el derecho es la siguiente.")]
        [SerializeField] private int _avenueFirstColumn = 0;

        [Header("Cámara")]
        [Tooltip("Posición relativa al punto que mira: más detrás que la del peatón.")]
        [SerializeField] private Vector3 _cameraOffset = new Vector3(3.5f, 12f, -11f);
        [SerializeField, Min(1f)] private float _cameraSize = 7f;
        [Tooltip("Filas por delante del auto hacia las que mira la cámara.")]
        [SerializeField, Min(0f)] private float _cameraLookAhead = 2.25f;

        // El arte y la zona de alto del tráfico se arman para este número de carriles.
        public const int AvenueLanes = 2;

        public int AvenueFirstColumn => _avenueFirstColumn;
        // En casillas: queda entre los dos carriles.
        public float AvenueCenter => _avenueFirstColumn + (AvenueLanes - 1) * 0.5f;
        public bool IsAvenueColumn(int column) =>
            column >= _avenueFirstColumn && column < _avenueFirstColumn + AvenueLanes;
        public Vector3 CameraOffset => _cameraOffset;
        public float CameraSize => Mathf.Max(1f, _cameraSize);
        public float CameraLookAhead => Mathf.Max(0f, _cameraLookAhead);

        public float StopHoldTime => Mathf.Max(0.1f, _stopHoldTime);
        public float HopScale => _hopScale;

        // Depende solo de la fila: el recorrido es igual en cada partida.
        public bool IsStopStreet(LaneConfigSO lanes, int streetStart) =>
            lanes.GetStreetWidth(streetStart) <= Mathf.Max(1, _maxStopStreetWidth) &&
            lanes.RowValue(streetStart, 9) < _stopStreetShare;
    }
}
