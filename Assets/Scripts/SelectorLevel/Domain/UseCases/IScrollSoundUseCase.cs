namespace Game.SelectorLevel.Domain.UseCases
{
    public interface IScrollSoundUseCase
    {
        bool ShouldPlay(float velocity);
        void Reset();
    }
}