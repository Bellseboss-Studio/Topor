using System;
using System.Collections.Generic;
using Game.SplashScreen.Domain.Entities;

namespace Game.SplashScreen.Domain.Interfaces
{
    public interface ISplashService
    {
        void PlaySequence(List<SplashItem> sequence);
        void Skip();
        event Action OnSplashStarted;
        event Action OnSplashEnded;
    }
}