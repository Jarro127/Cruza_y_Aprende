using UnityEngine;
using UnityEngine.EventSystems;

namespace CruzaYAprende
{
    // Rebote y anillo de foco. Los colores de cada estado los maneja el propio Button.
    [RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class UIButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        [SerializeField] private UIStyleSO _style;
        [SerializeField] private GameObject _focus;

        private UnityEngine.UI.Button _button;
        private bool _hovered;
        private bool _pressed;
        private bool _selected;
        private float _scale = 1f;
        private float _velocity;

        private void Awake() => _button = GetComponent<UnityEngine.UI.Button>();

        private void OnEnable() => ShowFocus();

        private void OnDisable()
        {
            // El panel puede cerrarse con el puntero encima: no queda estado para la próxima vez.
            _hovered = _pressed = _selected = false;
            _scale = 1f;
            _velocity = 0f;
            transform.localScale = Vector3.one;
            ShowFocus();
        }

        public void OnPointerEnter(PointerEventData data) { _hovered = true; ShowFocus(); }
        public void OnPointerExit(PointerEventData data) { _hovered = false; _pressed = false; ShowFocus(); }
        public void OnPointerDown(PointerEventData data) => _pressed = data.button == PointerEventData.InputButton.Left;
        public void OnPointerUp(PointerEventData data) => _pressed = false;
        public void OnSelect(BaseEventData data) { _selected = true; ShowFocus(); }
        public void OnDeselect(BaseEventData data) { _selected = false; ShowFocus(); }

        // Con teclado no hay pulsación sostenida: un impulso hacia dentro da el mismo rebote.
        public void OnSubmit(BaseEventData data)
        {
            if (_button.IsInteractable()) _scale = _style.PressedScale;
        }

        private void ShowFocus()
        {
            if (_focus != null) _focus.SetActive(_selected || _hovered);
        }

        private void Update()
        {
            float target = 1f;
            if (_button.IsInteractable())
            {
                if (_pressed) target = _style.PressedScale;
                else if (_hovered || _selected) target = _style.HoverScale;
            }
            if (Mathf.Abs(target - _scale) < 0.001f && Mathf.Abs(_velocity) < 0.001f)
            {
                if (_scale == target) return;
                _scale = target;
                _velocity = 0f;
            }
            else
            {
                // Tiempo real para funcionar en pausa; el tope evita que un tirón dispare el resorte.
                float delta = Mathf.Min(Time.unscaledDeltaTime, 1f / 60f);
                _velocity += ((target - _scale) * _style.SpringStiffness - _velocity * _style.SpringDamping) * delta;
                _scale += _velocity * delta;
            }
            transform.localScale = new Vector3(_scale, _scale, 1f);
        }
    }
}
