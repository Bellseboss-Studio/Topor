using Game.SelectorLevel.Domain.UseCases;
using NUnit.Framework;

namespace Game.Tests.SelectorLevel
{
    public class ScrollSoundLogicTests
    {
        private const float Threshold = 0.1f;
        [Test]
        public void ShouldPlay_BelowThreshold_IsFalse()
        {
            var logic = new ScrollSoundLogic(Threshold, 1f);
            Assert.That(logic.ShouldPlay(0.09f), Is.False);
        }
        [Test]
        public void ShouldPlay_AboveThreshold_IsTrueOnce()
        {
            var logic = new ScrollSoundLogic(Threshold, 1f);
            Assert.That(logic.ShouldPlay(0.5f), Is.True);
            Assert.That(logic.ShouldPlay(0.5f), Is.False);
        }
        [Test]
        public void ShouldPlay_AfterVelocityZero_IsTrueAgain()
        {
            var logic = new ScrollSoundLogic(Threshold, 1f);
            logic.ShouldPlay(0.5f);
            logic.ShouldPlay(0f);
            Assert.That(logic.ShouldPlay(0.5f), Is.True);
        }
        [Test]
        public void Reset_ReArms()
        {
            var logic = new ScrollSoundLogic(Threshold, 1f);
            logic.ShouldPlay(0.5f);
            logic.Reset();
            Assert.That(logic.ShouldPlay(0.5f), Is.True);
        }
    }
}
