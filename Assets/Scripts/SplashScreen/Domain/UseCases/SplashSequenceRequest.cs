using System.Collections.Generic;
using Game.SplashScreen.Domain.Entities;

namespace Game.SplashScreen.Domain.UseCases
{
    public class SplashSequenceRequest
    {
        public IReadOnlyList<SplashItem> Items { get; }
        public string NextSceneName { get; }
        public SplashSequenceRequest(IReadOnlyList<SplashItem> items, string nextSceneName)
        {
            Items = items;
            NextSceneName = nextSceneName;
        }
    }
}
