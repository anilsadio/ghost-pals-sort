using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class MysteryPalTests
    {
        private RecordingEventSink m_Sink;

        [SetUp]
        public void SetUp()
        {
            m_Sink = new RecordingEventSink();
        }

        // Start state

        [Test]
        public void Build_MysteryPalOnTop_IsRevealedAtStart()
        {
            BoardModel board = TestBoards.Build("T4:R?G");

            Assert.That(board.GetTube(0).Top.IsHidden, Is.False);
        }

        [Test]
        public void Build_MysteryPalBelowTop_StaysHiddenAtStart()
        {
            BoardModel board = TestBoards.Build("T4:?RG");

            Assert.That(board.GetTube(0).PeekAt(0).IsHidden, Is.True);
        }

        [Test]
        public void Build_MysteryPal_CountsItsTrueColor()
        {
            BoardModel board = TestBoards.Build("T4:?BG");

            Assert.That(board.ColorCount, Is.EqualTo(2));
        }

        [Test]
        public void Reader_MysteryPal_HidesColorButKeepsPalId()
        {
            BoardModel board = TestBoards.Build("T4:?RG");

            Pal pal = TestBoards.Read(board).GetPal(0, 0);
            Assert.That((pal.Color, pal.PalId), Is.EqualTo((PalColor.Hidden, 0)));
        }

        // Selectability

        [Test]
        public void GetTopGroup_HiddenPalBelowSameColor_GroupStopsAtHiddenPal()
        {
            BoardModel board = TestBoards.Build("T4:R?GG");

            Assert.That(MoveRules.GetTopGroup(board.GetTube(0)).Count, Is.EqualTo(1));
        }

        // Reveal on departure

        [Test]
        public void Apply_WholeGroupAboveLeaves_RevealsMysteryPal()
        {
            BoardModel board = TestBoards.Build("T4:?RGG|T4:");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(board.GetTube(0).Top.IsHidden, Is.False);
        }

        [Test]
        public void Apply_WholeGroupAboveLeaves_EmitsPalRevealedWithTrueColor()
        {
            BoardModel board = TestBoards.Build("T4:?RGG|T4:");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            PalRevealedMessage message = m_Sink.Last<PalRevealedMessage>();
            Assert.That((message.TubeId, message.PalId, message.Color), Is.EqualTo((0, 0, PalColor.Red)));
        }

        [Test]
        public void Apply_WholeGroupAboveLeaves_ReaderShowsTrueColor()
        {
            BoardModel board = TestBoards.Build("T4:?RGG|T4:");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(TestBoards.Read(board).GetPal(0, 0).Color, Is.EqualTo(PalColor.Red));
        }

        // Partial placement

        [Test]
        public void Apply_PartialPlacement_KeepsMysteryPalHidden()
        {
            BoardModel board = TestBoards.Build("T4:?RGG|T4:BGG");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(board.GetTube(0).PeekAt(0).IsHidden, Is.True);
        }

        [Test]
        public void Apply_PartialPlacement_EmitsNoReveal()
        {
            BoardModel board = TestBoards.Build("T4:?RGG|T4:BGG");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(m_Sink.CountOf(EventKind.PalRevealed), Is.EqualTo(0));
        }

        // Undo

        [Test]
        public void Revert_AfterReveal_MysteryPalStaysRevealed()
        {
            BoardModel board = TestBoards.Build("T4:?RG|T4:");
            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            MoveExecutor.Revert(board, outcome.Record, m_Sink);

            Assert.That(board.GetTube(0).PeekAt(0).IsHidden, Is.False);
        }

        [Test]
        public void Revert_AfterReveal_RevealedPalIsSelectableAgainBelowGroup()
        {
            BoardModel board = TestBoards.Build("T4:?RG|T4:");
            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);
            MoveExecutor.Revert(board, outcome.Record, m_Sink);

            Assert.That(TestBoards.Read(board).GetPal(0, 0).Color, Is.EqualTo(PalColor.Red));
        }

        // Locking

        [Test]
        public void Apply_TubeLocksWithHiddenBottomPal_StillLocks()
        {
            BoardModel board = TestBoards.Build("T4:?RRR|T4:R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(board.GetTube(0).IsLocked, Is.True);
        }

        [Test]
        public void Apply_TubeLocksWithHiddenBottomPal_RevealsItBeforeLock()
        {
            BoardModel board = TestBoards.Build("T4:?RRR|T4:R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.PalRevealed, EventKind.TubeLocked);
        }

        [Test]
        public void Apply_TubeLocksWithHiddenPal_LeavesNoHiddenColorInReader()
        {
            BoardModel board = TestBoards.Build("T4:?RRR|T4:R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(TestBoards.Read(board).GetPal(0, 0).Color, Is.EqualTo(PalColor.Red));
        }

        [Test]
        public void Apply_HiddenBottomPalOfOtherColor_DoesNotLock()
        {
            BoardModel board = TestBoards.Build("T4:?GRR|T4:R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(board.GetTube(0).IsLocked, Is.False);
        }

        // Move validity uses the true state

        [Test]
        public void HasAnyMove_HiddenPalsBelowMatchingTops_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:?RG|T4:?BG");

            Assert.That(MoveFinder.HasAnyMove(board), Is.True);
        }
    }
}
