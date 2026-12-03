namespace Topor.Audio.Domain
{
    /// <summary>Logical mixer buses. Order matches the exposed mixer parameters.</summary>
    public enum AudioBus
    {
        Master = 0,
        Music = 1,
        Sfx = 2,
        Ui = 3
    }
}
