using GhostPalsSort.Logic.Model;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class PalColorsTests
    {
        [Test]
        public void Playable_IncludesBrown()
        {
            Assert.That(PalColors.Playable, Does.Contain(PalColor.Brown));
        }

        [Test]
        public void Brown_IsAppendedAsEleven()
        {
            Assert.That((int)PalColor.Brown, Is.EqualTo(11));
        }

        [TestCase(PalColor.Brown, true)]
        [TestCase(PalColor.Black, true)]
        [TestCase(PalColor.None, false)]
        [TestCase(PalColor.Hidden, false)]
        public void IsPlayable_MatchesPlayableList(PalColor color, bool expected)
        {
            Assert.That(PalColors.IsPlayable(color), Is.EqualTo(expected));
        }
    }
}
