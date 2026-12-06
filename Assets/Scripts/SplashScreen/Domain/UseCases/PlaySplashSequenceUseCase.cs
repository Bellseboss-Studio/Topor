using System;
using System.Collections.Generic;
using Game.SplashScreen.Domain.Entities;
using Game.SplashScreen.Domain.Interfaces;
using Game.SplashScreen.Domain.Ports;

namespace Game.SplashScreen.Domain.UseCases
{
    public class PlaySplashSequenceUseCase : IDisposable
    {
        private readonly ISplashService _splash;
        private readonly ISplashTransitionPort _port;
        private readonly SplashSequenceRequest _request;
        private bool _started;

        public PlaySplashSequenceUseCase(ISplashService splash, ISplashTransitionPort port, SplashSequenceRequest request)
        {
            _splash = splash;
            _port = port;
            _request = request;
        }
        public void Execute()
        {
            if (_started) return;
            _started = true;
            _splash.OnSplashEnded += HandleSplashEnded;
            _port.CurtainHidden += HandleCurtainHidden;
            _port.HideCurtain();
        }
        private void HandleCurtainHidden()
        {
            _port.CurtainHidden -= HandleCurtainHidden;
            _splash.PlaySequence(new List<SplashItem>(_request.Items));
        }
        private void HandleSplashEnded()
        {
            _splash.OnSplashEnded -= HandleSplashEnded;
            _port.GoToScene(_request.NextSceneName);
        }
        public void Dispose()
        {
            _splash.OnSplashEnded -= HandleSplashEnded;
            _port.CurtainHidden -= HandleCurtainHidden;
        }
    }
}
