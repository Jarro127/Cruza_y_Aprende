using UnityEngine;

namespace CruzaYAprende
{
    // Ayuda del alto total: qué hacer y cuánto falta.
    public sealed class DriverHud : MonoBehaviour
    {
        [SerializeField] private GameSession _session;
        [SerializeField] private DriverMode _driver;
        [SerializeField] private TextCatalogSO _texts;
        [SerializeField] private GameObject _root;
        [SerializeField] private TMPro.TMP_Text _label;
        [SerializeField] private RectTransform _fill;

        private UnityEngine.Localization.LocalizedString _promptText;
        private UnityEngine.Localization.LocalizedString _doneText;
        private string _prompt = string.Empty;
        private string _done = string.Empty;

        private void Awake()
        {
            _promptText = _texts.GetText("driver.stop.prompt");
            _doneText = _texts.GetText("driver.stop.done");
            _root.SetActive(false);
        }

        private void OnEnable()
        {
            _promptText.StringChanged += OnPrompt;
            _doneText.StringChanged += OnDone;
        }

        private void OnDisable()
        {
            _promptText.StringChanged -= OnPrompt;
            _doneText.StringChanged -= OnDone;
        }

        private void OnPrompt(string value) => _prompt = value;
        private void OnDone(string value) => _done = value;

        private void Update()
        {
            bool visible = _driver.IsActive && _session.State == GameSessionState.Playing &&
                (_driver.HasStopped || _driver.IsStopAhead || _driver.StopProgress > 0f);
            if (visible != _root.activeSelf) _root.SetActive(visible);
            if (!visible) return;
            string text = _driver.HasStopped ? _done : _prompt;
            if (_label.text != text) _label.text = text;
            _fill.anchorMax = new Vector2(_driver.StopProgress, 1f);
        }
    }
}
