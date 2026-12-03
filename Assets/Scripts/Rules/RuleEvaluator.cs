namespace CruzaYAprende
{
    public static class RuleEvaluator
    {
        // Como máximo una infracción por entrada.
        public static bool TryGetViolation(in CrossingContext context, out RuleKind violated)
        {
            if (context.Type == CrossingType.Rail)
            {
                violated = RuleKind.RailBarrier;
                return context.BarrierDown;
            }

            if (context.Type == CrossingType.StopStreet)
            {
                violated = RuleKind.StopSign;
                return !context.Stopped;
            }

            // La avenida solo se cruza por el puente: no hay cebra ni semáforo que evaluar.
            if (context.Type == CrossingType.Avenue)
            {
                violated = RuleKind.PedestrianBridge;
                return !context.OnBridge;
            }

            // Fuera de la cebra el semáforo peatonal no aplica: se reporta solo la cebra.
            if (!context.OnCrosswalk)
            {
                violated = RuleKind.Crosswalk;
                return true;
            }

            // Con la sirena sonando hay que ceder el paso aunque el semáforo esté en verde.
            if (context.Emergency)
            {
                violated = RuleKind.EmergencyYield;
                return true;
            }

            violated = RuleKind.TrafficLight;
            return context.SignalRed;
        }
    }
}
