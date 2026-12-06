using System.Collections.Generic;
using Game.SplashScreen.Domain.Entities;
using Game.SplashScreen.Domain.Interfaces;

namespace Game.SplashScreen.Domain.UseCases
{
    public class PlaySplashSequenceUseCase
    {
        private readonly ISplashService _splashService;

        public PlaySplashSequenceUseCase(ISplashService splashService)
        {
            _splashService = splashService;
        }

        public void Execute(List<SplashItem> sequence)
        {
            _splashService.PlaySequence(sequence);
        }
    }
}