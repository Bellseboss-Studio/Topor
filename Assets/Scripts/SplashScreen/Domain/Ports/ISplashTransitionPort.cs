using System;

namespace Game.SplashScreen.Domain.Ports
{
    public interface ISplashTransitionPort
    {
        void HideCurtain();
        void GoToScene(string sceneName);
        event Action CurtainHidden;
    }
}
