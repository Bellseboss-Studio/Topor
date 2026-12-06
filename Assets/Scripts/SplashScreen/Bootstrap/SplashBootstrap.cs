using System.Collections.Generic;
using System.Linq;
using Game.Domain.Interfaces;
using Game.SplashScreen.Domain.Entities;
using Game.SplashScreen.Domain.Interfaces;
using Game.SplashScreen.Infra.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.SplashScreen.Bootstrap
{
    public class SplashBootstrap : MonoBehaviour
    {
        [SerializeField] private SplashService splashService;
        [SerializeField] private List<SplashScreenSerializable> imagesToShow;

        private ISplashService _iSplashService;
        private ITransitionService _transitionService;
        private List<SplashItem> _splashItems;

        private void Start()
        {
            _transitionService = ServiceLocator.Instance.GetService<ITransitionService>();
            _iSplashService = splashService;

            // Generar la secuencia de items del splash
            _splashItems = imagesToShow
                .Select(image => new SplashItem(SplashType.Image, image.imageName, image.timeToTransition))
                .ToList();

            // Suscribirse al evento de finalización del splash
            _iSplashService.OnSplashEnded += OnSplashEnded;

            // Suscribirse a la transición
            _transitionService.OnCargaFinalizada += OnTransitionFinished;

            // Ocultar la cortinilla para mostrar el splash
            _transitionService.OcultarCortinilla();
        }

        // Debe ser un método de la clase: una local function crea un delegado distinto en cada Start()
        // y no se puede desuscribir, así que el evento se quedaba apuntando a este objeto para siempre.
        private void OnTransitionFinished()
        {
            if (_iSplashService != null && splashService != null)
            {
                _iSplashService.PlaySequence(_splashItems);
            }
        }

        private void OnSplashEnded()
        {
            _iSplashService.OnSplashEnded -= OnSplashEnded;
            _transitionService.OnCargaFinalizada -= OnTransitionFinished;

            SceneManager.LoadScene("MainMenu");
        }

        private void OnDestroy()
        {
            // Seguridad adicional
            _iSplashService.OnSplashEnded -= OnSplashEnded;
            _transitionService.OnCargaFinalizada -= OnTransitionFinished;
        }
    }
}
