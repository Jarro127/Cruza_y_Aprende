using UnityEngine;

namespace CruzaYAprende
{
    // Sonidos de la partida (solo en Game). No cambia nada del juego: escucha eventos y lee fases.
    public sealed class GameAudio : MonoBehaviour
    {
        [SerializeField] private SoundLibrarySO _library;
        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private GridMovement _player;
        [SerializeField] private LaneGenerator _lanes;
        [SerializeField] private ZoneNotice _zones;

        private PlayerCollision _collision;
        // Se separan para que el entorno calle también mientras el juego está detenido.
        private SoundVoices _playerVoices;
        private SoundVoices _worldVoices;
        private AudioSource _rumble;
        private float _rumbleVolume;
        private AudioSource _siren;
        private float _sirenVolume;
        private bool _paused;
        private float _hornTimer;

        private int _signalStreet = int.MinValue;
        private bool _signalWalk;
        private bool _signalLit;
        private int _railRow = int.MinValue;
        private RailPhase _railPhase;

        private static float Gain => AudioService.Instance != null ? AudioService.Instance.SfxGain : 0f;

        private void Awake()
        {
            _collision = _player.GetComponent<PlayerCollision>();
            _playerVoices = new SoundVoices(gameObject, _library, _library.PlayerVoices);
            _worldVoices = new SoundVoices(gameObject, _library, _library.WorldVoices);
            _rumble = CreateLoop(SoundId.TrainRumble, out _rumbleVolume);
            _siren = CreateLoop(SoundId.EmergencySiren, out _sirenVolume);
        }

        private AudioSource CreateLoop(SoundId id, out float volume)
        {
            AudioSource source = SoundVoices.CreateSource(gameObject);
            source.loop = true;
            volume = 0f;
            SoundLibrarySO.Sound sound = _library.Find(id);
            if (sound != null && sound.Clips.Length > 0)
            {
                source.clip = sound.Clips[0];
                volume = sound.Volume;
            }
            return source;
        }

        private void OnEnable()
        {
            _events.OnStateChanged += OnStateChanged;
            _events.OnInfraction += OnInfraction;
            _events.OnPlayerDied += OnPlayerDied;
            _player.OnMoved += OnMoved;
            _collision.OnVehicleHit += OnVehicleHit;
            _collision.OnTrainHit += OnTrainHit;
            _zones.OnZoneReached += OnZoneReached;
        }

        private void OnDisable()
        {
            _events.OnStateChanged -= OnStateChanged;
            _events.OnInfraction -= OnInfraction;
            _events.OnPlayerDied -= OnPlayerDied;
            _player.OnMoved -= OnMoved;
            _collision.OnVehicleHit -= OnVehicleHit;
            _collision.OnTrainHit -= OnTrainHit;
            _zones.OnZoneReached -= OnZoneReached;
            // Al volver al menú la música recupera su volumen.
            if (AudioService.Instance != null) AudioService.Instance.SetMood(MusicMood.Normal);
        }

        private void OnStateChanged(SessionStateChangedEvent value)
        {
            GameSessionState state = value.State;
            UpdatePause(state);

            if (state == GameSessionState.Booting)
            {
                _playerVoices.Stop();
                _worldVoices.Stop();
                _rumble.Stop();
                _siren.Stop();
                _signalStreet = int.MinValue;
                _railRow = int.MinValue;
                _hornTimer = 0f;
            }
            else if (state == GameSessionState.Playing)
            {
                _worldVoices.UnPause();
                _rumble.UnPause();
                _siren.UnPause();
            }
            else
            {
                _worldVoices.Pause();
                _rumble.Pause();
                _siren.Pause();
            }

            if (AudioService.Instance == null) return;
            MusicMood mood = MusicMood.Normal;
            if (state == GameSessionState.GameOver) mood = MusicMood.Silent;
            else if (state == GameSessionState.Paused || state == GameSessionState.Lesson ||
                     (state == GameSessionState.Hit && _session.AwaitingFeedback)) mood = MusicMood.Ducked;
            AudioService.Instance.SetMood(mood);
        }

        private void UpdatePause(GameSessionState state)
        {
            bool paused = state == GameSessionState.Paused;
            if (paused == _paused) return;
            _paused = paused;
            if (paused)
            {
                _playerVoices.Pause();
                PlayUi(SoundId.PauseOpen);
            }
            // Al reiniciar desde la pausa ya suena el botón.
            else if (state != GameSessionState.Booting)
            {
                _playerVoices.UnPause();
                PlayUi(SoundId.PauseClose);
            }
        }

        private static void PlayUi(SoundId id)
        {
            if (AudioService.Instance != null) AudioService.Instance.PlayUi(id);
        }

        private void PlayPlayer(SoundId id) => _playerVoices.Play(id, Gain);

        private void OnMoved(Vector2Int cell)
        {
            // El auto no hace pasos.
            if (GameModeSelection.Current == GameModes.Driver) return;
            LaneSegment lane = _lanes.GetLane(cell.y);
            if (lane == null) return;
            if (_lanes.IsDeckCell(cell)) PlayPlayer(SoundId.FootBridge);
            else PlayPlayer(lane.Type == LaneType.Safe ? SoundId.FootGrass : SoundId.FootConcrete);
        }

        private void OnVehicleHit()
        {
            PlayPlayer(SoundId.CrashImpact);
            PlayPlayer(SoundId.CrashHorn);
        }

        private void OnTrainHit() => PlayPlayer(SoundId.TrainImpact);
        private void OnInfraction(InfractionEvent value) => PlayPlayer(SoundId.Infraction);
        private void OnPlayerDied(PlayerDiedEvent value) => PlayPlayer(SoundId.GameOver);
        private void OnZoneReached() => PlayPlayer(SoundId.NewZone);

        private void Update()
        {
            float gain = Gain;
            _playerVoices.ApplyGain(gain);
            _worldVoices.ApplyGain(gain);
            if (_session.State != GameSessionState.Playing) return;
            UpdateSignal(gain);
            UpdateRail(gain);
            UpdateSiren(gain);
            UpdateNearHorn(gain);
        }

        // Solo el semáforo peatonal más cercano por delante.
        private void UpdateSignal(float gain)
        {
            if (GameModeSelection.Current == GameModes.Driver) return;
            LaneSegment street = null;
            int row = _player.Cell.y;
            for (int i = 0; i <= _library.SignalRows && street == null; i++)
            {
                LaneSegment lane = _lanes.GetLane(row + i);
                if (lane != null && lane.HasPedestrianSignal) street = lane;
            }
            if (street == null)
            {
                _signalStreet = int.MinValue;
                return;
            }

            bool walk = street.IsWalkSignal;
            bool lit = street.IsGreenLampLit;
            // Al cambiar de semáforo solo se toma nota: si ya estaba en verde, no acaba de empezar.
            if (street.StreetStart == _signalStreet)
            {
                if (walk && !_signalWalk) _worldVoices.Play(SoundId.WalkStartBeep, gain);
                // En verde la luz solo cambia mientras parpadea.
                else if (walk && lit != _signalLit) _worldVoices.Play(SoundId.WalkBlinkBeep, gain);
            }
            _signalStreet = street.StreetStart;
            _signalWalk = walk;
            _signalLit = lit;
        }

        private void UpdateRail(float gain)
        {
            LaneSegment rail = null;
            RailPhase phase = RailPhase.Open;
            int distance = 0;
            int row = _player.Cell.y;
            // Se busca de cerca a lejos, primero por delante.
            for (int i = 0; i <= _library.RailRows && rail == null; i++)
            {
                if (TryRail(row + i, out rail, out phase) || (i > 0 && TryRail(row - i, out rail, out phase)))
                    distance = i;
            }
            if (rail == null)
            {
                _railRow = int.MinValue;
                _rumble.Stop();
                return;
            }

            float nearness = 1f - distance / (_library.RailRows + 1f);
            // El tiempo mínimo del sonido marca el ritmo de la campana.
            if (phase == RailPhase.Warning || phase == RailPhase.Closed)
                _worldVoices.Play(SoundId.BarrierBell, gain, nearness);

            bool passing = phase == RailPhase.Train;
            if (passing && rail.Row == _railRow && _railPhase != RailPhase.Train)
                _worldVoices.Play(SoundId.TrainWhistle, gain, nearness);
            if (passing && _rumble.clip != null)
            {
                _rumble.volume = _rumbleVolume * nearness * gain;
                if (!_rumble.isPlaying) _rumble.Play();
            }
            else _rumble.Stop();

            _railRow = rail.Row;
            _railPhase = phase;
        }

        private bool TryRail(int row, out LaneSegment rail, out RailPhase phase)
        {
            LaneSegment lane = _lanes.GetLane(row);
            phase = RailPhase.Open;
            rail = lane != null && lane.TryGetRailPhase(out phase) ? lane : null;
            return rail != null;
        }

        // La emergencia más cercana al jugador; baja de volumen con la distancia.
        private void UpdateSiren(float gain)
        {
            int distance = int.MaxValue;
            int row = _player.Cell.y;
            for (int offset = -_library.RailRows; offset <= _library.RailRows; offset++)
            {
                LaneSegment lane = _lanes.GetLane(row + offset);
                if (lane != null && lane.IsEmergencyActive) distance = Mathf.Min(distance, Mathf.Abs(offset));
            }
            if (distance == int.MaxValue || _siren.clip == null)
            {
                _siren.Stop();
                return;
            }
            _siren.volume = _sirenVolume * (1f - distance / (_library.RailRows + 1f)) * gain;
            if (!_siren.isPlaying) _siren.Play();
        }

        // Claxon ocasional de un auto que se acerca en la fila del jugador o en la siguiente.
        private void UpdateNearHorn(float gain)
        {
            _hornTimer -= Time.deltaTime;
            if (_hornTimer > 0f) return;
            _hornTimer = _library.HornCheckInterval;
            if (_lanes.IsDeckCell(_player.Cell)) return;
            float x = _player.transform.position.x;
            for (int offset = 0; offset <= 1; offset++)
            {
                LaneSegment lane = _lanes.GetLane(_player.Cell.y + offset);
                if (lane == null || lane.Traffic == null ||
                    !lane.Traffic.HasVehicleApproaching(x, _library.HornDistance)) continue;
                if (Random.value < _library.HornChance) _worldVoices.Play(SoundId.NearHorn, gain);
                return;
            }
        }
    }
}
