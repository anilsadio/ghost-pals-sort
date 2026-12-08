using System;
using GhostPalsSort.Logic.Flow;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class OnboardingChainTests
    {
        [TestCase(0, true)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, false)]
        [TestCase(4, false)]
        public void SkipsWinPopup_ChainOfFour_SkipsTheFirstThree(int rawIndex, bool skips)
        {
            Assert.That(new OnboardingChain(4).SkipsWinPopup(rawIndex), Is.EqualTo(skips));
        }

        [Test]
        public void SkipsWinPopup_ChainOfOne_NeverSkips()
        {
            Assert.That(new OnboardingChain(1).SkipsWinPopup(0), Is.False);
        }

        [Test]
        public void SkipsWinPopup_PinnedLevel_NeverSkips()
        {
            Assert.That(new OnboardingChain(4).SkipsWinPopup(-1), Is.False);
        }

        [Test]
        public void Constructor_ZeroLength_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new OnboardingChain(0));
        }
    }
}
