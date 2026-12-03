using System;
using UnityEngine;

namespace CruzaYAprende
{
    public sealed class EventBus : MonoBehaviour
    {
        public event Action<InfractionEvent> OnInfraction;
        public event Action<ScoreChangedEvent> OnScoreChanged;
        public event Action<LivesChangedEvent> OnLivesChanged;
        public event Action<PlayerDiedEvent> OnPlayerDied;
        public event Action<SessionStateChangedEvent> OnStateChanged;
        public event Action<LaneGeneratedEvent> OnLaneGenerated;

        public void PublishInfraction(TrafficRuleSO rule) => OnInfraction?.Invoke(new InfractionEvent(rule));
        public void PublishScoreChanged(int score) => OnScoreChanged?.Invoke(new ScoreChangedEvent(score));
        public void PublishLivesChanged(int lives) => OnLivesChanged?.Invoke(new LivesChangedEvent(lives));
        public void PublishPlayerDied(int score) => OnPlayerDied?.Invoke(new PlayerDiedEvent(score));
        public void PublishStateChanged(GameSessionState state) => OnStateChanged?.Invoke(new SessionStateChangedEvent(state));
        public void PublishLaneGenerated(LaneSegment lane) => OnLaneGenerated?.Invoke(new LaneGeneratedEvent(lane.Row, lane.Type));
    }
}
