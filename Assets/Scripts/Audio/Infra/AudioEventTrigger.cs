using Topor.Audio.Domain;
using UnityEngine;

namespace Topor.Audio.Infra
{
    /// <summary>
    /// Scene/prefab replacement for the legacy studio event-emitter component.
    /// It keeps the component in place on the same GameObject and exposes <see cref="Play"/> /
    /// <see cref="Stop"/> so the existing Button / UnityEvent wiring keeps working unchanged,
    /// but it routes through <see cref="IAudioService"/> instead of the legacy middleware. When no service is
    /// registered (e.g. before the Editor audio setup), every call is a silent no-op.
    /// </summary>
    public sealed class AudioEventTrigger : MonoBehaviour
    {
        public enum SoundKind
        {
            Ui = 0,
            Sfx = 1,
            Music = 2,
            Ambience = 3
        }

        [SerializeField] private SoundKind kind = SoundKind.Ui;
        [Tooltip("Audio catalog id; must exist in AudioInventoryIds.")]
        [SerializeField] private string id;
        [Tooltip("Play automatically when this GameObject is enabled (looping music/ambience).")]
        [SerializeField] private bool playOnEnable;

        private void OnEnable()
        {
            if (playOnEnable) Play();
        }

        public void Play()
        {
            IAudioService audio = AudioServiceLocator.TryGet();
            if (audio == null)
            {
                Debug.LogWarning("[Topor.Audio] AudioEventTrigger id='" + id + "' ignored: no IAudioService registered.");
                return;
            }

            switch (kind)
            {
                case SoundKind.Sfx:
                    audio.PlaySfx(id);
                    break;
                case SoundKind.Music:
                    audio.PlayMusic(id);
                    break;
                case SoundKind.Ambience:
                    audio.PlayAmbience(id);
                    break;
                default:
                    audio.PlayUi(id);
                    break;
            }
        }

        public void Stop()
        {
            IAudioService audio = AudioServiceLocator.TryGet();
            if (audio == null) return;

            if (kind == SoundKind.Music) audio.StopMusic();
            else if (kind == SoundKind.Ambience) audio.StopAmbience();
        }
    }
}
