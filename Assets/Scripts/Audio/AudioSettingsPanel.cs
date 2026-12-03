using UnityEngine;
using UnityEngine.UI;

namespace CruzaYAprende
{
    // Controles de volumen de la pausa. Los deslizadores van en pasos enteros de 0 a su máximo.
    public sealed class AudioSettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider _music;
        [SerializeField] private Slider _sfx;
        [SerializeField] private Button _mute;
        [SerializeField] private UnityEngine.Localization.Components.LocalizeStringEvent _muteLabel;
        [SerializeField] private string _soundOnKey = "audio.mute.off";
        [SerializeField] private string _mutedKey = "audio.mute.on";

        private void OnEnable()
        {
            AudioService audio = AudioService.Instance;
            if (audio != null)
            {
                _music.SetValueWithoutNotify(Mathf.Round(audio.MusicVolume * _music.maxValue));
                _sfx.SetValueWithoutNotify(Mathf.Round(audio.SfxVolume * _sfx.maxValue));
            }
            _music.onValueChanged.AddListener(OnMusic);
            _sfx.onValueChanged.AddListener(OnSfx);
            _mute.onClick.AddListener(OnMute);
            ShowMute();
        }

        private void OnDisable()
        {
            _music.onValueChanged.RemoveListener(OnMusic);
            _sfx.onValueChanged.RemoveListener(OnSfx);
            _mute.onClick.RemoveListener(OnMute);
            if (AudioService.Instance != null) AudioService.Instance.SaveSettings();
        }

        private void OnMusic(float value)
        {
            if (AudioService.Instance != null) AudioService.Instance.SetMusicVolume(value / _music.maxValue);
        }

        private void OnSfx(float value)
        {
            AudioService audio = AudioService.Instance;
            if (audio == null) return;
            audio.SetSfxVolume(value / _sfx.maxValue);
            // Muestra de cómo queda el volumen elegido.
            audio.PlayUi(SoundId.ButtonHover);
        }

        private void OnMute()
        {
            AudioService audio = AudioService.Instance;
            if (audio == null) return;
            audio.SetMuted(!audio.IsMuted);
            ShowMute();
        }

        private void ShowMute()
        {
            bool muted = AudioService.Instance != null && AudioService.Instance.IsMuted;
            _muteLabel.StringReference.TableEntryReference = muted ? _mutedKey : _soundOnKey;
        }
    }
}
