using Game.MainMenu.Infra.Unity;
using Game.TransitionService.Bootstrap;
using UnityEngine;

namespace Game.MainMenu.Bootstrap
{
    public class MainMenuBootstrap : MonoBehaviour
    {
        [SerializeField] private MainMenuUIController mainMenuController;

        private void Start()
        {
            var transition = ServiceLocator.Instance.GetService<ITransitionServiceBoostrap>();
            mainMenuController.Configure(transition);
        }
    }
}