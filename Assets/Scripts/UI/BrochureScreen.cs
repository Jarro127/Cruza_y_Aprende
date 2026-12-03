using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CruzaYAprende
{
    // Folleto: índice por secciones y una página por norma. No toca el estado de la partida.
    public sealed class BrochureScreen : MonoBehaviour
    {
        [SerializeField] private BrochureConfigSO _config;
        [SerializeField] private TextCatalogSO _texts;
        [SerializeField] private GameObject _root;

        [Header("Índice")]
        [SerializeField] private GameObject _index;
        [Tooltip("Uno por norma de cada sección, en el orden de los datos.")]
        [SerializeField] private Button[] _entries;
        [SerializeField] private Image[] _entryIcons;
        [SerializeField] private TMPro.TMP_Text[] _entryNames;
        [SerializeField] private Button _indexClose;

        [Header("Página")]
        [SerializeField] private GameObject _page;
        [SerializeField] private RulePageView _view;
        [SerializeField] private TMPro.TMP_Text _position;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _toIndex;
        [SerializeField] private Button _next;
        [SerializeField] private Button _pageClose;

        [Header("Escena")]
        [SerializeField] private EventSystem _eventSystem;
        [SerializeField] private Button[] _openers;
        [Tooltip("Solo en la portada. En la partida, Esc llega por la pausa para no atenderlo dos veces.")]
        [SerializeField] private InputActionReference _back;

        private readonly struct Page
        {
            public readonly TrafficRuleSO Rule;
            public readonly BrochureConfigSO.Section Section;
            public readonly int Number;

            public Page(TrafficRuleSO rule, BrochureConfigSO.Section section, int number)
            {
                Rule = rule;
                Section = section;
                Number = number;
            }
        }

        private readonly List<Page> _pages = new List<Page>(8);
        private readonly List<(Selectable Target, Navigation Navigation)> _blocked =
            new List<(Selectable, Navigation)>(16);
        private UnityAction[] _entryActions;
        private InputActionMap _map;
        private InputAction _backAction;
        private GameObject _returnTo;
        private int _current;

        public bool IsOpen => _root.activeSelf;

        private void Awake()
        {
            foreach (BrochureConfigSO.Section section in _config.Sections)
                for (int i = 0; i < section.Rules.Count; i++)
                    _pages.Add(new Page(section.Rules[i], section, i + 1));

            if (_pages.Count != _entries.Length)
                Debug.LogError("El folleto y sus datos no coinciden: ejecuta de nuevo el menú 22.", this);

            _entryActions = new UnityAction[Mathf.Min(_pages.Count, _entries.Length)];
            for (int i = 0; i < _entryActions.Length; i++)
            {
                int page = i;
                _entryActions[i] = () => ShowPage(page);
            }

            if (_back != null)
            {
                // Copia propia, como en la pausa: no depende de quién más use la acción.
                _map = _back.action.actionMap.Clone();
                _backAction = _map.FindAction(_back.action.name, true);
            }
            _root.SetActive(false);
        }

        private void OnEnable()
        {
            for (int i = 0; i < _entryActions.Length; i++) _entries[i].onClick.AddListener(_entryActions[i]);
            foreach (Button opener in _openers) opener.onClick.AddListener(OpenIndex);
            _indexClose.onClick.AddListener(Close);
            _pageClose.onClick.AddListener(Close);
            _toIndex.onClick.AddListener(ReturnToIndex);
            _previous.onClick.AddListener(Previous);
            _next.onClick.AddListener(Next);
            if (_backAction == null) return;
            _backAction.performed += OnBack;
            _backAction.Enable();
        }

        private void OnDisable()
        {
            for (int i = 0; i < _entryActions.Length; i++) _entries[i].onClick.RemoveListener(_entryActions[i]);
            foreach (Button opener in _openers)
                if (opener != null) opener.onClick.RemoveListener(OpenIndex);
            _indexClose.onClick.RemoveListener(Close);
            _pageClose.onClick.RemoveListener(Close);
            _toIndex.onClick.RemoveListener(ReturnToIndex);
            _previous.onClick.RemoveListener(Previous);
            _next.onClick.RemoveListener(Next);
            _blocked.Clear();
            if (_backAction == null) return;
            _backAction.Disable();
            _backAction.performed -= OnBack;
        }

        private void OnDestroy() => _map?.Dispose();

        private void OnBack(InputAction.CallbackContext context)
        {
            if (IsOpen) Back();
        }

        private void OpenIndex() => Open(null);

        // Con una norma abre su página (la de la sección del modo actual); sin ella, el índice.
        public void Open(TrafficRuleSO rule)
        {
            if (!IsOpen)
            {
                _returnTo = _eventSystem.currentSelectedGameObject;
                _root.SetActive(true);
                // Puede venir abierta de la vez anterior: así la página vuelve a tomar el foco.
                _page.SetActive(false);
                BlockBackground();
                RefreshIndex();
            }

            int page = FindPage(rule);
            if (page >= 0) ShowPage(page);
            else ShowIndex(0);
        }

        // De la página al índice y del índice a donde estaba el jugador.
        public void Back()
        {
            if (_page.activeSelf) ReturnToIndex();
            else Close();
        }

        public void Close()
        {
            if (!IsOpen) return;
            _root.SetActive(false);
            foreach ((Selectable target, Navigation navigation) in _blocked)
                if (target != null) target.navigation = navigation;
            _blocked.Clear();
            _eventSystem.SetSelectedGameObject(_returnTo);
        }

        // El teclado podría saltar a los botones tapados: sin navegación dejan de ser destino.
        // No se desactivan, porque el botón que abrió el folleto se quedaría sin su sonido.
        private void BlockBackground()
        {
            _blocked.Clear();
            var none = new Navigation { mode = Navigation.Mode.None };
            foreach (Selectable selectable in Selectable.allSelectablesArray)
            {
                if (selectable.transform.IsChildOf(transform)) continue;
                _blocked.Add((selectable, selectable.navigation));
                selectable.navigation = none;
            }
        }

        private void RefreshIndex()
        {
            for (int i = 0; i < _entryActions.Length; i++)
            {
                TrafficRuleSO rule = _pages[i].Rule;
                _entryNames[i].text = rule.DisplayName.GetLocalizedString();
                _entryIcons[i].sprite = rule.Icon;
                _entryIcons[i].enabled = rule.Icon != null;
            }
        }

        private int FindPage(TrafficRuleSO rule)
        {
            if (rule == null) return -1;
            int found = -1;
            for (int i = 0; i < _pages.Count; i++)
            {
                if (_pages[i].Rule != rule) continue;
                if (_pages[i].Section.Mode == GameModeSelection.Current) return i;
                if (found < 0) found = i;
            }
            return found;
        }

        private void ReturnToIndex() => ShowIndex(_current);

        private void ShowIndex(int selected)
        {
            _page.SetActive(false);
            _index.SetActive(true);
            Select(selected < _entryActions.Length ? _entries[selected] : _indexClose);
        }

        private void ShowPage(int page)
        {
            bool wasOpen = _page.activeSelf;
            _current = page;
            _index.SetActive(false);
            _page.SetActive(true);

            Page data = _pages[page];
            _view.Show(data.Rule);
            _position.text = string.Format(CultureInfo.GetCultureInfo("es-MX"), Text("brochure.page"),
                Text(data.Section.TitleKey), data.Number, data.Section.Rules.Count);
            _previous.interactable = page > 0;
            _next.interactable = page < _pages.Count - 1;

            // Al pasar páginas se conserva el botón elegido; en un extremo, el foco pasa al otro.
            GameObject selected = _eventSystem.currentSelectedGameObject;
            if (!wasOpen) Select(_next.interactable ? _next : _toIndex);
            else if (selected == _next.gameObject && !_next.interactable) Select(_previous);
            else if (selected == _previous.gameObject && !_previous.interactable) Select(_next);
        }

        private void Previous()
        {
            if (_current > 0) ShowPage(_current - 1);
        }

        private void Next()
        {
            if (_current < _pages.Count - 1) ShowPage(_current + 1);
        }

        private void Select(Selectable target)
        {
            // Limpiar primero hace que el mismo botón vuelva a mostrar el foco.
            _eventSystem.SetSelectedGameObject(null);
            _eventSystem.SetSelectedGameObject(target.gameObject);
        }

        private string Text(string key) => _texts.GetText(key).GetLocalizedString();
    }
}
