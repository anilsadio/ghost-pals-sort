using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Tests.Support;
using GhostPalsSort.Logic.Validation;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    // v1.6: a giver is one slot (the arch). Taking the visible Pal brings out the next one.
    [TestFixture]
    public sealed class GiverArchTests
    {
        private RecordingEventSink m_Sink;

        [SetUp]
        public void SetUp()
        {
            m_Sink = new RecordingEventSink();
        }

        private static ValidationReport Validate(string dsl)
        {
            return LevelValidator.Validate(LevelDataFactory.Parse(dsl));
        }

        // Start state

        [Test]
        public void Build_OneSlotGiverWithQueue_ShowsOnlyFirstPal()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=RGB");

            Assert.That((board.GetTube(1).Count, board.GetTube(1).PeekAt(0).Color), Is.EqualTo((1, PalColor.Red)));
        }

        [Test]
        public void Reader_OneSlotGiverAtStart_RemainingExcludesVisiblePal()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=RGB");

            Assert.That(board.GetTube(1).GiverRemaining, Is.EqualTo(2));
        }

        // Step out

        [Test]
        public void Apply_TakingVisiblePal_NextPalBecomesVisible()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=RG");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That((board.GetTube(1).Count, board.GetTube(1).PeekAt(0).Color), Is.EqualTo((1, PalColor.Green)));
        }

        [Test]
        public void Apply_TakingVisiblePal_EmitsGiverRefilledWithCountOne()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=RGB");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            GiverRefilledMessage message = m_Sink.Last<GiverRefilledMessage>();
            Assert.That((message.TubeId, message.Count, message.Remaining), Is.EqualTo((1, 1, 1)));
        }

        [Test]
        public void Apply_TakingVisiblePal_EmitsMovedThenRefilled()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=RG");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.GiverRefilled);
        }

        [Test]
        public void Apply_TakingVisiblePal_DecrementsRemaining()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=RGB");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(board.GetTube(1).GiverRemaining, Is.EqualTo(1));
        }

        [Test]
        public void Apply_TakingVisiblePal_GiverStaysOpen()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=RG");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(board.GetTube(1).IsClosed, Is.False);
        }

        [Test]
        public void Apply_TakingVisiblePal_IsIrreversible()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=RG");

            MoveOutcome outcome = MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(outcome.Irreversible, Is.True);
        }

        // Close

        [Test]
        public void Apply_TakingLastPal_ClosesGiver()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That((board.GetTube(1).IsClosed, board.GetTube(1).Count), Is.EqualTo((true, 0)));
        }

        [Test]
        public void Apply_TakingLastPal_EmitsMovedThenClosed()
        {
            BoardModel board = TestBoards.Build("T4:|G1:queue=R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.GiverClosed);
        }

        [Test]
        public void Apply_DrainingWholeQueue_RemainingReachesZeroThenCloses()
        {
            BoardModel board = TestBoards.Build("T4:|T4:|G1:queue=RG");

            MoveExecutor.Apply(board, 2, 0, m_Sink);
            MoveExecutor.Apply(board, 2, 1, m_Sink);

            Assert.That((board.GetTube(2).GiverRemaining, board.GetTube(2).IsClosed), Is.EqualTo((0, true)));
        }

        // Never a target

        [Test]
        public void IsValidTarget_OneSlotGiverWithMatchingTop_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:R|G1:queue=R");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Red), Is.False);
        }

        [Test]
        public void IsValidTarget_ClosedOneSlotGiver_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:R|G1:queue=R");
            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Red), Is.False);
        }

        // Undo history

        [Test]
        public void Undo_AfterTakingFromOneSlotGiver_EmitsNothing()
        {
            var session = new GameSession(m_Sink, new FakeInventoryService());
            session.Start(LevelDataFactory.Parse("T4:BG|T4:|T4:|G1:queue=RG"), 0, true);
            session.Tap(0);
            session.Tap(1);
            session.Tap(3);
            session.Tap(2);
            m_Sink.Clear();

            session.Undo();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Tap_TakingFromOneSlotGiver_ClearsUndoInBoosterState()
        {
            var session = new GameSession(m_Sink, new FakeInventoryService());
            session.Start(LevelDataFactory.Parse("T4:BG|T4:|T4:|G1:queue=RG"), 0, true);
            session.Tap(0);
            session.Tap(1);
            session.Tap(3);
            session.Tap(2);

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanUndo, Is.False);
        }

        // Validator

        [Test]
        public void Validate_GiverWithSevenSlots_ReportsGiverSlotsOutOfRange()
        {
            ValidationReport report = Validate("T4:RRRR|G7:queue=");

            Assert.That(HasKind(report, ValidationIssueKind.GiverSlotsOutOfRange), Is.True);
        }

        [Test]
        public void Validate_GiverWithOneSlotAndCapacityOne_HasNoGiverIssue()
        {
            ValidationReport report = Validate("T4:RRB|T4:BB|G1:queue=RB");

            Assert.That(HasKind(report, ValidationIssueKind.GiverSlotsOutOfRange)
                || HasKind(report, ValidationIssueKind.GiverCapacityMismatch), Is.False);
        }

        private static bool HasKind(ValidationReport report, ValidationIssueKind kind)
        {
            for (int index = 0; index < report.Issues.Count; index++)
            {
                if (report.Issues[index].Kind == kind)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
