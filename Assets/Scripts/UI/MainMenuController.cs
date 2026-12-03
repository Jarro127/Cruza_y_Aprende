using UnityEngine;

namespace CruzaYAprende
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private SessionConfigSO _config;
        [SerializeField] private UnityEngine.UI.Button _play;
        [Tooltip("Opcional: sin asignar, el menú solo ofrece el modo Peatón.")]
        [SerializeField] private UnityEngine.UI.Button _playDriver;
        [SerializeField] private UnityEngine.UI.Button _quit;
        [SerializeField] private UnityEngine.EventSystems.EventSystem _eventSystem;

        [Header("Práctica guiada (opcional)")]
        [SerializeField] private UnityEngine.UI.Button _tutorial;
        [Tooltip("Se ofrece la primera vez que se elige jugar como Peatón.")]
        [SerializeField] private GameObject _offer;
        [SerializeField] private UnityEngine.UI.Button _offerPractice;
        [SerializeField] private UnityEngine.UI.Button _offerPlay;

        public const string OfferedPrefsKey = "cruza.tutorial.ofrecido";

        private void OnEnable()
        {
            _play.onClick.AddListener(Play);
            if (_playDriver != null) _playDriver.onClick.AddListener(PlayDriver);
            _quit.onClick.AddListener(Quit);
            if (_tutorial != null) _tutorial.onClick.AddListener(PlayTutorial);
            if (_offerPractice != null) _offerPractice.onClick.AddListener(PlayTutorial);
            if (_offerPlay != null) _offerPlay.onClick.AddListener(PlayPedestrian);
        }

        private void Start()
        {
            Time.timeScale = 1f;
            if (_offer != null) _offer.SetActive(false);
            _eventSystem.SetSelectedGameObject(_play.gameObject);
        }

        private void OnDisable()
        {
            _play.onClick.RemoveListener(Play);
            if (_playDriver != null) _playDriver.onClick.RemoveListener(PlayDriver);
            _quit.onClick.RemoveListener(Quit);
            if (_tutorial != null) _tutorial.onClick.RemoveListener(PlayTutorial);
            if (_offerPractice != null) _offerPractice.onClick.RemoveListener(PlayTutorial);
            if (_offerPlay != null) _offerPlay.onClick.RemoveListener(PlayPedestrian);
        }

        private void Play()
        {
            if (_offer == null || PlayerPrefs.GetInt(OfferedPrefsKey, 0) != 0)
            {
                PlayPedestrian();
                return;
            }
            _offer.SetActive(true);
            _eventSystem.SetSelectedGameObject(_offerPractice.gameObject);
        }

        private void PlayPedestrian() => StartGame(GameModes.Pedestrian, false);
        private void PlayDriver() => StartGame(GameModes.Driver, false);
        private void PlayTutorial() => StartGame(GameModes.Pedestrian, true);

        // La escena se carga de nuevo: no queda nada del modo anterior.
        private void StartGame(GameModes mode, bool practice)
        {
            // Quien ya jugó como Peatón o entró al tutorial no vuelve a ver la oferta.
            if (mode == GameModes.Pedestrian)
            {
                PlayerPrefs.SetInt(OfferedPrefsKey, 1);
                PlayerPrefs.Save();
            }
            GameModeSelection.Current = mode;
            GameModeSelection.Practice = practice;
            UnityEngine.SceneManagement.SceneManager.LoadScene(_config.GameScene);
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
