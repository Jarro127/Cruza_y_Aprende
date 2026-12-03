using UnityEngine;
using UnityEngine.UI;

namespace CruzaYAprende
{
    public sealed class LivesHearts : MonoBehaviour
    {
        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private SessionConfigSO _config;
        [SerializeField] private UIStyleSO _style;
        [SerializeField] private RectTransform _container;
        [SerializeField] private Sprite _full;
        [SerializeField] private Sprite _empty;

        private Image[] _hearts;

        // Se crean una sola vez, tantos como vidas diga la configuración.
        private void Awake()
        {
            _hearts = new Image[_config.Lives];
            for (int i = 0; i < _hearts.Length; i++)
            {
                var heart = new GameObject("Heart", typeof(RectTransform), typeof(Image));
                heart.layer = _container.gameObject.layer;
                var rect = (RectTransform)heart.transform;
                rect.SetParent(_container, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
                rect.sizeDelta = new Vector2(_style.HeartSize, _style.HeartSize);
                rect.anchoredPosition = new Vector2(i * (_style.HeartSize + _style.HeartSpacing), 0f);
                _hearts[i] = heart.GetComponent<Image>();
                _hearts[i].raycastTarget = false;
            }
        }

        private void OnEnable()
        {
            _events.OnLivesChanged += OnLivesChanged;
            Refresh();
        }

        private void OnDisable() => _events.OnLivesChanged -= OnLivesChanged;

        private void OnLivesChanged(LivesChangedEvent value) => Refresh();

        private void Refresh()
        {
            for (int i = 0; i < _hearts.Length; i++)
            {
                bool alive = i < _session.Lives;
                _hearts[i].sprite = alive ? _full : _empty;
                _hearts[i].color = alive ? _style.HeartFull : _style.HeartEmpty;
            }
        }
    }
}
