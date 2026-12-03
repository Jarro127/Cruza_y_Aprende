namespace CruzaYAprende
{
    public enum CrossingType { Street, Rail, Avenue, StopStreet }

    // Foto de la situación en el instante de entrar: lo que cambie después no cuenta.
    public readonly struct CrossingContext
    {
        public CrossingType Type { get; }
        public bool OnCrosswalk { get; }
        public bool SignalRed { get; }
        public bool BarrierDown { get; }
        public bool OnBridge { get; }

        public bool Stopped { get; }
        // Sonaba la sirena de un vehículo de emergencia que aún no pasaba.
        public bool Emergency { get; }

        private CrossingContext(CrossingType type, bool onCrosswalk, bool signalRed, bool barrierDown,
            bool onBridge = false, bool stopped = false, bool emergency = false)
        {
            Emergency = emergency;
            Stopped = stopped;
            OnBridge = onBridge;
            Type = type;
            OnCrosswalk = onCrosswalk;
            SignalRed = signalRed;
            BarrierDown = barrierDown;
        }

        public static CrossingContext Street(bool onCrosswalk, bool signalRed, bool emergency) =>
            new CrossingContext(CrossingType.Street, onCrosswalk, signalRed, false, false, false, emergency);

        public static CrossingContext Avenue(bool onBridge) =>
            new CrossingContext(CrossingType.Avenue, false, false, false, onBridge);

        // Solo modo Conductor: calle con señal de ALTO.
        public static CrossingContext StopStreet(bool stopped) =>
            new CrossingContext(CrossingType.StopStreet, true, false, false, false, stopped);

        public static CrossingContext Rail(bool barrierDown) =>
            new CrossingContext(CrossingType.Rail, false, false, barrierDown);
    }
}
