using UnityEngine;

namespace CruzaYAprende
{
    // Escala y fundido al activarse el panel. Al cerrar se oculta al instante.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PopupAnimator : MonoBehaviour
    {
        [SerializeField] private UIStyleSO _style;
        [Tooltip("Tarjeta y sombra: el fondo oscuro no se escala.")]
        [SerializeField] private RectTransform[] _targets;

        private CanvasGroup _group;
        private float _elapsed;
        private bool _playing;

        private void Awake() => _group = GetComponent<CanvasGroup>();

        private void OnEnable()
        {
            _elapsed = 0f;
            _playing = true;
            Apply();
        }

        private void OnDisable()
        {
            _playing = false;
            _group.alpha = 1f;
            Scale(1f);
        }

        private void Update()
        {
            if (!_playing) return;
            // Tiempo real: la pausa y el popup se muestran con timeScale 0.
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            Apply();
        }

        private void Apply()
        {
            float fade = Mathf.Clamp01(_elapsed / _style.FadeDuration);
            float t = Mathf.Clamp01(_elapsed / _style.PopupDuration);
            float back = t - 1f;
            float overshoot = _style.PopupOvershoot;
            float eased = 1f + (overshoot + 1f) * back * back * back + overshoot * back * back;
            _group.alpha = fade;
            Scale(Mathf.LerpUnclamped(_style.PopupStartScale, 1f, eased));
            _playing = fade < 1f || t < 1f;
        }

        private void Scale(float value)
        {
            foreach (RectTransform target in _targets)
                if (target != null) target.localScale = new Vector3(value, value, 1f);
        }
    }
}
