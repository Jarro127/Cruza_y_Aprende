using System;
using UnityEngine;

namespace CruzaYAprende
{
    // Grupo de fuentes creadas una sola vez: al jugar no se crea ni se destruye nada.
    public sealed class SoundVoices
    {
        private readonly SoundLibrarySO _library;
        private readonly AudioSource[] _sources;
        // Volumen propio de cada fuente, sin el control del jugador.
        private readonly float[] _volumes;
        private readonly float[] _lastPlayed;
        private int _next;

        public SoundVoices(GameObject host, SoundLibrarySO library, int count)
        {
            _library = library;
            _sources = new AudioSource[count];
            _volumes = new float[count];
            for (int i = 0; i < count; i++) _sources[i] = CreateSource(host);
            _lastPlayed = new float[Enum.GetValues(typeof(SoundId)).Length];
            for (int i = 0; i < _lastPlayed.Length; i++) _lastPlayed[i] = float.NegativeInfinity;
        }

        public static AudioSource CreateSource(GameObject host)
        {
            AudioSource source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        public void Play(SoundId id, float gain, float scale = 1f)
        {
            SoundLibrarySO.Sound sound = _library.Find(id);
            if (sound == null || sound.Clips.Length == 0) return;
            // Tiempo real: los sonidos de la interfaz suenan con la partida detenida.
            float now = Time.unscaledTime;
            if (now - _lastPlayed[(int)id] < sound.Cooldown) return;
            AudioClip clip = sound.Clips[UnityEngine.Random.Range(0, sound.Clips.Length)];
            if (clip == null) return;
            _lastPlayed[(int)id] = now;

            int index = FreeIndex();
            AudioSource source = _sources[index];
            source.Stop();
            source.clip = clip;
            source.pitch = sound.Pitch + UnityEngine.Random.Range(-sound.PitchVariation, sound.PitchVariation);
            _volumes[index] = sound.Volume * scale;
            source.volume = _volumes[index] * gain;
            if (sound.Delay > 0f) source.PlayDelayed(sound.Delay);
            else source.Play();
        }

        // Si todas están ocupadas, se reemplaza por turnos.
        private int FreeIndex()
        {
            for (int i = 0; i < _sources.Length; i++)
                if (!_sources[i].isPlaying) return i;
            _next = (_next + 1) % _sources.Length;
            return _next;
        }

        public void ApplyGain(float gain)
        {
            for (int i = 0; i < _sources.Length; i++) _sources[i].volume = _volumes[i] * gain;
        }

        public void Pause()
        {
            foreach (AudioSource source in _sources) source.Pause();
        }

        public void UnPause()
        {
            foreach (AudioSource source in _sources) source.UnPause();
        }

        public void Stop()
        {
            foreach (AudioSource source in _sources) source.Stop();
        }
    }
}
