using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class StateHasherTests
    {
        private static ulong Hash(string dsl)
        {
            BoardModel board = TestBoards.Build(dsl);
            return new StateHasher(board.TubeCount).Hash(board);
        }

        [Test]
        public void Hash_SameLevelTwice_IsEqual()
        {
            Assert.That(Hash("T4:RG|T4:B|T4:"), Is.EqualTo(Hash("T4:RG|T4:B|T4:")));
        }

        [Test]
        public void Hash_PlainTargetsSwapped_IsEqual()
        {
            Assert.That(Hash("T4:RG|T4:B|T4:"), Is.EqualTo(Hash("T4:|T4:B|T4:RG")));
        }

        [Test]
        public void Hash_DifferentContents_Differs()
        {
            Assert.That(Hash("T4:RG|T4:B|T4:"), Is.Not.EqualTo(Hash("T4:GR|T4:B|T4:")));
        }

        [Test]
        public void Hash_HiddenFlagDiffers_Differs()
        {
            Assert.That(Hash("T4:?RG|T4:"), Is.Not.EqualTo(Hash("T4:RG|T4:")));
        }

        [Test]
        public void Hash_BoundTubesSwapped_Differs()
        {
            Assert.That(Hash("T4@R:R|T4@B:B|T4:"), Is.Not.EqualTo(Hash("T4@B:B|T4@R:R|T4:")));
        }

        [Test]
        public void Hash_CoveredTubeSwappedWithPlainTarget_Differs()
        {
            Assert.That(Hash("T4C(B):RG|T4:B|T4:"), Is.Not.EqualTo(Hash("T4:B|T4C(B):RG|T4:")));
        }

        [Test]
        public void Hash_ReservesSwapped_Differs()
        {
            Assert.That(Hash("T4:R|R2:G|R2:"), Is.Not.EqualTo(Hash("T4:R|R2:|R2:G")));
        }
    }
}
