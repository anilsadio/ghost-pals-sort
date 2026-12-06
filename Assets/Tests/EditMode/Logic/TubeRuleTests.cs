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

        // CoveredAccess

        [Test]
        public void CanSelect_CoveredAccessOnCoveredTube_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4C(B):RG");

            Assert.That(CoveredAccess.Instance.CanSelect(board.GetTube(0)), Is.False);
        }

        [Test]
        public void CanReceive_CoveredAccessOnCoveredTube_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4C(B):RG");

            Assert.That(CoveredAccess.Instance.CanReceive(board.GetTube(0)), Is.False);
        }

        [Test]
        public void TryOpen_RequiredColor_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4C(B):RG");

            Assert.That(CoveredAccess.Instance.TryOpen(board.GetTube(0), PalColor.Blue), Is.True);
        }

        [Test]
        public void TryOpen_RequiredColor_UncoversTube()
        {
            BoardModel board = TestBoards.Build("T4C(B):RG");

            CoveredAccess.Instance.TryOpen(board.GetTube(0), PalColor.Blue);

            Assert.That(board.GetTube(0).IsCovered, Is.False);
        }

        [Test]
        public void TryOpen_OtherColor_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4C(B):RG");

            Assert.That(CoveredAccess.Instance.TryOpen(board.GetTube(0), PalColor.Red), Is.False);
        }

        [Test]
        public void TryOpen_OtherColor_KeepsTubeCovered()
        {
            BoardModel board = TestBoards.Build("T4C(B):RG");

            CoveredAccess.Instance.TryOpen(board.GetTube(0), PalColor.Red);

            Assert.That(board.GetTube(0).IsCovered, Is.True);
        }

        [Test]
        public void TryOpen_AlreadyOpenedTube_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4C(B):RG");
            CoveredAccess.Instance.TryOpen(board.GetTube(0), PalColor.Blue);

            Assert.That(CoveredAccess.Instance.TryOpen(board.GetTube(0), PalColor.Blue), Is.False);
        }

        [Test]
        public void CanSelectAndReceive_CoveredAccessAfterOpening_ReturnTrue()
        {
            BoardModel board = TestBoards.Build("T4C(B):RG");
            CoveredAccess.Instance.TryOpen(board.GetTube(0), PalColor.Blue);

            TubeModel tube = board.GetTube(0);
            Assert.That(CoveredAccess.Instance.CanSelect(tube) && CoveredAccess.Instance.CanReceive(tube), Is.True);
        }

        // GiverQueue

        [Test]
        public void FreeSlots_GiverWithOneVisiblePalOfThreeSlots_ReturnsTwo()
        {
            BoardModel board = TestBoards.Build("cap=4 G3:queue=R");

            Assert.That(GiverQueue.Instance.FreeSlots(board.GetTube(0)), Is.EqualTo(2));
        }

        [Test]
        public void FreeSlots_FullVisibleArea_ReturnsZero()
        {
            BoardModel board = TestBoards.Build("cap=4 G2:queue=RGB");

            Assert.That(GiverQueue.Instance.FreeSlots(board.GetTube(0)), Is.EqualTo(0));
        }

        [Test]
        public void FreeSlots_ClosedGiver_ReturnsZero()
        {
            BoardModel board = TestBoards.Build("cap=4 G2:queue=R");
            board.GetTube(0).IsClosed = true;

            Assert.That(GiverQueue.Instance.FreeSlots(board.GetTube(0)), Is.EqualTo(0));
        }

        [Test]
        public void CanBeEmptyTarget_GiverQueue_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("cap=4 G2:queue=R");

            Assert.That(GiverQueue.Instance.CanBeEmptyTarget(board.GetTube(0)), Is.False);
        }

        [Test]
        public void OnTopTaken_VisiblePalsRemain_ReturnsKindNone()
        {
            BoardModel board = TestBoards.Build("cap=4 G2:queue=RGB");
            board.GetTube(0).Pop();

            Assert.That(GiverQueue.Instance.OnTopTaken(board.GetTube(0)).Kind, Is.EqualTo(SupplyResultKind.None));
        }

        [Test]
        public void OnTopTaken_VisibleEmptyWithMoreInQueue_ReturnsRefilledWithMinCount()
        {
            BoardModel board = TestBoards.Build("cap=4 G2:queue=RGBYW");
            TubeModel giver = board.GetTube(0);
            giver.Pop();
            giver.Pop();

            SupplyResult result = GiverQueue.Instance.OnTopTaken(giver);

            Assert.That((result.Kind, result.Count), Is.EqualTo((SupplyResultKind.Refilled, 2)));
        }

        [Test]
        public void OnTopTaken_VisibleEmptyWithOneInQueue_RefillsOnlyOne()
        {
            BoardModel board = TestBoards.Build("cap=4 G2:queue=RGB");
            TubeModel giver = board.GetTube(0);
            giver.Pop();
            giver.Pop();

            SupplyResult result = GiverQueue.Instance.OnTopTaken(giver);

            Assert.That(result.Count, Is.EqualTo(1));
        }

        [Test]
        public void OnTopTaken_Refill_PutsRevealedPalsInVisibleArea()
        {
            BoardModel board = TestBoards.Build("cap=4 G1:queue=R?G");
            TubeModel giver = board.GetTube(0);
            giver.Pop();

            GiverQueue.Instance.OnTopTaken(giver);

            Assert.That((giver.Count, giver.Top.IsHidden), Is.EqualTo((1, false)));
        }

        [Test]
        public void OnTopTaken_VisibleEmptyAndQueueExhausted_ReturnsClosed()
        {
            BoardModel board = TestBoards.Build("cap=4 G2:queue=R");
            TubeModel giver = board.GetTube(0);
            giver.Pop();

            Assert.That(GiverQueue.Instance.OnTopTaken(giver).Kind, Is.EqualTo(SupplyResultKind.Closed));
        }

        [Test]
        public void OnTopTaken_VisibleEmptyAndQueueExhausted_MarksGiverClosed()
        {
            BoardModel board = TestBoards.Build("cap=4 G2:queue=R");
            TubeModel giver = board.GetTube(0);
            giver.Pop();

            GiverQueue.Instance.OnTopTaken(giver);

            Assert.That(giver.IsClosed, Is.True);
        }

        // Tall tubes: a tube completes only with every Pal of its color

        [Test]
        public void CanLock_AnyColorTallTubeHoldingAllPalsOfColor_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("cap=4 T10:RRRRRRRRRR|T4:");

            Assert.That(AnyColorLock.Instance.CanLock(board.GetTube(0), board), Is.True);
        }

        [Test]
        public void CanLock_AnyColorFullTubeHoldingPartOfTallColor_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("cap=4 T4:RRRR|T10:RRRRRR");

            Assert.That(AnyColorLock.Instance.CanLock(board.GetTube(0), board), Is.False);
        }
    }
}
