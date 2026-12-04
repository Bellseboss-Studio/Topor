using UnityEngine;

public class LevelController : MonoBehaviour
{
    [SerializeField] private LevelStartController levelStartController;
    [SerializeField] private NextScene nextScene;
    
    public void StartLevel()
    {
        //oportinity to add some logic before start the level
        if (ServiceLocatorGuard.TryGet<ISaveDataToLevels>(out var save))
        {
            save.SaveData(levelStartController);
        }

        // Progress must not be the gate that keeps the player out of the level.
        nextScene.NextTo(levelStartController.LevelIndex);
    }
}