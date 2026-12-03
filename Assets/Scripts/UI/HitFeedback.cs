using UnityEngine;

namespace CruzaYAprende
{
    // Sacudida de cámara y destello al chocar con un auto o con el tren.
    public sealed class HitFeedback : MonoBehaviour
    {
        [SerializeField] private PolishConfigSO _config;
        [SerializeField] private EventBus _events;
        [SerializeField] private PlayerCollision _collision;
        [SerializeField] private IsometricFollowCamera _camera;
        [SerializeField] private UnityEngine.UI.Image _flash;

        private float _elapsed;
        private bool _playing;

        private void OnEnable()
        {
            _flash.enabled = false;
            if (GameModeSelection.Current == GameModes.Driver) return;
            _collision.OnVehicleHit += Play;
            _collision.OnTrainHit += Play;
            _events.OnStateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            _collision.OnVehicleHit -= Play;
            _collision.OnTrainHit -= Play;
            _events.OnStateChanged -= OnStateChanged;
            Stop();
        }

        private void OnStateChanged(SessionStateChangedEvent value)
        {
            if (value.State == GameSessionState.Booting || value.State == GameSessionState.Paused) Stop();
        }

        private void Play()
        {
            _elapsed = 0f;
            _playing = true;
        }

        private void Stop()
        {
            _playing = false;
            if (_flash != null) _flash.enabled = false;
            if (_camera != null) _camera.SetShake(Vector2.zero);
        }

        // Tiempo real: al chocar, timeScale queda en 0.
        private void Update()
        {
            if (!_playing) return;
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);

            float shake = 1f - Mathf.Clamp01(_elapsed / _config.ShakeDuration);
            float angle = _elapsed * _config.ShakeFrequency * Mathf.PI * 2f;
            // Dos ondas desfasadas dan un temblor irregular sin azar.
            _camera.SetShake(new Vector2(Mathf.Sin(angle), Mathf.Sin(angle * 1.37f + 1.9f)) *
                (_config.ShakeAmplitude * shake * shake));

            float fade = 1f - Mathf.Clamp01(_elapsed / _config.FlashDuration);
            Color color = _config.FlashColor;
            color.a *= fade;
            _flash.color = color;
            _flash.enabled = fade > 0f;

            if (shake <= 0f && fade <= 0f) Stop();
        }
    }
}
