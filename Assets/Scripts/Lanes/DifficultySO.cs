using UnityEngine;

namespace CruzaYAprende
{
    // Valores de dificultad de un punto del recorrido.
    public readonly struct LaneDifficulty
    {
        public float SpeedScale { get; }
        public float GapScale { get; }
        public float WalkTime { get; }
        public float RailOpenTime { get; }
        public float TrainSpeed { get; }
        public float TrainWeight { get; }
        public int MaxStreetWidth { get; }

        public LaneDifficulty(float speedScale, float gapScale, float walkTime, float railOpenTime,
            float trainSpeed, float trainWeight, int maxStreetWidth)
        {
            SpeedScale = speedScale;
            GapScale = gapScale;
            WalkTime = walkTime;
            RailOpenTime = railOpenTime;
            TrainSpeed = trainSpeed;
            TrainWeight = trainWeight;
            MaxStreetWidth = maxStreetWidth;
        }
    }

    // Unidades de juego, no valores legales. En cada curva el eje X es la fila.
    [CreateAssetMenu(fileName = "Difficulty_Default", menuName = "Cruza y Aprende/Dificultad")]
    public sealed class DifficultySO : ScriptableObject
    {
        [Header("Zonas")]
        [Tooltip("Filas por zona. La dificultad solo cambia al empezar una zona.")]
        [SerializeField, Min(5)] private int _zoneLength = 20;
        [Tooltip("Segundos que permanece el aviso de zona nueva.")]
        [SerializeField, Min(0.5f)] private float _noticeTime = 2.5f;

        [Header("Tráfico (multiplicadores sobre Carriles)")]
        [SerializeField] private AnimationCurve _speedScale = AnimationCurve.Linear(0f, 1f, 100f, 1.4f);
        [SerializeField] private AnimationCurve _gapScale = AnimationCurve.Linear(0f, 1f, 100f, 0.7f);

        [Header("Señales y tren (reemplazan el valor de Carriles)")]
        [SerializeField] private AnimationCurve _walkTime = AnimationCurve.Linear(0f, 4f, 100f, 3f);
        [SerializeField] private AnimationCurve _railOpenTime = AnimationCurve.Linear(0f, 6f, 100f, 4f);
        [SerializeField] private AnimationCurve _trainSpeed = AnimationCurve.Linear(0f, 14f, 100f, 18f);
        [SerializeField] private AnimationCurve _trainWeight = AnimationCurve.Linear(0f, 0.15f, 100f, 0.25f);

        [Header("Ancho de calles")]
        [Tooltip("Filas máximas de una calle. El valor se redondea hacia abajo.")]
        [SerializeField] private AnimationCurve _maxStreetWidth = new AnimationCurve(
            new Keyframe(0f, 2f, 0f, 0f), new Keyframe(39f, 2f, 0f, 0f),
            new Keyframe(40f, 3f, 0f, 0f), new Keyframe(100f, 3f, 0f, 0f));

        public float NoticeTime => Mathf.Max(0.5f, _noticeTime);

        private int ZoneLength => Mathf.Max(5, _zoneLength);

        // La primera zona es la 1.
        public int GetZone(int row) => Mathf.Max(0, row) / ZoneLength + 1;

        public LaneDifficulty Sample(int row)
        {
            float x = (GetZone(row) - 1) * ZoneLength;
            return new LaneDifficulty(
                Mathf.Max(0.1f, _speedScale.Evaluate(x)),
                Mathf.Max(0.1f, _gapScale.Evaluate(x)),
                Mathf.Max(0.5f, _walkTime.Evaluate(x)),
                Mathf.Max(0.5f, _railOpenTime.Evaluate(x)),
                Mathf.Max(1f, _trainSpeed.Evaluate(x)),
                Mathf.Max(0f, _trainWeight.Evaluate(x)),
                Mathf.Max(1, Mathf.FloorToInt(_maxStreetWidth.Evaluate(x) + 0.001f)));
        }
    }
}
