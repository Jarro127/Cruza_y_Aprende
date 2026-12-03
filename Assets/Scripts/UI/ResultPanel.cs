using System.Globalization;
using UnityEngine;

namespace CruzaYAprende
{
    public sealed class ResultPanel : MonoBehaviour
    {
        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private TextCatalogSO _texts;
        [SerializeField] private GameObject _root;
        [SerializeField] private TMPro.TMP_Text _scoreLabel;
        [SerializeField] private UnityEngine.UI.Button _retry;
        [SerializeField] private UnityEngine.EventSystems.EventSystem _eventSystem;
        [SerializeField] private UnityEngine.UI.Button _backgroundRestart;
        [SerializeField] private UnityEngine.UI.Button _menu;
        private bool _backgroundWasInteractable;
        private UnityEngine.Localization.LocalizedString _scoreText;
        private string _format;

        public bool IsVisible => _root.activeSelf;
        public string DisplayedScore => _scoreLabel.text;
        public UnityEngine.UI.Button RetryButton => _retry;

        private void Awake()
        {
            _scoreText = _texts.GetText("result.score");
            _backgroundWasInteractable = _backgroundRestart != null && _backgroundRestart.interactable;
        }

        private void OnEnable()
        {
            _events.OnStateChanged += OnStateChanged;
            _scoreText.StringChanged += OnLocalized;
            _retry.onClick.AddListener(_session.RestartRun);
            if (_menu != null) _menu.onClick.AddListener(_session.ReturnToMenu);
            Show(_session.State);
        }

        private void OnStateChanged(SessionStateChangedEvent value) => Show(value.State);
        private void OnLocalized(string value) { _format = value; Refresh(); }

        private void Show(GameSessionState state)
        {
            bool visible = state == GameSessionState.GameOver;
            if (_backgroundRestart != null) _backgroundRestart.interactable = !visible && _backgroundWasInteractable;
            bool wasVisible = _root.activeSelf;
            _root.SetActive(visible);
            Refresh();
            // Solo toca la selección si este panel cambia, para no pisar al panel de pausa.
            if (visible) _eventSystem.SetSelectedGameObject(_retry.gameObject);
            else if (wasVisible) _eventSystem.SetSelectedGameObject(null);
        }

        private void Refresh()
        {
            if (!string.IsNullOrEmpty(_format))
                _scoreLabel.text = string.Format(CultureInfo.GetCultureInfo("es-MX"), _format, _session.Score);
        }

        private void OnDisable()
        {
            _events.OnStateChanged -= OnStateChanged;
            _scoreText.StringChanged -= OnLocalized;
            _retry.onClick.RemoveListener(_session.RestartRun);
            if (_menu != null) _menu.onClick.RemoveListener(_session.ReturnToMenu);
        }
    }
}
