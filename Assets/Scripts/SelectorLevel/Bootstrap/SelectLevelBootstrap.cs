using Game.Domain.Interfaces;
using Game.SaveDataToLevels.Bootstrap;
using Game.SelectorLevel.Infra.Unity;
using Game.Audio.Infra;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.SelectorLevel.Bootstrap
{
    public class SelectLevelBootstrap : MonoBehaviour
    {
        [Header("Dependencies")] [SerializeField]
        private ScrollSoundController scrollSoundController;

        [Header("Level Buttons")] [SerializeField]
        private LevelButtonView[] levelButtons;

        private ILevelBootstrapFacade SaveLevelService;
        private ITransitionService _transition;

        private void Start()
        {
            SaveLevelService = ServiceLocator.Instance.GetService<ILevelBootstrapFacade>();
            _transition = ServiceLocator.Instance.GetService<ITransitionService>();
            scrollSoundController.Configure(AudioServiceLocator.TryGet());

            foreach (var buttonView in levelButtons)
            {
                var config = buttonView.LevelConfig;
                buttonView.Button.onClick.AddListener(() => OnLevelSelected(config));
            }

            _transition.OcultarCortinilla();
        }

        private void OnLevelSelected(ScriptableLevelConfig config)
        {
            if (config == null)
            {
                Debug.LogWarning("LevelConfig is null.");
                return;
            }

            var levelData = config.ToDomain();
            SaveLevelService.SaveLevel(levelData);


            _transition.OnCargaFinalizada +=
                () => Debug.Log($"Level {levelData.LevelIndex} selected. Transitioning...");
            _transition.IniciarCarga(levelData.LevelIndex);
            foreach (var buttonView in levelButtons)
            {
                buttonView.Button.interactable = false;
            }

            // Aquí defines tu transición al juego (puedes usar tu TransitionService)
            // SceneManager.LoadScene("Gameplay");
        }

        private void OnDestroy()
        {
            foreach (var buttonView in levelButtons)
            {
                buttonView.Button.onClick.RemoveAllListeners();
            }
        }
    }
}
