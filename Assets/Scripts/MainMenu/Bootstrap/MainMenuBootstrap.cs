using Game.Domain.Interfaces;
using Game.MainMenu.Infra.Unity;
using UnityEngine;

namespace Game.MainMenu.Bootstrap
{
    public class MainMenuBootstrap : MonoBehaviour
    {
        [SerializeField] private MainMenuUIController mainMenuController;

        private void Start()
        {
            var transition = ServiceLocator.Instance.GetService<ITransitionService>();
            mainMenuController.Configure(transition);
        }
    }
}
