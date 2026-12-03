using System;
using UnityEngine;

namespace CruzaYAprende
{
    // Los valores se guardan por número: añadir los nuevos siempre al final.
    public enum SoundId
    {
        ButtonHover, ButtonClick, ButtonBack, PauseOpen, PauseClose,
        FootGrass, FootConcrete, FootBridge,
        CrashImpact, CrashHorn, TrainImpact, NearHorn,
        Infraction, GameOver, NewZone,
        WalkStartBeep, WalkBlinkBeep, BarrierBell, TrainWhistle, TrainRumble,
        EmergencySiren
    }

    [CreateAssetMenu(fileName = "SoundLibrary_Default", menuName = "Cruza y Aprende/Sonidos")]
    public sealed class SoundLibrarySO : ScriptableObject
    {
        [Serializable]
        public sealed class Sound
        {
            public SoundId Id;
            [Tooltip("Se elige uno al azar en cada reproducción.")]
            public AudioClip[] Clips = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float Volume = 1f;
            [Range(0.25f, 2f)] public float Pitch = 1f;
            [Range(0f, 0.3f)] public float PitchVariation;
            [Tooltip("Segundos mínimos entre dos repeticiones.")]
            [Min(0f)] public float Cooldown;
            [Min(0f)] public float Delay;
        }

        [SerializeField] private Sound[] _sounds = Array.Empty<Sound>();

        [Header("Música: lista que se intercala en todo el juego")]
        [SerializeField] private AudioClip[] _playlist = Array.Empty<AudioClip>();
        [Tooltip("Nivel de la música con el control del jugador al máximo.")]
        [SerializeField, Range(0f, 1f)] private float _musicLevel = 0.5f;
        [SerializeField, Min(0.1f)] private float _crossfadeTime = 3f;
        [Tooltip("Fracción del volumen que queda en pausa y en el mensaje de infracción.")]
        [SerializeField, Range(0f, 1f)] private float _duckLevel = 0.4f;
        [SerializeField, Min(0.05f)] private float _duckTime = 0.3f;
        [Tooltip("Segundos para desvanecerse al perder.")]
        [SerializeField, Min(0.05f)] private float _fadeOutTime = 1.5f;

        [Header("Volumen inicial del jugador (después se guarda en PlayerPrefs)")]
        [SerializeField, Range(0f, 1f)] private float _defaultMusicVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float _defaultSfxVolume = 1f;

        [Header("Fuentes creadas al empezar")]
        [SerializeField, Min(1)] private int _uiVoices = 4;
        [SerializeField, Min(1)] private int _playerVoices = 6;
        [SerializeField, Min(1)] private int _worldVoices = 6;

        [Header("Sonidos del entorno: distancias en casillas")]
        [Tooltip("Filas por delante en las que se busca el semáforo peatonal más cercano.")]
        [SerializeField, Min(0)] private int _signalRows = 6;
        [Tooltip("Filas alrededor del jugador en las que se oye la vía más cercana.")]
        [SerializeField, Min(0)] private int _railRows = 6;
        [SerializeField, Min(0.5f)] private float _hornDistance = 3f;
        [SerializeField, Min(0.1f)] private float _hornCheckInterval = 0.5f;
        [SerializeField, Range(0f, 1f)] private float _hornChance = 0.35f;

        public AudioClip[] Playlist => _playlist;
        public float MusicLevel => _musicLevel;
        public float CrossfadeTime => Mathf.Max(0.1f, _crossfadeTime);
        public float DuckLevel => _duckLevel;
        public float DuckTime => Mathf.Max(0.05f, _duckTime);
        public float FadeOutTime => Mathf.Max(0.05f, _fadeOutTime);
        public float DefaultMusicVolume => _defaultMusicVolume;
        public float DefaultSfxVolume => _defaultSfxVolume;
        public int UiVoices => Mathf.Max(1, _uiVoices);
        public int PlayerVoices => Mathf.Max(1, _playerVoices);
        public int WorldVoices => Mathf.Max(1, _worldVoices);
        public int SignalRows => Mathf.Max(0, _signalRows);
        public int RailRows => Mathf.Max(0, _railRows);
        public float HornDistance => Mathf.Max(0.5f, _hornDistance);
        public float HornCheckInterval => Mathf.Max(0.1f, _hornCheckInterval);
        public float HornChance => _hornChance;

        public Sound Find(SoundId id)
        {
            foreach (Sound sound in _sounds)
                if (sound != null && sound.Id == id) return sound;
            return null;
        }
    }
}
