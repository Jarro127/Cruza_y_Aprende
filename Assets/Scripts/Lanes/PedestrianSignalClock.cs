namespace CruzaYAprende
{
    // Solo en la fase Walk el semáforo peatonal está en verde; en las demás está en rojo.
    public enum StreetPhase { VehiclesGo, ClearBeforeWalk, Walk, ClearAfterWalk }

    // La barrera está abajo desde Closed en adelante.
    public enum RailPhase { Open, Warning, Closed, Train, Clearing }

    // Reloj común: las filas de una misma calle quedan sincronizadas aunque se generen en momentos distintos.
    // También rige las vías del tren, así pausa y reinicio afectan a todo por igual.
    public sealed class PedestrianSignalClock
    {
        private readonly LaneConfigSO _config;
        private readonly float _cellSize;
        // Ancho del paso que cruza cada calle: una casilla, o la avenida del auto.
        private readonly float _passWidth;

        public float Time { get; private set; }

        public PedestrianSignalClock(LaneConfigSO config, float cellSize, float passWidth)
        {
            _passWidth = passWidth;
            _config = config;
            _cellSize = cellSize;
        }

        public void Advance(float delta) => Time += delta;
        public void Reset() => Time = 0f;
        public StreetPhase GetPhase(int streetStart) => _config.GetStreetPhase(streetStart, Time, _passWidth);
        public bool IsGreenLampLit(int streetStart) => _config.IsGreenLampLit(streetStart, Time, _passWidth);
        public float GetEmergencyTime(int streetStart, out int number) =>
            _config.GetEmergencyTime(streetStart, Time, _passWidth, out number);

        public bool IsEmergencyActive(int streetStart)
        {
            float since = GetEmergencyTime(streetStart, out _);
            return since >= 0f && since < _config.GetEmergencyDuration(_passWidth);
        }

        public RailPhase GetRailPhase(int row, out float phaseTime) =>
            _config.GetRailPhase(row, Time, _cellSize, out phaseTime);
    }
}
