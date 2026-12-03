using UnityEngine;

namespace CruzaYAprende
{
    public enum MusicMood { Normal, Ducked, Silent }

    // Música, sonidos de la interfaz y volumen. Se conserva al cambiar de escena:
    // cada escena trae uno y solo sobrevive el primero.
    public sealed class AudioService : MonoBehaviour
    {
        private const string MusicKey = "audio.music";
        private const string SfxKey = "audio.sfx";
        private const string MutedKey = "audio.muted";

        [SerializeField] private SoundLibrarySO _library;

        private SoundVoices _ui;
        private AudioSource[] _music;
        // Peso de cada pista en el fundido cruzado.
        private readonly float[] _weights = new float[2];
        private int _active;
        private int _track = -1;
        private float _moodGain = 1f;
        private MusicMood _mood = MusicMood.Normal;

        public static AudioService Instance { get; private set; }
        public float MusicVolume { get; private set; }
        public float SfxVolume { get; private set; }
        public bool IsMuted { get; private set; }
        public float SfxGain => IsMuted ? 0f : SfxVolume;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Se apaga ya para que no corra ningún Update antes de destruirse.
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, _library.DefaultMusicVolume));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, _library.DefaultSfxVolume));
            IsMuted = PlayerPrefs.GetInt(MutedKey, 0) != 0;

            _ui = new SoundVoices(gameObject, _library, _library.UiVoices);
            _music = new[] { SoundVoices.CreateSource(gameObject), SoundVoices.CreateSource(gameObject) };
            foreach (AudioSource source in _music)
            {
                source.priority = 0;
                source.volume = 0f;
            }
        }

        private void Start()
        {
            if (Instance == this) PlayNext();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnApplicationQuit() => PlayerPrefs.Save();

        public void PlayUi(SoundId id) => _ui.Play(id, SfxGain);

        public void SetMood(MusicMood mood) => _mood = mood;

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicKey, MusicVolume);
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxKey, SfxVolume);
            _ui.ApplyGain(SfxGain);
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
            _ui.ApplyGain(SfxGain);
        }

        public void SaveSettings() => PlayerPrefs.Save();

        private void PlayNext()
        {
            AudioClip[] playlist = _library.Playlist;
            if (playlist.Length == 0) return;
            _track = (_track + 1) % playlist.Length;
            _active = 1 - _active;
            _weights[_active] = 0f;
            AudioSource source = _music[_active];
            source.Stop();
            source.clip = playlist[_track];
            source.time = 0f;
            source.Play();
        }

        private void Update()
        {
            if (_track < 0) return;
            // El tope evita que el tirón de una carga de escena salte los fundidos.
            float delta = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            AudioSource current = _music[_active];
            bool ending = current.isPlaying &&
                current.clip.length - current.time <= _library.CrossfadeTime;
            // Sin foco el audio se detiene solo: no cuenta como final de la pista.
            bool ended = !current.isPlaying && Application.isFocused &&
                current.clip.loadState != AudioDataLoadState.Loading;
            // Mientras dura un fundido no se empieza otro.
            if ((ending && _weights[1 - _active] <= 0f) || ended) PlayNext();

            float target = 1f;
            if (_mood == MusicMood.Ducked) target = _library.DuckLevel;
            else if (_mood == MusicMood.Silent) target = 0f;
            float moodTime = _mood == MusicMood.Silent ? _library.FadeOutTime : _library.DuckTime;
            _moodGain = Mathf.MoveTowards(_moodGain, target, delta / moodTime);

            float gain = (IsMuted ? 0f : MusicVolume) * _library.MusicLevel * _moodGain;
            for (int i = 0; i < _music.Length; i++)
            {
                _weights[i] = Mathf.MoveTowards(_weights[i], i == _active ? 1f : 0f,
                    delta / _library.CrossfadeTime);
                // Curva de potencia constante: el cruce no suena más bajo a la mitad.
                _music[i].volume = Mathf.Sin(_weights[i] * Mathf.PI * 0.5f) * gain;
                if (i != _active && _weights[i] <= 0f && _music[i].isPlaying) _music[i].Stop();
            }
        }
    }
}
