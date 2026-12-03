using UnityEngine;
using UnityEngine.EventSystems;

namespace CruzaYAprende
{
    // Sonidos de un botón. Se oyen con la partida en pausa.
    [RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class UIButtonSound : MonoBehaviour, IPointerEnterHandler, ISelectHandler,
        IPointerClickHandler, ISubmitHandler
    {
        [SerializeField] private SoundId _click = SoundId.ButtonClick;

        private UnityEngine.UI.Button _button;

        private void Awake() => _button = GetComponent<UnityEngine.UI.Button>();

        public void OnPointerEnter(PointerEventData data)
        {
            if (_button.IsInteractable()) Play(SoundId.ButtonHover);
        }

        // Solo al navegar con teclado: abrir un panel o hacer clic también selecciona.
        public void OnSelect(BaseEventData data)
        {
            if (data is AxisEventData) Play(SoundId.ButtonHover);
        }

        // Se usan los eventos del puntero y del teclado, no onClick: así suena aunque
        // la acción del botón cierre el panel.
        public void OnPointerClick(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left && _button.interactable) Play(_click);
        }

        public void OnSubmit(BaseEventData data)
        {
            if (_button.interactable) Play(_click);
        }

        private static void Play(SoundId id)
        {
            if (AudioService.Instance != null) AudioService.Instance.PlayUi(id);
        }
    }
}
