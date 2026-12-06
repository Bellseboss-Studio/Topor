using System.Collections.Generic;
using System.Linq;
using Game.Domain.Interfaces;
using Game.SplashScreen.Domain.Entities;
using Game.SplashScreen.Domain.UseCases;
using Game.SplashScreen.Infra.Unity;
using UnityEngine;

namespace Game.SplashScreen.Bootstrap
{
    public class SplashBootstrap : MonoBehaviour
    {
        [SerializeField] private SplashService splashService;
        [SerializeField] private List<SplashScreenSerializable> imagesToShow;
        [SerializeField] private string nextSceneName = "MainMenu";

        private PlaySplashSequenceUseCase _useCase;
        private TransitionSplashAdapter _adapter;
        private void Start()
        {
            _adapter = new TransitionSplashAdapter(ServiceLocator.Instance.GetService<ITransitionService>());
            List<SplashItem> items = imagesToShow.Select(image => new SplashItem(SplashType.Image, image.imageName, image.timeToTransition)).ToList();
            _useCase = new PlaySplashSequenceUseCase(splashService, _adapter, new SplashSequenceRequest(items, nextSceneName));
            _useCase.Execute();
        }

        private void OnDestroy()
        {
            if (_useCase != null) _useCase.Dispose();
            if (_adapter != null) _adapter.Dispose();
        }
    }
}
