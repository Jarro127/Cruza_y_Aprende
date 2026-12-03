using UnityEngine;

namespace CruzaYAprende
{
    // Los colores se aplican a las escenas con el menú de la tarea 16: repetirlo si se cambian.
    [CreateAssetMenu(fileName = "UIStyle_Default", menuName = "Cruza y Aprende/Estilo de interfaz")]
    public sealed class UIStyleSO : ScriptableObject
    {
        [Header("Paneles")]
        [SerializeField] private Color _panel = new Color(0.07f, 0.12f, 0.18f, 0.97f);
        [SerializeField] private Color _border = new Color(0.45f, 0.72f, 0.82f, 0.5f);
        [SerializeField] private Color _shadow = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField] private Vector2 _shadowOffset = new Vector2(0f, -10f);

        [Header("Botones")]
        [SerializeField] private Color _buttonNormal = new Color(0.05f, 0.52f, 0.62f);
        [SerializeField] private Color _buttonHighlighted = new Color(0.09f, 0.66f, 0.76f);
        [SerializeField] private Color _buttonPressed = new Color(0.03f, 0.38f, 0.46f);
        [SerializeField] private Color _buttonDisabled = new Color(0.35f, 0.4f, 0.44f, 0.6f);
        [SerializeField] private Color _focusRing = new Color(1f, 0.86f, 0.35f, 1f);

        [Header("Rebote de botones (tiempo real)")]
        [SerializeField, Min(1f)] private float _hoverScale = 1.05f;
        [SerializeField, Range(0.5f, 1f)] private float _pressedScale = 0.94f;
        [SerializeField, Min(1f)] private float _springStiffness = 420f;
        [SerializeField, Min(1f)] private float _springDamping = 22f;

        [Header("Aparición de paneles (tiempo real)")]
        [SerializeField, Min(0.01f)] private float _popupDuration = 0.22f;
        [SerializeField, Min(0.01f)] private float _fadeDuration = 0.14f;
        [SerializeField, Range(0.5f, 1f)] private float _popupStartScale = 0.82f;
        [Tooltip("Cuánto se pasa del tamaño final antes de asentarse.")]
        [SerializeField, Min(0f)] private float _popupOvershoot = 1.7f;

        [Header("Vidas")]
        [SerializeField] private Color _heartFull = new Color(0.95f, 0.22f, 0.3f);
        [SerializeField] private Color _heartEmpty = new Color(0.55f, 0.6f, 0.66f, 0.8f);
        [SerializeField, Min(8f)] private float _heartSize = 46f;
        [SerializeField, Min(0f)] private float _heartSpacing = 8f;

        [Header("Portada: cámara lenta (el vaivén se lee en Play Mode)")]
        [Tooltip("Cuánto va y viene la cámara hacia delante, en unidades. Pasarse puede dejar ver el final de los carriles.")]
        [SerializeField, Range(0f, 2.5f)] private float _menuDriftForward = 1.5f;
        [SerializeField, Range(0f, 3f)] private float _menuDriftSide = 1f;
        [Tooltip("Segundos de un vaivén completo.")]
        [SerializeField, Min(4f)] private float _menuDriftPeriod = 26f;

        [Header("Portada: personaje")]
        [SerializeField, Min(0f)] private float _menuHopHeight = 0.35f;
        [Tooltip("Segundos de cada salto.")]
        [SerializeField, Min(0.1f)] private float _menuHopDuration = 0.45f;
        [Tooltip("Segundos quieto entre saltos.")]
        [SerializeField, Min(0f)] private float _menuHopPause = 1.4f;

        [Header("Portada: aspecto (repetir el menú de la tarea 17 si se cambia)")]
        [SerializeField, Min(1f)] private float _menuCameraSize = 6.5f;
        [SerializeField, Min(0.5f)] private float _menuCharacterSize = 2.4f;
        [Tooltip("Giro respecto a mirar de frente a la cámara: vista en tres cuartos.")]
        [SerializeField, Range(-90f, 90f)] private float _menuCharacterTurn = 28f;
        [SerializeField] private Color _menuPanel = new Color(0.07f, 0.12f, 0.18f, 0.82f);
        [SerializeField] private Color _titleColor = new Color(1f, 0.87f, 0.32f);
        [SerializeField] private Color _titleOutline = new Color(0.05f, 0.09f, 0.14f);
        [SerializeField] private Color _titleShadow = new Color(0f, 0f, 0f, 0.7f);

        public float MenuDriftForward => _menuDriftForward;
        public float MenuDriftSide => _menuDriftSide;
        public float MenuDriftPeriod => Mathf.Max(4f, _menuDriftPeriod);
        public float MenuHopHeight => _menuHopHeight;
        public float MenuHopDuration => Mathf.Max(0.1f, _menuHopDuration);
        public float MenuHopPause => Mathf.Max(0f, _menuHopPause);
        public float MenuCameraSize => _menuCameraSize;
        public float MenuCharacterSize => _menuCharacterSize;
        public float MenuCharacterTurn => _menuCharacterTurn;
        public Color MenuPanel => _menuPanel;
        public Color TitleColor => _titleColor;
        public Color TitleOutline => _titleOutline;
        public Color TitleShadow => _titleShadow;

        public Color Panel => _panel;
        public Color Border => _border;
        public Color Shadow => _shadow;
        public Vector2 ShadowOffset => _shadowOffset;
        public Color ButtonNormal => _buttonNormal;
        public Color ButtonHighlighted => _buttonHighlighted;
        public Color ButtonPressed => _buttonPressed;
        public Color ButtonDisabled => _buttonDisabled;
        public Color FocusRing => _focusRing;
        public float HoverScale => _hoverScale;
        public float PressedScale => _pressedScale;
        public float SpringStiffness => _springStiffness;
        public float SpringDamping => _springDamping;
        public float PopupDuration => Mathf.Max(0.01f, _popupDuration);
        public float FadeDuration => Mathf.Max(0.01f, _fadeDuration);
        public float PopupStartScale => _popupStartScale;
        public float PopupOvershoot => _popupOvershoot;
        public Color HeartFull => _heartFull;
        public Color HeartEmpty => _heartEmpty;
        public float HeartSize => _heartSize;
        public float HeartSpacing => _heartSpacing;
    }
}
