using GhostPalsSort.Logic.Model;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class LevelDataFactoryFromRowsTests
    {
        [Test]
        public void FromRows_OneStringPerTube_BuildsThatManyTubes()
        {
            LevelData level = LevelDataFactory.FromRows(4, "RRB", "GG", "");

            Assert.That(level.Tubes.Count, Is.EqualTo(3));
        }

        [Test]
        public void FromRows_Capacity_AppliesToEveryTube()
        {
            LevelData level = LevelDataFactory.FromRows(5, "R", "");

            Assert.That((level.Tubes[0].Capacity, level.Tubes[1].Capacity), Is.EqualTo((5, 5)));
        }

        [Test]
        public void FromRows_Row_ReadsBottomToTop()
        {
            LevelData level = LevelDataFactory.FromRows(4, "RRB");

            Assert.That(level.Tubes[0].Contents[2].Color, Is.EqualTo(PalColor.Blue));
        }

        [Test]
        public void FromRows_QuestionMark_MarksNextPalMystery()
        {
            LevelData level = LevelDataFactory.FromRows(4, "R?G");

            Assert.That((level.Tubes[0].Contents[0].IsMystery, level.Tubes[0].Contents[1].IsMystery), Is.EqualTo((false, true)));
        }

        [Test]
        public void FromRows_EmptyRow_IsEmptyTube()
        {
            LevelData level = LevelDataFactory.FromRows(4, "");

            Assert.That(level.Tubes[0].Contents.Count, Is.EqualTo(0));
        }
    }
}
