using GhostPalsSort.App.Services;
using NUnit.Framework;

namespace GhostPalsSort.App.Tests
{
    public sealed class DisplayFrameRateTests
    {
        [TestCase(120.0, 120)]
        [TestCase(59.94, 60)]
        [TestCase(0.0, 60)]
        [TestCase(-1.0, 60)]
        public void ToTargetFrameRate_RoundsOrFallsBack(double refreshRate, int expected)
        {
            Assert.AreEqual(expected, DisplayFrameRate.ToTargetFrameRate(refreshRate));
        }
    }
}
