using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CruzaYAprende
{
    // Práctica guiada: controles, una lección antes de cada cruce y un cierre.
    // En la partida normal solo mantiene oculta su interfaz.
    public sealed class TutorialController : MonoBehaviour
    {
        private enum Phase { Intro, Walking, Lesson, Practicing, Done }

        [SerializeField] private TutorialSO _data;
        [SerializeField] private GameSession _session;
        [SerializeField] private EventBus _events;
        [SerializeField] private GridMovement _player;
        [SerializeField] private TextCatalogSO _texts;
        [SerializeField] private EventSystem _eventSystem;
        [Tooltip("Lo que no tiene sentido sin vidas.")]
        [SerializeField] private GameObject[] _hiddenInPractice;

        [Header("Lección: página de la norma")]
        [SerializeField] private GameObject _lessonRoot;
        [SerializeField] private RulePageView _page;
        [SerializeField] private TMPro.TMP_Text _task;
        [SerializeField] private Button _lessonButton;
        [SerializeField] private TMPro.TMP_Text _lessonButtonLabel;

        [Header("Mensaje: controles y cierre")]
        [SerializeField] private GameObject _messageRoot;
        [SerializeField] private TMPro.TMP_Text _messageTitle;
        [SerializeField] private TMPro.TMP_Text _messageBody;
        [SerializeField] private Button _messageButton;
        [SerializeField] private TMPro.TMP_Text _messageButtonLabel;
        [SerializeField] private Button _menuButton;

        [Header("Objetivo en pantalla mientras se juega")]
        [SerializeField] private GameObject _banner;
        [SerializeField] private TMPro.TMP_Text _bannerLabel;

        private Phase _phase;
        private int _step;
        private int _rule;
        private bool _active;
        // El aviso de acierto se borra solo; el objetivo permanece hasta cumplirlo.
        private float _successLeft;
        private bool _hasBanner;

        private void Awake()
        {
            _active = GameModeSelection.Practice;
            _lessonRoot.SetActive(false);
            _messageRoot.SetActive(false);
            _banner.SetActive(false);
        }

        private void OnEnable()
        {
            if (!_active) return;
            foreach (GameObject hidden in _hiddenInPractice) hidden.SetActive(false);
            _events.OnStateChanged += OnStateChanged;
            _player.OnEntered += OnEntered;
            _lessonButton.onClick.AddListener(OnLessonButton);
            _messageButton.onClick.AddListener(OnMessageButton);
            _menuButton.onClick.AddListener(_session.ReturnToMenu);
        }

        private void OnDisable()
        {
            if (!_active) return;
            _events.OnStateChanged -= OnStateChanged;
            _player.OnEntered -= OnEntered;
            _lessonButton.onClick.RemoveListener(OnLessonButton);
            _messageButton.onClick.RemoveListener(OnMessageButton);
            _menuButton.onClick.RemoveListener(_session.ReturnToMenu);
        }

        private void OnStateChanged(SessionStateChangedEvent value)
        {
            if (value.State == GameSessionState.Booting) ResetPractice();
            else if (value.State == GameSessionState.Hit && _phase == Phase.Practicing)
            {
                // Con infracción, el motivo ya lo explica el mensaje de siempre.
                SetBanner(_session.AwaitingFeedback
                    ? Text("tutorial.retry") + " " + Text(CurrentStep.TaskKey)
                    : Text("tutorial.crash") + " " + Text(CurrentStep.TaskKey));
            }
            Refresh();
        }

        private void ResetPractice()
        {
            _phase = Phase.Intro;
            _step = 0;
            _rule = 0;
            ClearBanner();
        }

        private void Update()
        {
            if (!_active) return;
            // La primera explicación espera a que la partida haya arrancado.
            if (_phase == Phase.Intro && _session.State == GameSessionState.Playing) _session.HoldForLesson();

            if (_successLeft > 0f)
            {
                _successLeft -= Time.deltaTime;
                if (_successLeft <= 0f)
                {
                    ClearBanner();
                    Refresh();
                }
            }

            // El panel de pausa limpia la selección al cerrarse; se recupera para usar el teclado.
            if (_eventSystem.currentSelectedGameObject != null) return;
            if (_lessonRoot.activeSelf) _eventSystem.SetSelectedGameObject(_lessonButton.gameObject);
            else if (_messageRoot.activeSelf) _eventSystem.SetSelectedGameObject(_messageButton.gameObject);
        }

        private TutorialSO.Step CurrentStep => _data.Steps[_step];

        // Se avisa antes de OnMoved: al detenerse aquí, una tecla mantenida no avanza otra casilla.
        private void OnEntered(Vector2Int cell)
        {
            if (_phase == Phase.Walking && cell.y >= CurrentStep.LessonRow)
            {
                _phase = Phase.Lesson;
                _rule = 0;
                ClearBanner();
                _session.HoldForLesson();
            }
            else if (_phase == Phase.Practicing && cell.y >= CurrentStep.GoalRow)
            {
                _step++;
                if (AudioService.Instance != null) AudioService.Instance.PlayUi(SoundId.NewZone);
                if (_step >= _data.Steps.Count)
                {
                    _phase = Phase.Done;
                    ClearBanner();
                    _session.HoldForLesson();
                    return;
                }
                _phase = Phase.Walking;
                SetBanner(Text("tutorial.success"));
                _successLeft = _data.SuccessTime;
                Refresh();
            }
        }

        private void OnLessonButton()
        {
            if (_session.State != GameSessionState.Lesson || _phase != Phase.Lesson) return;
            if (_rule < CurrentStep.Rules.Count - 1)
            {
                _rule++;
                ShowRule();
                return;
            }
            _phase = Phase.Practicing;
            SetBanner(Text(CurrentStep.TaskKey));
            Continue();
        }

        private void OnMessageButton()
        {
            if (_session.State != GameSessionState.Lesson) return;
            if (_phase == Phase.Done)
            {
                _session.StartRealGame();
                return;
            }
            _phase = Phase.Walking;
            Continue();
        }

        private void Continue()
        {
            _eventSystem.SetSelectedGameObject(null);
            _session.EndLesson();
        }

        private void SetBanner(string text)
        {
            _successLeft = 0f;
            _hasBanner = true;
            _bannerLabel.text = text;
        }

        private void ClearBanner()
        {
            _successLeft = 0f;
            _hasBanner = false;
        }

        // Pausa, mensaje de infracción y fin tienen prioridad sobre lo de la práctica.
        private void Refresh()
        {
            bool lesson = _session.State == GameSessionState.Lesson;
            bool showPage = lesson && _phase == Phase.Lesson;
            bool showMessage = lesson && (_phase == Phase.Intro || _phase == Phase.Done);

            bool pageOpened = showPage && !_lessonRoot.activeSelf;
            bool messageOpened = showMessage && !_messageRoot.activeSelf;
            _lessonRoot.SetActive(showPage);
            _messageRoot.SetActive(showMessage);
            _banner.SetActive(_hasBanner && _session.State == GameSessionState.Playing);

            if (pageOpened) ShowRule();
            if (messageOpened) ShowMessage();
        }

        private void ShowRule()
        {
            TutorialSO.Step step = CurrentStep;
            _page.Show(step.Rules[_rule]);
            _task.text = Text(step.TaskKey);
            _lessonButtonLabel.text = Text(_rule < step.Rules.Count - 1 ? "tutorial.next" : "tutorial.practice");
            Select(_lessonButton);
        }

        private void ShowMessage()
        {
            bool done = _phase == Phase.Done;
            _messageTitle.text = Text(done ? "tutorial.done.title" : "tutorial.title");
            _messageBody.text = Text(done ? "tutorial.done" : "tutorial.controls");
            _messageButtonLabel.text = Text(done ? "tutorial.play" : "tutorial.start");
            _menuButton.gameObject.SetActive(done);
            Select(_messageButton);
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
