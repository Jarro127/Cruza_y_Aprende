using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CruzaYAprende
{
    // Animación de reposo y saltito periódico del personaje de la portada.
    public sealed class MenuCharacterIdle : MonoBehaviour
    {
        [SerializeField] private UIStyleSO _style;
        [Tooltip("Animator en la raíz del modelo: sin animación queda con los brazos abiertos.")]
        [SerializeField] private Animator _animator;
        [SerializeField] private AnimationClip _idle;

        private Vector3 _rest;
        private float _time;
        private PlayableGraph _graph;
        private AnimationClipPlayable _playable;

        private void Awake() => _rest = transform.localPosition;

        private void OnEnable()
        {
            _graph = PlayableGraph.Create("PortadaReposo");
            _playable = AnimationClipPlayable.Create(_graph, _idle);
            AnimationPlayableOutput.Create(_graph, "Reposo", _animator).SetSourcePlayable(_playable);
            _graph.Play();
        }

        private void Update()
        {
            // El clip no está marcado como cíclico: se reinicia a mano.
            if (_playable.GetTime() >= _idle.length) _playable.SetTime(_playable.GetTime() % _idle.length);

            _time = Mathf.Repeat(_time + Time.deltaTime, _style.MenuHopDuration + _style.MenuHopPause);
            float t = Mathf.Clamp01((_time - _style.MenuHopPause) / _style.MenuHopDuration);
            transform.localPosition = _rest + Vector3.up * (4f * t * (1f - t) * _style.MenuHopHeight);
        }

        private void OnDisable()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
