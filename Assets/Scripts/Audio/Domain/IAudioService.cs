namespace Topor.Audio.Domain
{
    /// <summary>
    /// Audio contract. UnityEngine-free: the Infra layer supplies the
    /// implementation. Unknown ids are a logged no-op, never an exception.
    /// </summary>
    public interface IAudioService
    {
        void PlayMusic(string musicId, float fadeSeconds = 0.5f);
        void StopMusic(float fadeSeconds = 0.5f);
        void SetMusicLayer(string layerId, float volume01, bool quantizeToBar = true);
        void PlayAmbience(string ambienceId, float fadeSeconds = 1f);
        void StopAmbience(float fadeSeconds = 1f);
        void PlaySfx(string soundId, float volume01 = 1f, float pitch = 1f);
        void PlayUi(string soundId);
        float GetVolume(AudioBus bus);
        void SetVolume(AudioBus bus, float value01);
    }
}
