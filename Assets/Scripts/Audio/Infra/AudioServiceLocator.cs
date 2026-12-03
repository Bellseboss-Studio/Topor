using Topor.Audio.Domain;

namespace Topor.Audio.Infra
{
    /// <summary>
    /// Null-safe access to the registered audio service.
    /// <see cref="ServiceLocator.GetService{T}"/> throws when nothing is registered; this helper
    /// converts that into <c>null</c> so gameplay call sites can no-op before the bootstrap has
    /// run (or before the manual Editor audio setup produced a catalog).
    /// </summary>
    public static class AudioServiceLocator
    {
        public static IAudioService TryGet()
        {
            try
            {
                return ServiceLocator.Instance.GetService<IAudioService>();
            }
            catch
            {
                return null;
            }
        }
    }
}
