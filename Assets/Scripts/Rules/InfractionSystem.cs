using System.Collections.Generic;
using UnityEngine;

namespace CruzaYAprende
{
    public sealed class InfractionSystem : MonoBehaviour
    {
        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private CountryPackSO _country;

        // Sin fila indicada (simulaciones de prueba) se usa la más lejana alcanzada.
        private const int CurrentRow = int.MinValue;

        private readonly List<InfractionRecord> _history = new List<InfractionRecord>(8);

        // Registro de la partida en curso, en orden; lo usa la pantalla final.
        public IReadOnlyList<InfractionRecord> History => _history;

        private void OnEnable() => _events.OnStateChanged += OnStateChanged;
        private void OnDisable() => _events.OnStateChanged -= OnStateChanged;

        private void OnStateChanged(SessionStateChangedEvent value)
        {
            if (value.State == GameSessionState.Booting) _history.Clear();
        }

        // Llamar una sola vez, en el momento de entrar al cruce.
        public bool EvaluateEntry(in CrossingContext context, int row = CurrentRow)
        {
            return RuleEvaluator.TryGetViolation(context, out RuleKind kind) && Report(kind, context, row);
        }

        private bool Report(RuleKind kind, in CrossingContext context, int row)
        {
            if (_session.State != GameSessionState.Playing) return false;
            TrafficRuleSO rule = _country.FindRule(kind, GameModeSelection.Current);
            if (rule == null)
            {
                Debug.LogError("El paquete de país no tiene una regla de tipo " + kind, this);
                return false;
            }

            // Se registra antes de penalizar para que el historial ya esté completo al cambiar de estado.
            int fromStart = row == CurrentRow ? _session.Score : _session.RowFromStart(row);
            _history.Add(new InfractionRecord(rule, context, fromStart));
            _session.TryLoseLife(true);
            _events.PublishInfraction(rule);
            return true;
        }
    }
}
