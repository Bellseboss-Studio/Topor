using Topor.Audio.Domain;
using Topor.Audio.Infra;
using UnityEngine;
using UnityEngine.UI;

namespace Topor.Audio
{
    /// <summary>
    /// Drives an <see cref="AudioBus"/> volume from a 0..1 UI slider. The boundary stays 0..1
    /// linear; <see cref="IAudioService"/> owns the conversion to decibels and the persistence.
    /// The "Sounds" slider (legacy <c>vca:/Sounds</c> target) drives both SFX and UI to keep the
    /// existing two-slider UX.
    /// </summary>
    public class SettingsVolumeController : MonoBehaviour
    {
        [SerializeField] private Slider volumeSlider;
        [Tooltip("Legacy serialized target string, e.g. vca:/Music or vca:/Sounds.")]
        [SerializeField] private string busToControl;

        private void OnEnable()
        {
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(HandleSliderValueChanged);
        }

        private void OnDisable()
        {
            if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(HandleSliderValueChanged);
        }

        private void Start()
        {
            IAudioService audio = AudioServiceLocator.TryGet();
            if (audio == null || volumeSlider == null) return;

            volumeSlider.value = audio.GetVolume(ResolveBus());
        }

        private void HandleSliderValueChanged(float value)
        {
            IAudioService audio = AudioServiceLocator.TryGet();
            if (audio == null) return;

            AudioBus bus = ResolveBus();
            audio.SetVolume(bus, value);

            // The legacy "Sounds" slider covered both SFX and UI.
            if (bus == AudioBus.Sfx) audio.SetVolume(AudioBus.Ui, value);
        }

        private AudioBus ResolveBus()
        {
            if (string.IsNullOrEmpty(busToControl)) return AudioBus.Master;

            string bus = busToControl.ToLowerInvariant();
            if (bus.Contains("music")) return AudioBus.Music;
            if (bus.Contains("sound") || bus.Contains("sfx") || bus.Contains("ui")) return AudioBus.Sfx;
            return AudioBus.Master;
        }
    }
}
