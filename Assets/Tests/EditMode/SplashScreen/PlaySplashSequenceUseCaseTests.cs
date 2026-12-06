using System.Collections.Generic;
using Game.SplashScreen.Domain.Entities;
using Game.SplashScreen.Domain.UseCases;
using Game.Tests.SplashScreen.Fakes;
using NUnit.Framework;

namespace Game.Tests.SplashScreen
{
    public class PlaySplashSequenceUseCaseTests
    {
        private FakeSplashService _splash;
        private FakeTransitionPort _port;

        private PlaySplashSequenceUseCase CreateUseCase()
        {
            _splash = new FakeSplashService();
            _port = new FakeTransitionPort();
            var request = new SplashSequenceRequest(
                new List<SplashItem> { new SplashItem(SplashType.Image, "logo", 1f) }, "MainMenu");
            return new PlaySplashSequenceUseCase(_splash, _port, request);
        }
        [Test]
        public void Execute_HidesCurtain_AndDoesNotPlayBeforeItEnds()
        {
            CreateUseCase().Execute();
            Assert.That(_port.HideCurtainCalls, Is.EqualTo(1));
            Assert.That(_splash.PlayedSequences, Is.Empty);
        }
        [Test]
        public void CurtainHidden_PlaysSequenceOnce()
        {
            var useCase = CreateUseCase();
            useCase.Execute();
            _port.RaiseCurtainHidden();
            _port.RaiseCurtainHidden();
            Assert.That(_splash.PlayCount, Is.EqualTo(1));
        }
        [Test]
        public void SplashEnded_NavigatesToRequestedScene()
        {
            CreateUseCase().Execute();
            _splash.RaiseSplashEnded();
            Assert.That(_port.NavigatedScenes, Is.EqualTo(new[] { "MainMenu" }));
        }
        [Test]
        public void SplashEndedTwice_NavigatesOnce()
        {
            CreateUseCase().Execute();
            _splash.RaiseSplashEnded();
            _splash.RaiseSplashEnded();
            Assert.That(_port.NavigatedScenes.Count, Is.EqualTo(1));
        }
    }
}
