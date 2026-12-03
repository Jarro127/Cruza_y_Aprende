using System.Globalization;
using UnityEngine;

namespace CruzaYAprende
{
    public sealed class HUDController : MonoBehaviour
    {
        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private TextCatalogSO _texts;
        [SerializeField] private TMPro.TMP_Text _scoreLabel;
        private UnityEngine.Localization.LocalizedString _scoreText;
        private string _format;
        [SerializeField] private TMPro.TMP_Text _livesLabel;
        private UnityEngine.Localization.LocalizedString _livesText;
        private string _livesFormat;

        public string DisplayedScore => _scoreLabel.text;

        private void Awake()
        {
            _scoreText = _texts.GetText("hud.score");
            // Sin etiqueta de vidas: Test_Sandbox, o Game con corazones (LivesHearts).
            if (_livesLabel != null) _livesText = _texts.GetText("hud.lives");
        }

        private void OnEnable()
        {
            _events.OnScoreChanged += OnScoreChanged;
            _events.OnLivesChanged += OnLivesChanged;
            _scoreText.StringChanged += OnLocalized;
            if (_livesText != null) _livesText.StringChanged += OnLivesLocalized;
            Refresh();
        }

        private void OnScoreChanged(ScoreChangedEvent value) => Refresh();
        private void OnLivesChanged(LivesChangedEvent value) => Refresh();
        private void OnLocalized(string value) { _format = value; Refresh(); }
        private void OnLivesLocalized(string value) { _livesFormat = value; Refresh(); }

        private void Refresh()
        {
            if (!string.IsNullOrEmpty(_format))
                _scoreLabel.text = string.Format(CultureInfo.GetCultureInfo("es-MX"), _format, _session.Score);
            if (_livesLabel != null && !string.IsNullOrEmpty(_livesFormat))
                _livesLabel.text = string.Format(CultureInfo.GetCultureInfo("es-MX"), _livesFormat, _session.Lives);
        }

        private void OnDisable()
        {
            _events.OnScoreChanged -= OnScoreChanged;
            _events.OnLivesChanged -= OnLivesChanged;
            _scoreText.StringChanged -= OnLocalized;
            if (_livesText != null) _livesText.StringChanged -= OnLivesLocalized;
        }
    }
}
