using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules.Tube;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class TubeRuleTests
    {
        // OpenAccess

        [Test]
        public void CanSelect_OpenAccess_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:RG");

            Assert.That(OpenAccess.Instance.CanSelect(board.GetTube(0)), Is.True);
        }

        [Test]
        public void CanReceive_OpenAccess_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:RG");

            Assert.That(OpenAccess.Instance.CanReceive(board.GetTube(0)), Is.True);
        }

        [Test]
        public void TryOpen_OpenAccess_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RG");

            Assert.That(OpenAccess.Instance.TryOpen(board.GetTube(0), PalColor.Red), Is.False);
        }

        // AnyColorLock

        [Test]
        public void CanLock_AnyColorFullSingleColor_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:RRRR");

            Assert.That(AnyColorLock.Instance.CanLock(board.GetTube(0), board), Is.True);
        }

        [Test]
        public void CanLock_AnyColorBelowCapacity_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RRR");

            Assert.That(AnyColorLock.Instance.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_AnyColorMixedFull_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RRRG");

            Assert.That(AnyColorLock.Instance.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_AnyColorEmptyTube_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:");

            Assert.That(AnyColorLock.Instance.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_AnyColorWhenColorTubeExistsElsewhere_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RRRR|T4@R:");

            Assert.That(AnyColorLock.Instance.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_AnyColorWhenColorTubeIsForOtherColor_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:RRRR|T4@G:");

            Assert.That(AnyColorLock.Instance.CanLock(board.GetTube(0), board), Is.True);
        }

        // BoundColorLock

        [Test]
        public void CanLock_BoundFullOfBoundColor_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4@R:RRRR");

            Assert.That(BoundColorLock.Instance.CanLock(board.GetTube(0), board), Is.True);
        }

        [Test]
        public void CanLock_BoundFullOfOtherColor_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4@R:GGGG");

            Assert.That(BoundColorLock.Instance.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_BoundMixedFull_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4@R:RRRG");

            Assert.That(BoundColorLock.Instance.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_BoundBelowCapacity_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4@R:RRR");

            Assert.That(BoundColorLock.Instance.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_BoundEmpty_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4@R:");

            Assert.That(BoundColorLock.Instance.CanLock(board.GetTube(0), board), Is.False);
        }

        // NeverLock

        [Test]
        public void CanLock_NeverLockOnFullSingleColor_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RRRR");

            Assert.That(NeverLock.Instance.CanLock(board.GetTube(0), board), Is.False);
        }

        // StaticStack

        [Test]
        public void FreeSlots_PartiallyFilledTube_ReturnsCapacityMinusCount()
        {
            BoardModel board = TestBoards.Build("T4:RG");

            Assert.That(StaticStack.Instance.FreeSlots(board.GetTube(0)), Is.EqualTo(2));
        }

        [Test]
        public void FreeSlots_FullTube_ReturnsZero()
        {
            BoardModel board = TestBoards.Build("T4:RGBR");

            Assert.That(StaticStack.Instance.FreeSlots(board.GetTube(0)), Is.EqualTo(0));
        }

        [Test]
        public void FreeSlots_EmptyTube_ReturnsCapacity()
        {
            BoardModel board = TestBoards.Build("T4:");

            Assert.That(StaticStack.Instance.FreeSlots(board.GetTube(0)), Is.EqualTo(4));
        }

        [Test]
        public void CanBeEmptyTarget_StaticStack_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:");

            Assert.That(StaticStack.Instance.CanBeEmptyTarget(board.GetTube(0)), Is.True);
        }

        [Test]
        public void OnTopTaken_StaticStack_ReturnsKindNone()
        {
            BoardModel board = TestBoards.Build("T4:RG");

            SupplyResult result = StaticStack.Instance.OnTopTaken(board.GetTube(0));

            Assert.That(result.Kind, Is.EqualTo(SupplyResultKind.None));
        }

        [Test]
        public void OnTopTaken_StaticStack_ReturnsZeroCount()
        {
            BoardModel board = TestBoards.Build("T4:RG");

            SupplyResult result = StaticStack.Instance.OnTopTaken(board.GetTube(0));

            Assert.That(result.Count, Is.EqualTo(0));
        }
    }
}
