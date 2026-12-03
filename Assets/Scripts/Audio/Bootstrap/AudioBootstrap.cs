using Topor.Audio.Domain;
using Topor.Audio.Infra;
using UnityEngine;
using UnityEngine.Audio;

namespace Topor.Audio.Bootstrap
{
    /// <summary>
    /// Self-registering audio boot. Runs once before the first scene, creates a persistent root,
    /// initializes <see cref="UnityAudioService"/> and registers it in the project ServiceLocator.
    /// The catalog and mixer are loaded from Resources so no scene wiring is needed for S3;
    /// both resolve to null harmlessly before the Editor setup step has generated them.
    /// </summary>
    public static class AudioBootstrap
    {
        private static bool _initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (_initialized) return;
            _initialized = true;

            if (IsAlreadyRegistered()) return;

            AudioCatalog catalog = Resources.Load<AudioCatalog>("AudioCatalog");
            if (catalog == null)
            {
                Debug.LogWarning("[Topor.Audio] AudioCatalog not found in a Resources folder; " +
                                 "audio service not registered. Run Topor/Setup/Audio Import Settings.");
                return;
            }

            AudioMixer mixer = Resources.Load<AudioMixer>("ToporMixer");

            var root = new GameObject("[ToporAudioRoot]");
            Object.DontDestroyOnLoad(root);

            var service = root.AddComponent<UnityAudioService>();
            service.Initialize(catalog, mixer);
            ServiceLocator.Instance.RegisterService<IAudioService>(service);
        }

        private static bool IsAlreadyRegistered()
        {
            try
            {
                ServiceLocator.Instance.GetService<IAudioService>();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
