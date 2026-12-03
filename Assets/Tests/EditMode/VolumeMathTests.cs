using NUnit.Framework;
using Topor.Audio.Domain;

namespace Topor.Audio.Tests
{
    /// <summary>
    /// Locks the resolved 20*log10 mapping (decision: "Resolved volume mapping conflict: 20log10, not squared").
    /// 0.5 must be -6.02 dB, not -12.04 dB.
    /// </summary>
    public class VolumeMathTests
    {
        private const float Tolerance = 1e-3f;

        [Test]
        public void FullVolume_IsZeroDb()
        {
            Assert.That(VolumeMath.LinearToDb(1f), Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void HalfVolume_IsMinusSixDb()
        {
            Assert.That(VolumeMath.LinearToDb(0.5f), Is.EqualTo(-6.0206f).Within(Tolerance));
        }

        [Test]
        public void ZeroVolume_IsFloorDb()
        {
            Assert.That(VolumeMath.LinearToDb(0f), Is.EqualTo(-80f).Within(1e-4f));
        }

        [Test]
        public void NegativeInput_ClampsToFloor()
        {
            Assert.That(VolumeMath.LinearToDb(-0.5f), Is.EqualTo(-80f).Within(1e-4f));
        }

        [Test]
        public void AboveOne_ClampsToZero()
        {
            Assert.That(VolumeMath.LinearToDb(1.7f), Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void Result_IsAlwaysWithinFloorAndCeiling()
        {
            for (float v = -1f; v <= 2f; v += 0.05f)
            {
                float db = VolumeMath.LinearToDb(v);
                Assert.That(db, Is.InRange(-80f, 0f), "input " + v);
            }
        }

        [Test]
        public void Mapping_IsMonotonicNonDecreasing()
        {
            float previous = -81f;
            for (float v = 0.001f; v <= 1f; v += 0.01f)
            {
                float db = VolumeMath.LinearToDb(v);
                Assert.That(db, Is.GreaterThanOrEqualTo(previous - 1e-4f), "input " + v);
                previous = db;
            }
        }
    }
}
