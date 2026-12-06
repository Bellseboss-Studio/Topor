using System;
using System.Collections.Generic;
using Game.SplashScreen.Domain.Entities;
using Game.SplashScreen.Domain.Interfaces;
namespace Game.Tests.SplashScreen.Fakes
{
    public class FakeSplashService : ISplashService
    {
        public readonly List<List<SplashItem>> PlayedSequences = new List<List<SplashItem>>();
        public int PlayCount => PlayedSequences.Count;
        public event Action OnSplashStarted;
        public event Action OnSplashEnded;
        public void PlaySequence(List<SplashItem> sequence) => PlayedSequences.Add(sequence);
        public void Skip() { }
        public void RaiseStarted() => OnSplashStarted?.Invoke();
        public void RaiseSplashEnded() => OnSplashEnded?.Invoke();
    }
}
