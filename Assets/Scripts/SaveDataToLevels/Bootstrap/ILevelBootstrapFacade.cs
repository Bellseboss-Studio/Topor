using Game.SaveDataToLevels.Domain.Entities;

namespace Game.SaveDataToLevels.Bootstrap
{
    public interface ILevelBootstrapFacade
    {
        void SaveLevel(LevelConfig level);
        LevelConfig GetCurrentLevel();
    }
}