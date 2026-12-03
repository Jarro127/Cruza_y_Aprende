using UnityEngine;

namespace CruzaYAprende
{
    // Consejo la primera vez que se acerca una cebra, unas vías o una avenida. No pausa la partida.
    public sealed class TipCards : MonoBehaviour
    {
        private enum Tip { None = -1, Crosswalk, Train, Avenue }

        private static readonly string[] TextKeys = { "tip.crosswalk", "tip.train", "tip.avenue" };

        [SerializeField] private PolishConfigSO _config;
        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private GridMovement _player;
        [SerializeField] private LaneGenerator _lanes;
        [SerializeField] private TextCatalogSO _texts;
        [SerializeField] private GameObject _root;
        [SerializeField] private TMPro.TMP_Text _label;

        private UnityEngine.Localization.LocalizedString[] _strings;
        private UnityEngine.Localization.LocalizedString _bound;
        private bool[] _seen;
        private Tip _current = Tip.None;
        private float _remaining;

        public static int Count => TextKeys.Length;
        public static string PrefsKey(int tip) => "cruza.consejo." + TextKeys[tip];

        private void Awake()
        {
            _strings = new UnityEngine.Localization.LocalizedString[TextKeys.Length];
            _seen = new bool[TextKeys.Length];
            for (int i = 0; i < TextKeys.Length; i++)
            {
                _strings[i] = _texts.GetText(TextKeys[i]);
                _seen[i] = PlayerPrefs.GetInt(PrefsKey(i), 0) != 0;
            }
        }

        private void OnEnable()
        {
            _events.OnStateChanged += OnStateChanged;
            Refresh();
        }

        private void OnDisable()
        {
            _events.OnStateChanged -= OnStateChanged;
            Close();
        }

        private void OnStateChanged(SessionStateChangedEvent value)
        {
            // Un consejo interrumpido por el reinicio no se da por visto.
            if (value.State == GameSessionState.Booting) Close();
            Refresh();
        }

        // El tiempo del consejo solo corre mientras se juega.
        private void Update()
        {
            // La práctica ya explica cada norma: los consejos quedan para la partida.
            if (GameModeSelection.Practice || GameModeSelection.Current == GameModes.Driver ||
                _session.State != GameSessionState.Playing) return;
            if (_current == Tip.None)
            {
                Open(FindNext());
                return;
            }
            _remaining -= Time.deltaTime;
            if (_remaining > 0f) return;
            _seen[(int)_current] = true;
            PlayerPrefs.SetInt(PrefsKey((int)_current), 1);
            PlayerPrefs.Save();
            Close();
        }

        // El más cercano primero; los demás esperan a que termine el actual.
        private Tip FindNext()
        {
            for (int offset = 1; offset <= _config.TipRows; offset++)
            {
                LaneSegment lane = _lanes.GetLane(_player.Cell.y + offset);
                if (lane == null) continue;
                Tip tip = Tip.None;
                if (lane.Type == LaneType.Train) tip = Tip.Train;
                else if (lane.IsBridge) tip = Tip.Avenue;
                else if (lane.HasPedestrianSignal) tip = Tip.Crosswalk;
                if (tip != Tip.None && !_seen[(int)tip]) return tip;
            }
            return Tip.None;
        }

        private void Open(Tip tip)
        {
            if (tip == Tip.None) return;
            _current = tip;
            _remaining = _config.TipDuration;
            _label.text = string.Empty;
            _bound = _strings[(int)tip];
            _bound.StringChanged += OnLocalized;
            Refresh();
        }

        private void Close()
        {
            if (_bound != null) _bound.StringChanged -= OnLocalized;
            _bound = null;
            _current = Tip.None;
            Refresh();
        }

        private void OnLocalized(string value) => _label.text = value;

        // Los paneles de pausa, infracción y fin tienen prioridad sobre el consejo.
        private void Refresh()
        {
            if (_root != null)
                _root.SetActive(_current != Tip.None && _session.State == GameSessionState.Playing);
        }
    }
}
