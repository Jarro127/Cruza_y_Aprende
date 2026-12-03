using UnityEngine;

namespace CruzaYAprende
{
    // Estira el modelo al saltar, lo aplasta al caer y levanta polvo. Solo es visual.
    public sealed class PlayerJuice : MonoBehaviour
    {
        [SerializeField] private PolishConfigSO _config;
        [SerializeField] private GridMovement _movement;
        [Tooltip("Hijo del modelo visual: GameSession escala al padre al chocar y así no se pisan.")]
        [SerializeField] private Transform _model;
        [Tooltip("Un solo sistema creado de antemano: sus partículas se reutilizan.")]
        [SerializeField] private ParticleSystem _dust;

        private Vector3 _restScale;
        private float _jumpElapsed;
        private float _landElapsed;
        private bool _jumping;
        private bool _landing;

        private void Awake() => _restScale = _model.localScale;

        private void OnEnable()
        {
            // El auto del modo Conductor se queda como está.
            if (GameModeSelection.Current == GameModes.Driver) return;
            _movement.OnMoveStarted += OnMoveStarted;
            _movement.OnEntered += OnEntered;
            _movement.OnPlaced += OnPlaced;
        }

        private void OnDisable()
        {
            _movement.OnMoveStarted -= OnMoveStarted;
            _movement.OnEntered -= OnEntered;
            _movement.OnPlaced -= OnPlaced;
            ResetShape();
        }

        private void OnMoveStarted(Vector2Int destination)
        {
            _jumping = true;
            _jumpElapsed = 0f;
        }

        private void OnEntered(Vector2Int cell)
        {
            _jumping = false;
            _landing = true;
            _landElapsed = 0f;
            _dust.transform.position = _model.position;
            _dust.Emit(_config.DustCount);
        }

        private void OnPlaced()
        {
            ResetShape();
            _dust.Clear();
        }

        private void ResetShape()
        {
            _jumping = false;
            _landing = false;
            if (_model != null) _model.localScale = _restScale;
        }

        // Tiempo de juego: con timeScale 0 la forma se congela junto con el salto.
        private void Update()
        {
            if (!_jumping && !_landing) return;
            float height = 1f;
            if (_jumping)
            {
                _jumpElapsed += Time.deltaTime;
                // Un salto cancelado (choque o reinicio) no deja el modelo estirado.
                _jumping = _movement.IsMoving;
                if (_jumping)
                    height += _config.JumpStretch * Wave(_jumpElapsed / _movement.Config.MoveDuration);
            }
            if (_landing)
            {
                _landElapsed += Time.deltaTime;
                height -= _config.LandSquash * Wave(_landElapsed / _config.LandDuration);
                _landing = _landElapsed < _config.LandDuration;
            }
            // Se conserva el volumen: más alto es más delgado.
            float width = 1f / Mathf.Sqrt(height);
            _model.localScale = Vector3.Scale(_restScale, new Vector3(width, height, width));
        }

        private static float Wave(float t) => Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
    }
}
