namespace CruzaYAprende
{
    // Una infracción de la partida con la situación en que ocurrió; alimenta la pantalla final.
    public readonly struct InfractionRecord
    {
        public TrafficRuleSO Rule { get; }
        public CrossingContext Context { get; }
        // Contada desde la salida, igual que el puntaje.
        public int Row { get; }

        public InfractionRecord(TrafficRuleSO rule, in CrossingContext context, int row)
        {
            Rule = rule;
            Context = context;
            Row = row;
        }
    }
}
