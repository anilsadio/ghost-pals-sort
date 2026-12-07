using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class BoardModelTests
    {
        private static void Move(BoardModel board, int src, int dst)
        {
            MoveExecutor.Apply(board, src, dst, NullGameEventSink.Instance);
        }

        [Test]
        public void IsSolved_FreshBoard_IsFalse()
        {
            Assert.That(TestBoards.Build("T2:R|T2:R").IsSolved, Is.False);
        }

        [Test]
        public void IsSolved_EveryColorLocked_IsTrue()
        {
            BoardModel board = TestBoards.Build("T2:R|T2:R");

            Move(board, 1, 0);

            Assert.That(board.IsSolved, Is.True);
        }

        [Test]
        public void HasBoundTubeFor_BoundColor_ReturnsTrue()
        {
            Assert.That(TestBoards.Build("T4@R:|T4:RB").HasBoundTubeFor(PalColor.Red), Is.True);
        }

        [Test]
        public void HasBoundTubeFor_UnboundColor_ReturnsFalse()
        {
            Assert.That(TestBoards.Build("T4@R:|T4:RB").HasBoundTubeFor(PalColor.Blue), Is.False);
        }

        [Test]
        public void Clone_MoveOnClone_LeavesSourceStacksUnchanged()
        {
            BoardModel source = TestBoards.Build("T4:RG|T4:");
            BoardModel copy = source.Clone();

            Move(copy, 0, 1);

            Assert.That((source.GetTube(0).Count, source.GetTube(1).Count), Is.EqualTo((2, 0)));
        }

        [Test]
        public void Clone_LockOnClone_LeavesSourceUnlocked()
        {
            BoardModel source = TestBoards.Build("T2:R|T2:R");
            BoardModel copy = source.Clone();

            Move(copy, 1, 0);

            Assert.That((source.GetTube(0).IsLocked, source.LockedColorCount), Is.EqualTo((false, 0)));
        }

        [Test]
        public void Clone_RevealOnClone_LeavesSourcePalHidden()
        {
            BoardModel source = TestBoards.Build("T4:?BR|T4:");
            BoardModel copy = source.Clone();

            Move(copy, 0, 1);

            Assert.That(source.GetTube(0).PeekAt(0).IsHidden, Is.True);
        }

        [Test]
        public void Clone_GiverRefillOnClone_LeavesSourceQueueUnchanged()
        {
            BoardModel source = TestBoards.Build("cap=4 T4:|G1:queue=RGB");
            BoardModel copy = source.Clone();

            Move(copy, 1, 0);

            Assert.That((source.GetTube(1).GiverRemaining, source.GetTube(1).Top.Color), Is.EqualTo((2, PalColor.Red)));
        }

        [Test]
        public void Clone_GiverRefillOnClone_RefillsCloneFromSharedQueue()
        {
            BoardModel source = TestBoards.Build("cap=4 T4:|G1:queue=RGB");
            BoardModel copy = source.Clone();

            Move(copy, 1, 0);

            Assert.That((copy.GetTube(1).GiverRemaining, copy.GetTube(1).Top.Color), Is.EqualTo((1, PalColor.Green)));
        }

        [Test]
        public void Clone_CoverOpenOnClone_LeavesSourceCovered()
        {
            BoardModel source = TestBoards.Build("T2:R|T2:R|T2C(R):B");
            BoardModel copy = source.Clone();

            Move(copy, 1, 0);

            Assert.That(source.GetTube(2).IsCovered, Is.True);
        }

        [Test]
        public void CopyStateFrom_AfterMoves_RestoresSourceState()
        {
            BoardModel source = TestBoards.Build("T4:RG|T4:");
            BoardModel copy = source.Clone();
            Move(copy, 0, 1);

            copy.CopyStateFrom(source);

            Assert.That((copy.GetTube(0).Count, copy.GetTube(1).Count), Is.EqualTo((2, 0)));
        }
    }
}
