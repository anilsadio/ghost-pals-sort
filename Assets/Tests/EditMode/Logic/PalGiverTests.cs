using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class PalGiverTests
    {
        private RecordingEventSink m_Sink;

        [SetUp]
        public void SetUp()
        {
            m_Sink = new RecordingEventSink();
        }

        // Start state

        [Test]
        public void Build_MysteryPalInGiverVisibleArea_IsRevealed()
        {
            BoardModel board = TestBoards.Build("T4:|G2:queue=?RG");

            Assert.That(board.GetTube(1).PeekAt(0).IsHidden, Is.False);
        }

        [Test]
        public void Build_QueueLongerThanSlots_FillsVisibleSlots()
        {
            BoardModel board = TestBoards.Build("T4:|G2:queue=RGBY");

            Assert.That(board.GetTube(1).Count, Is.EqualTo(2));
        }

        [Test]
        public void Build_QueueShorterThanSlots_FillsOnlyQueueLength()
        {
            BoardModel board = TestBoards.Build("T4:|G3:queue=RG");

            Assert.That(board.GetTube(1).Count, Is.EqualTo(2));
        }

        [Test]
        public void Reader_AtStart_CounterShowsPalsStillWaiting()
        {
            BoardModel board = TestBoards.Build("T4:|G2:queue=RGBY");

            Assert.That(board.GetTube(1).GiverRemaining, Is.EqualTo(2));
        }

        [Test]
        public void GetTopGroup_GiverVisibleArea_UsesNormalGroupRules()
        {
            BoardModel board = TestBoards.Build("T4:|G3:queue=RGG");

            Assert.That(MoveRules.GetTopGroup(board.GetTube(1)).Count, Is.EqualTo(2));
        }

        // Place on top

        [Test]
        public void IsValidTarget_GiverWithFreeSlotAndMatchingTop_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:GR|G2:queue=R");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Red), Is.True);
        }

        [Test]
        public void IsValidTarget_GiverWithMismatchedTop_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RB|G2:queue=R");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Blue), Is.False);
        }

        [Test]
        public void IsValidTarget_GiverWithoutFreeSlot_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:GR|G2:queue=RR");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Red), Is.False);
        }

        [Test]
        public void Apply_PlaceOnGiverTop_AddsPalToVisibleArea()
        {
            BoardModel board = TestBoards.Build("T4:GR|G2:queue=R");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(board.GetTube(1).Count, Is.EqualTo(2));
        }

        [Test]
        public void Apply_PlaceOnGiverTop_DoesNotLockGiver()
        {
            BoardModel board = TestBoards.Build("T4:GR|G2:queue=R");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That((outcome.Locked, board.GetTube(1).IsLocked), Is.EqualTo((false, false)));
        }

        [Test]
        public void Apply_PlaceOnGiverTop_IsReversible()
        {
            BoardModel board = TestBoards.Build("T4:GR|G2:queue=R");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(outcome.Irreversible, Is.False);
        }

        [Test]
        public void Apply_PartialPlaceOnGiver_MovesOnlyFreeSlotCount()
        {
            BoardModel board = TestBoards.Build("T4:GRR|G2:queue=R");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That((outcome.Moved, outcome.Returned), Is.EqualTo((1, 1)));
        }

        // Refill

        [Test]
        public void Apply_TakingOnlyPartOfVisibleArea_DoesNotRefill()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G2:queue=RGBY");

            MoveExecutor.Apply(board, 2, 0, m_Sink);

            Assert.That(m_Sink.CountOf(EventKind.GiverRefilled), Is.EqualTo(0));
        }

        [Test]
        public void Apply_TakingOnlyPartOfVisibleArea_KeepsCounterUnchanged()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G2:queue=RGBY");

            MoveExecutor.Apply(board, 2, 0, m_Sink);

            Assert.That(board.GetTube(2).GiverRemaining, Is.EqualTo(2));
        }

        [Test]
        public void Apply_EmptyingVisibleArea_RefillsMinOfSlotsAndRemaining()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G2:queue=GGBBY");

            MoveExecutor.Apply(board, 2, 0, m_Sink);

            Assert.That(board.GetTube(2).Count, Is.EqualTo(2));
        }

        [Test]
        public void Apply_EmptyingVisibleAreaWithFewerRemainingThanSlots_RefillsOnlyRemaining()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G2:queue=GGB");

            MoveExecutor.Apply(board, 2, 0, m_Sink);

            Assert.That(board.GetTube(2).Count, Is.EqualTo(1));
        }

        [Test]
        public void Apply_Refill_EmitsGiverRefilledWithCountAndRemaining()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G2:queue=GGBBY");

            MoveExecutor.Apply(board, 2, 0, m_Sink);

            GiverRefilledMessage message = m_Sink.Last<GiverRefilledMessage>();
            Assert.That((message.TubeId, message.Count, message.Remaining), Is.EqualTo((2, 2, 1)));
        }

        [Test]
        public void Apply_Refill_EmitsAfterPalsMoved()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G2:queue=GGBBY");

            MoveExecutor.Apply(board, 2, 0, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.GiverRefilled);
        }

        [Test]
        public void Apply_Refill_UpdatesCounter()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G2:queue=GGBBY");

            MoveExecutor.Apply(board, 2, 0, m_Sink);

            Assert.That(board.GetTube(2).GiverRemaining, Is.EqualTo(1));
        }

        [Test]
        public void Apply_Refill_NewPalsAreNextInQueueOrder()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G2:queue=GGBY");

            MoveExecutor.Apply(board, 2, 0, m_Sink);

            TubeModel giver = board.GetTube(2);
            Assert.That((giver.PeekAt(0).Color, giver.PeekAt(1).Color), Is.EqualTo((PalColor.Blue, PalColor.Yellow)));
        }

        [Test]
        public void Apply_Refill_ArrivingMysteryPalIsRevealed()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G1:queue=R?G");

            MoveExecutor.Apply(board, 2, 0, m_Sink);

            Assert.That(board.GetTube(2).Top.IsHidden, Is.False);
        }

        [Test]
        public void Apply_Refill_IsIrreversible()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G2:queue=GGBBY");

            MoveOutcome outcome = MoveExecutor.Apply(board, 2, 0, m_Sink);

            Assert.That(outcome.Irreversible, Is.True);
        }

        [Test]
        public void Apply_Refill_GiverIsNotClosed()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G2:queue=GGBBY");

            MoveExecutor.Apply(board, 2, 0, m_Sink);

            Assert.That(board.GetTube(2).IsClosed, Is.False);
        }

        // Closing

        [Test]
        public void Apply_TakingLastPalsWithEmptyQueue_ClosesGiver()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(board.GetTube(1).IsClosed, Is.True);
        }

        [Test]
        public void Apply_TakingLastPalsWithEmptyQueue_EmitsGiverClosedNotRefilled()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.GiverClosed);
        }

        [Test]
        public void Apply_Close_ReportsGiverTubeId()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(m_Sink.Last<GiverClosedMessage>().TubeId, Is.EqualTo(1));
        }

        [Test]
        public void Apply_Close_IsIrreversible()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=R");

            MoveOutcome outcome = MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(outcome.Irreversible, Is.True);
        }

        [Test]
        public void Apply_RefillThenTakeLast_ClosesGiverAfterLastPalLeaves()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G1:queue=RG");
            MoveExecutor.Apply(board, 2, 0, m_Sink);
            m_Sink.Clear();

            MoveExecutor.Apply(board, 2, 1, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.GiverClosed);
        }

        [Test]
        public void Reader_AfterLastPalArrives_CounterShowsZero()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G1:queue=RG");

            MoveExecutor.Apply(board, 2, 0, m_Sink);

            Assert.That(board.GetTube(2).GiverRemaining, Is.EqualTo(0));
        }

        [Test]
        public void Reader_ClosedGiver_ReportsClosed()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=R");
            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That((board.GetTube(1).IsClosed, board.GetTube(1).Count), Is.EqualTo((true, 0)));
        }

        [Test]
        public void GetTopGroup_ClosedGiver_ReturnsNone()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=R");
            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(MoveRules.GetTopGroup(board.GetTube(1)).IsValid, Is.False);
        }

        [Test]
        public void IsValidTarget_ClosedGiver_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=R");
            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Red), Is.False);
        }

        [Test]
        public void IsValidTarget_EmptyOpenGiver_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:G|G1:queue=R");
            TubeModel giver = board.GetTube(1);
            giver.Pop();

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), giver, PalColor.Green), Is.False);
        }

        [Test]
        public void CanLock_FullSingleColorGiver_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:R|G2:queue=R");
            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(MoveRules.CanLock(board.GetTube(1), board), Is.False);
        }
    }
}
