using GhostPalsSort.Presentation.Pal;
using NUnit.Framework;

namespace GhostPalsSort.Presentation.Tests
{
    public sealed class IdleRestTimingTests
    {
        [Test]
        public void RestSpeed_AtRangeEnds_IsInverseOfSeconds()
        {
            Assert.AreEqual(1f / 3f, IdleRestTiming.RestSpeed(3f, 5f, 0f), 1e-5f);
            Assert.AreEqual(1f / 5f, IdleRestTiming.RestSpeed(3f, 5f, 1f), 1e-5f);
            Assert.AreEqual(0.25f, IdleRestTiming.RestSpeed(3f, 5f, 0.5f), 1e-5f);
        }

        [Test]
        public void RestSpeed_ZeroRest_IsLargeAndFinite()
        {
            float speed = IdleRestTiming.RestSpeed(0f, 0f, 0.5f);
            Assert.Greater(speed, 100f);
            Assert.IsFalse(float.IsInfinity(speed));
        }

        [Test]
        public void RestSpeed_ClampsRandom()
        {
            Assert.AreEqual(1f / 5f, IdleRestTiming.RestSpeed(3f, 5f, 7f), 1e-5f);
        }

        [Test]
        public void RestShare_IsRestOverCycle()
        {
            Assert.AreEqual(0.8f, IdleRestTiming.RestShare(3f, 5f, 1f), 1e-5f);
            Assert.AreEqual(0f, IdleRestTiming.RestShare(0f, 0f, 1f), 1e-5f);
            Assert.AreEqual(0f, IdleRestTiming.RestShare(0f, 0f, 0f), 1e-5f);
        }
    }
}
