using System;
using System.Collections.Generic;
using Game.SplashScreen.Domain.Ports;

namespace Game.Tests.SplashScreen.Fakes
{
    public class FakeTransitionPort : ISplashTransitionPort
    {
        public readonly List<string> NavigatedScenes = new List<string>();
        public int HideCurtainCalls;
        public event Action CurtainHidden;
        public void HideCurtain() => HideCurtainCalls++;
        public void GoToScene(string sceneName) => NavigatedScenes.Add(sceneName);
        public void RaiseCurtainHidden() => CurtainHidden?.Invoke();
    }
}
