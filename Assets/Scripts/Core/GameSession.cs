using UnityEngine;

namespace CruzaYAprende
{
    public sealed class GameSession : MonoBehaviour
    {
        [Header("Dependencias")]
        [SerializeField] private EventBus _events;
        [SerializeField] private GridMovement _movement;
        [SerializeField] private PlayerInputAdapter _input;
        [SerializeField] private LaneGenerator _lanes;
        [SerializeField] private IsometricFollowCamera _camera;
        [SerializeField] private Transform _visual;
        [SerializeField] private SessionConfigSO _config;

        private BoxCollider _body;
        private Vector3 _restScale;
        private Vector3 _restPosition;
        private int _startRow;
        private Vector2Int _safeCell;
        private float _previousTimeScale;
        private float _hitElapsed;
        private GameSessionState _stateBeforePause;

        public GameSessionState State { get; private set; } = GameSessionState.Booting;
        public int Score { get; private set; }
        public int Lives { get; private set; }
        // Vidas perdidas por un choque sin norma violada.
        public int Crashes { get; private set; }
        public int RunNumber { get; private set; }
        // En Hit por infracción no se reaparece hasta que el jugador cierre el mensaje.
        public bool AwaitingFeedback { get; private set; }

        public int RowFromStart(int row) => Mathf.Max(0, row - _startRow);

        private void Awake()
        {
            _body = _movement.GetComponent<BoxCollider>();
            _restScale = _visual.localScale;
            _restPosition = _visual.localPosition;
            _previousTimeScale = Time.timeScale;
        }

        private void OnEnable()
        {
            _movement.OnMoved += OnMoved;
            _lanes.OnLaneGenerated += _events.PublishLaneGenerated;
        }

        private void Start()
        {
            RestartRun();
        }

        private void OnMoved(Vector2Int cell)
        {
            if (State != GameSessionState.Playing) return;
            RememberIfSafe(cell);
            int score = Mathf.Max(0, cell.y - _startRow);
            if (score <= Score) return;
            Score = score;
            _events.PublishScoreChanged(Score);
        }

        private void RememberIfSafe(Vector2Int cell)
        {
            LaneSegment lane = _lanes.GetLane(cell.y);
            if (lane != null && lane.Type == LaneType.Safe) _safeCell = cell;
        }

        // Punto único de penalización: choques e infracciones. Los choques llegan por CrossingMonitor.
        public bool TryLoseLife(bool holdForFeedback = false)
        {
            if (State != GameSessionState.Playing) return false;
            // En la práctica guiada el error solo hace repetir el cruce.
            if (!GameModeSelection.Practice)
            {
                Lives--;
                if (!holdForFeedback) Crashes++;
            }
            _events.PublishLivesChanged(Lives);
            // Con mensaje pendiente, el fin de partida espera a que se cierre.
            if (Lives <= 0 && !holdForFeedback) return TryEndRun();
            AwaitingFeedback = holdForFeedback;
            StopPlayer(GameSessionState.Hit);
            _events.PublishStateChanged(State);
            return true;
        }

        public void CompleteFeedback()
        {
            if (State != GameSessionState.Hit || !AwaitingFeedback) return;
            AwaitingFeedback = false;
            if (Lives > 0)
            {
                Respawn();
                return;
            }
            State = GameSessionState.GameOver;
            PublishRunEnded();
        }

        // Detiene la partida para una explicación. Se llama con el jugador ya en su casilla.
        public bool HoldForLesson()
        {
            if (State != GameSessionState.Playing) return false;
            // Puede llamarse antes que OnMoved: se recuerda aquí dónde reaparecer.
            RememberIfSafe(_movement.Cell);
            State = GameSessionState.Lesson;
            _input.SetInputEnabled(false);
            Time.timeScale = 0f;
            _events.PublishStateChanged(State);
            return true;
        }

        public void EndLesson()
        {
            if (State != GameSessionState.Lesson) return;
            State = GameSessionState.Playing;
            Time.timeScale = _previousTimeScale;
            _input.SetInputEnabled(true);
            _events.PublishStateChanged(State);
        }

        public bool TryEndRun()
        {
            if (State != GameSessionState.Playing) return false;
            StopPlayer(GameSessionState.GameOver);
            PublishRunEnded();
            return true;
        }

        private void PublishRunEnded()
        {
            _events.PublishPlayerDied(Score);
            _events.PublishStateChanged(State);
        }

        private void StopPlayer(GameSessionState state)
        {
            State = state;
            _input.SetInputEnabled(false);
            _movement.SetMovementAllowed(false);
            _body.enabled = false;
            _hitElapsed = 0f;
            Time.timeScale = 0f;
        }

        private void Respawn()
        {
            // Se reaparece en el último carril seguro pisado; el puntaje se conserva.
            if (_lanes.GetLane(_safeCell.y) != null) _movement.ResetToCell(_safeCell);
            else
            {
                _movement.ResetToInitialCell();
                _lanes.ResetAtPlayer();
                _safeCell = _movement.Cell;
            }
            ResumePlayer();
            _events.PublishStateChanged(State);
        }

        private void ResumePlayer()
        {
            _visual.localScale = _restScale;
            _visual.localPosition = _restPosition;
            _camera.ResetFollow();
            Physics.SyncTransforms();
            _body.enabled = true;
            _movement.SetMovementAllowed(true);
            State = GameSessionState.Playing;
            Time.timeScale = _previousTimeScale;
            _input.SetInputEnabled(true);
        }

        public void TogglePause()
        {
            if (State == GameSessionState.Paused) Resume();
            else Pause();
        }

        public void Pause()
        {
            bool onFeedback = State == GameSessionState.Hit && AwaitingFeedback;
            if (State != GameSessionState.Playing && State != GameSessionState.Lesson && !onFeedback) return;
            _stateBeforePause = State;
            State = GameSessionState.Paused;
            // Con timeScale 0 el salto en curso se congela y continúa al reanudar.
            _input.SetInputEnabled(false);
            Time.timeScale = 0f;
            _events.PublishStateChanged(State);
        }

        public void Resume()
        {
            if (State != GameSessionState.Paused) return;
            State = _stateBeforePause;
            // Si se pausó sobre un mensaje, el juego sigue detenido al volver.
            bool playing = State == GameSessionState.Playing;
            Time.timeScale = playing ? _previousTimeScale : 0f;
            _input.SetInputEnabled(playing);
            _events.PublishStateChanged(State);
        }

        // La escena se carga de nuevo: el recorrido se elige al despertar el generador.
        public void StartRealGame()
        {
            GameModeSelection.Practice = false;
            Time.timeScale = _previousTimeScale;
            UnityEngine.SceneManagement.SceneManager.LoadScene(_config.GameScene);
        }

        public void ReturnToMenu()
        {
            GameModeSelection.Practice = false;
            Time.timeScale = _previousTimeScale;
            UnityEngine.SceneManagement.SceneManager.LoadScene(_config.MenuScene);
        }

        public void RestartRun()
        {
            State = GameSessionState.Booting;
            AwaitingFeedback = false;
            _events.PublishStateChanged(State);
            _input.SetInputEnabled(false);
            _body.enabled = false;
            _movement.SetMovementAllowed(false);
            _movement.ResetToInitialCell();
            // La cámara va primero: los vehículos nacen según su encuadre.
            _camera.ResetFollow();
            if (RunNumber > 0 || _lanes.LaneCount == 0) _lanes.ResetAtPlayer();
            _startRow = _movement.Cell.y;
            _safeCell = _movement.Cell;
            Score = 0;
            Lives = _config.Lives;
            Crashes = 0;
            _hitElapsed = 0f;
            RunNumber++;
            ResumePlayer();
            _events.PublishScoreChanged(Score);
            _events.PublishLivesChanged(Lives);
            _events.PublishStateChanged(State);
        }

        private void Update()
        {
            if (State != GameSessionState.Hit && State != GameSessionState.GameOver) return;
            _hitElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_hitElapsed / _config.HitDuration);
            _visual.localScale = Vector3.Lerp(_restScale, Vector3.Scale(_restScale, _config.HitScale), t);
            Vector3 endPosition = _restPosition;
            endPosition.y *= _config.HitScale.y;
            _visual.localPosition = Vector3.Lerp(_restPosition, endPosition, t);
            if (State == GameSessionState.Hit && !AwaitingFeedback && _hitElapsed >= _config.RespawnDelay)
                Respawn();
        }

        private void OnDisable()
        {
            _movement.OnMoved -= OnMoved;
            _lanes.OnLaneGenerated -= _events.PublishLaneGenerated;
            // Al descargar la escena, el adaptador puede destruirse antes que la sesión.
            if (_input != null) _input.SetInputEnabled(false);
            Time.timeScale = _previousTimeScale;
        }

        private void OnDestroy()
        {
            Time.timeScale = _previousTimeScale;
        }
    }
}
