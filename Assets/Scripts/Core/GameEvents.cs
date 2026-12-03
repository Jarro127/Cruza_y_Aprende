namespace CruzaYAprende
{
    public enum GameSessionState { Booting, Playing, Hit, Paused, GameOver, Lesson }

    public readonly struct InfractionEvent
    {
        public TrafficRuleSO Rule { get; }
        public InfractionEvent(TrafficRuleSO rule) { Rule = rule; }
    }

    public readonly struct ScoreChangedEvent
    {
        public int Score { get; }
        public ScoreChangedEvent(int score) { Score = score; }
    }

    public readonly struct LivesChangedEvent
    {
        public int Lives { get; }
        public LivesChangedEvent(int lives) { Lives = lives; }
    }

    public readonly struct PlayerDiedEvent
    {
        public int Score { get; }
        public PlayerDiedEvent(int score) { Score = score; }
    }

    public readonly struct SessionStateChangedEvent
    {
        public GameSessionState State { get; }
        public SessionStateChangedEvent(GameSessionState state) { State = state; }
    }

    public readonly struct LaneGeneratedEvent
    {
        public int Row { get; }
        public LaneType Type { get; }
        public LaneGeneratedEvent(int row, LaneType type) { Row = row; Type = type; }
    }
}
