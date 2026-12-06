using System.Collections.Generic;
using Game.SaveDataToLevels.Domain.Entities;
using Game.SaveDataToLevels.Domain.Services;
using NUnit.Framework;

namespace Game.Tests.SaveDataToLevels
{
    public class LevelConfigServiceTests
    {
        [Test]
        public void GetCurrentLevel_BeforeSave_IsNull()
        {
            var service = new LevelConfigService();
            Assert.That(service.GetCurrentLevel(), Is.Null);
        }
        [Test]
        public void SaveLevel_ThenGetCurrentLevel_ReturnsSameInstance()
        {
            var service = new LevelConfigService();
            var level = new LevelConfig(1, 60, false, new List<LevelStep>());
            service.SaveLevel(level);
            Assert.That(service.GetCurrentLevel(), Is.SameAs(level));
        }
    }
}
