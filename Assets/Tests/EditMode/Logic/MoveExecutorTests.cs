using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Undo;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class MoveExecutorTests
    {
        private RecordingEventSink m_Sink;

        [SetUp]
        public void SetUp()
        {
            m_Sink = new RecordingEventSink();
        }

        private static int[] PalIds(TubeModel tube)
        {
            var ids = new int[tube.Count];
            for (int slot = 0; slot < tube.Count; slot++)
            {
                ids[slot] = tube.PeekAt(slot).PalId;
            }

            return ids;
        }

        // Moving Pals

        [Test]
        public void Apply_GroupToEmptyTube_MovesWholeGroup()
        {
            BoardModel board = TestBoards.Build("T4:RGBB|T4:");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(board.GetTube(1).Count, Is.EqualTo(2));
        }

        [Test]
        public void Apply_GroupToEmptyTube_RemovesGroupFromSource()
        {
            BoardModel board = TestBoards.Build("T4:RGBB|T4:");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(PalIds(board.GetTube(0)), Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void Apply_Group_KeepsRelativeOrderOfMovedPals()
        {
            BoardModel board = TestBoards.Build("T4:RGBB|T4:");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(PalIds(board.GetTube(1)), Is.EqualTo(new[] { 2, 3 }));
        }

        [Test]
        public void Apply_GroupOntoMatchingTop_StacksOnTop()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:BG");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(PalIds(board.GetTube(1)), Is.EqualTo(new[] { 2, 3, 1 }));
        }

        [Test]
        public void Apply_FullFit_ReportsMovedAndZeroReturned()
        {
            BoardModel board = TestBoards.Build("T4:RGG|T4:");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That((outcome.Moved, outcome.Returned), Is.EqualTo((2, 0)));
        }

        // Partial placement

        [Test]
        public void Apply_PartialPlacement_MovesTopPalOfGroupToTarget()
        {
            BoardModel board = TestBoards.Build("T4:RGGG|T4:BGG");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(PalIds(board.GetTube(1)), Is.EqualTo(new[] { 4, 5, 6, 3 }));
        }

        [Test]
        public void Apply_PartialPlacement_KeepsLowerGroupPalsInSource()
        {
            BoardModel board = TestBoards.Build("T4:RGGG|T4:BGG");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(PalIds(board.GetTube(0)), Is.EqualTo(new[] { 0, 1, 2 }));
        }

        [Test]
        public void Apply_GroupLargerThanFreeSlots_ReportsMovedAndReturned()
        {
            BoardModel board = TestBoards.Build("T4:RGGG|T4:BGG");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That((outcome.Moved, outcome.Returned), Is.EqualTo((1, 2)));
        }

        [Test]
        public void Apply_GroupLargerThanFreeSlots_LeavesReturnedPalsInSource()
        {
            BoardModel board = TestBoards.Build("T4:RGGG|T4:BGG");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(board.GetTube(0).Count, Is.EqualTo(3));
        }

        [Test]
        public void Apply_GroupLargerThanFreeSlots_FillsDestination()
        {
            BoardModel board = TestBoards.Build("T4:RGGG|T4:BGG");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(board.GetTube(1).Count, Is.EqualTo(4));
        }

        [Test]
        public void Apply_PartialMove_ProducesOneRecordWithMovedCount()
        {
            BoardModel board = TestBoards.Build("T4:RGGG|T4:BGG");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That((outcome.Record.From, outcome.Record.To, outcome.Record.Count), Is.EqualTo((0, 1, 1)));
        }

        [Test]
        public void Apply_PartialMove_EmitsMovedAndReturnedCounts()
        {
            BoardModel board = TestBoards.Build("T4:RGGG|T4:BGG");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            PalsMovedMessage message = m_Sink.Last<PalsMovedMessage>();
            Assert.That((message.FromTube, message.ToTube, message.MovedCount, message.ReturnedCount, message.IsUndo),
                Is.EqualTo((0, 1, 1, 2, false)));
        }

        // Reveal

        [Test]
        public void Apply_GroupLeavesHiddenPalOnTop_RevealsIt()
        {
            BoardModel board = TestBoards.Build("T4:R?BG|T4:");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(board.GetTube(0).Top.IsHidden, Is.False);
        }

        [Test]
        public void Apply_GroupLeavesHiddenPalOnTop_EmitsPalRevealed()
        {
            BoardModel board = TestBoards.Build("T4:R?BG|T4:");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            PalRevealedMessage message = m_Sink.Last<PalRevealedMessage>();
            Assert.That((message.TubeId, message.PalId, message.Color), Is.EqualTo((0, 1, PalColor.Blue)));
        }

        [Test]
        public void Apply_GroupLeavesHiddenPalOnTop_ReportsRevealedPalId()
        {
            BoardModel board = TestBoards.Build("T4:R?BG|T4:");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(outcome.RevealedPalId, Is.EqualTo(1));
        }

        [Test]
        public void Apply_PartialMoveLeavesGroupPalsAboveHidden_DoesNotReveal()
        {
            BoardModel board = TestBoards.Build("T4:?RGG|T4:BGG");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(m_Sink.CountOf(EventKind.PalRevealed), Is.EqualTo(0));
        }

        [Test]
        public void Apply_PartialMoveLeavesGroupPalsAboveHidden_KeepsHiddenPalHidden()
        {
            BoardModel board = TestBoards.Build("T4:?RGG|T4:BGG");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(board.GetTube(0).PeekAt(0).IsHidden, Is.True);
        }

        [Test]
        public void Apply_NoHiddenPalExposed_ReportsNoRevealedPal()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(outcome.RevealedPalId, Is.EqualTo(-1));
        }

        // Lock

        [Test]
        public void Apply_CompletingFullSingleColor_LocksDestination()
        {
            BoardModel board = TestBoards.Build("T4:GR|T4:RRR");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(board.GetTube(1).IsLocked, Is.True);
        }

        [Test]
        public void Apply_CompletingFullSingleColor_IncrementsLockedColorCount()
        {
            BoardModel board = TestBoards.Build("T4:GR|T4:RRR");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(board.LockedColorCount, Is.EqualTo(1));
        }

        [Test]
        public void Apply_CompletingFullSingleColor_EmitsTubeLocked()
        {
            BoardModel board = TestBoards.Build("T4:GR|T4:RRR");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            TubeLockedMessage message = m_Sink.Last<TubeLockedMessage>();
            Assert.That((message.TubeId, message.Color), Is.EqualTo((1, PalColor.Red)));
        }

        [Test]
        public void Apply_CompletingFullSingleColor_ReportsLockedAndIrreversible()
        {
            BoardModel board = TestBoards.Build("T4:GR|T4:RRR");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That((outcome.Locked, outcome.Irreversible), Is.EqualTo((true, true)));
        }

        [Test]
        public void Apply_PlainMove_IsReversibleAndNotLocked()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That((outcome.Locked, outcome.Irreversible), Is.EqualTo((false, false)));
        }

        [Test]
        public void Apply_FillingReserveWithSingleColor_DoesNotLock()
        {
            BoardModel board = TestBoards.Build("T4:GR|R2:R");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(outcome.Locked, Is.False);
        }

        [Test]
        public void Apply_FillingReserveWithSingleColor_LeavesLockedColorCountUnchanged()
        {
            BoardModel board = TestBoards.Build("T4:GR|R2:R");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(board.LockedColorCount, Is.EqualTo(0));
        }

        [Test]
        public void Apply_NormalTubeCompletedWhileColorTubeExists_DoesNotLock()
        {
            BoardModel board = TestBoards.Build("T4:GR|T4:RRR|T4@R:");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(outcome.Locked, Is.False);
        }

        // Events

        [Test]
        public void Apply_PlainMove_EmitsOnlyPalsMoved()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved);
        }

        [Test]
        public void Apply_MoveThatRevealsAndLocks_EmitsInCausalOrder()
        {
            BoardModel board = TestBoards.Build("T4:?BR|T4:RRR");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.PalRevealed, EventKind.TubeLocked);
        }

        [Test]
        public void Apply_NullGameEventSink_DoesNotThrow()
        {
            BoardModel board = TestBoards.Build("T4:?BR|T4:RRR");

            Assert.DoesNotThrow(() => MoveExecutor.Apply(board, 0, 1, NullGameEventSink.Instance));
        }

        [Test]
        public void Apply_NullSink_ThrowsArgumentNull()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");

            Assert.Throws<ArgumentNullException>(() => MoveExecutor.Apply(board, 0, 1, null));
        }

        // Lock reveals hidden Pals

        [Test]
        public void Apply_LockingTubeWithHiddenBottomPal_RevealsIt()
        {
            BoardModel board = TestBoards.Build("T4:?RRR|T4:R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(board.GetTube(0).PeekAt(0).IsHidden, Is.False);
        }

        [Test]
        public void Apply_LockingTubeWithHiddenPals_LeavesNoHiddenPalInside()
        {
            BoardModel board = TestBoards.Build("T4:?R?RR|T4:R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            TubeModel tube = board.GetTube(0);
            bool anyHidden = false;
            for (int slot = 0; slot < tube.Count; slot++)
            {
                anyHidden |= tube.PeekAt(slot).IsHidden;
            }

            Assert.That(anyHidden, Is.False);
        }

        [Test]
        public void Apply_LockingTubeWithHiddenBottomPal_EmitsPalRevealedForIt()
        {
            BoardModel board = TestBoards.Build("T4:?RRR|T4:R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            PalRevealedMessage message = m_Sink.Last<PalRevealedMessage>();
            Assert.That((message.TubeId, message.PalId, message.Color), Is.EqualTo((0, 0, PalColor.Red)));
        }

        [Test]
        public void Apply_LockingTubeWithHiddenBottomPal_EmitsRevealBeforeLock()
        {
            BoardModel board = TestBoards.Build("T4:?RRR|T4:R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.PalRevealed, EventKind.TubeLocked);
        }

        [Test]
        public void Apply_LockingTubeWithTwoHiddenPals_EmitsOneRevealEachBeforeLock()
        {
            BoardModel board = TestBoards.Build("T4:?R?RR|T4:R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.PalRevealed, EventKind.PalRevealed, EventKind.TubeLocked);
        }

        [Test]
        public void Apply_LockingTubeWithoutHiddenPals_EmitsNoReveal()
        {
            BoardModel board = TestBoards.Build("T4:RRR|T4:R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(m_Sink.CountOf(EventKind.PalRevealed), Is.EqualTo(0));
        }

        // Invalid input

        [Test]
        public void Apply_NullBoard_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => MoveExecutor.Apply(null, 0, 1, m_Sink));
        }

        [Test]
        public void Apply_ColorMismatch_ThrowsInvalidOperation()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:BR");

            Assert.Throws<InvalidOperationException>(() => MoveExecutor.Apply(board, 0, 1, m_Sink));
        }

        [Test]
        public void Apply_EmptySource_ThrowsInvalidOperation()
        {
            BoardModel board = TestBoards.Build("T4:|T4:");

            Assert.Throws<InvalidOperationException>(() => MoveExecutor.Apply(board, 0, 1, m_Sink));
        }

        [Test]
        public void Apply_SameTube_ThrowsInvalidOperation()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");

            Assert.Throws<InvalidOperationException>(() => MoveExecutor.Apply(board, 0, 0, m_Sink));
        }

        [Test]
        public void Apply_InvalidMove_LeavesBoardUntouched()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:BR");

            Assert.Throws<InvalidOperationException>(() => MoveExecutor.Apply(board, 0, 1, m_Sink));

            Assert.That(board.GetTube(0).Count, Is.EqualTo(2));
        }

        // Undo

        [Test]
        public void Revert_AfterMove_RestoresSourceStackExactly()
        {
            BoardModel board = TestBoards.Build("T4:RGBB|T4:");
            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            MoveExecutor.Revert(board, outcome.Record, m_Sink);

            Assert.That(PalIds(board.GetTube(0)), Is.EqualTo(new[] { 0, 1, 2, 3 }));
        }

        [Test]
        public void Revert_AfterMove_EmptiesDestination()
        {
            BoardModel board = TestBoards.Build("T4:RGBB|T4:");
            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            MoveExecutor.Revert(board, outcome.Record, m_Sink);

            Assert.That(board.GetTube(1).Count, Is.EqualTo(0));
        }

        [Test]
        public void Revert_AfterPartialMove_RestoresBothStacksExactly()
        {
            BoardModel board = TestBoards.Build("T4:RGGG|T4:BGG");
            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            MoveExecutor.Revert(board, outcome.Record, m_Sink);

            Assert.That(new[] { PalIds(board.GetTube(0)), PalIds(board.GetTube(1)) },
                Is.EqualTo(new[] { new[] { 0, 1, 2, 3 }, new[] { 4, 5, 6 } }));
        }

        [Test]
        public void Revert_AfterMove_EmitsUndoPalsMovedBackwards()
        {
            BoardModel board = TestBoards.Build("T4:RGBB|T4:");
            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);
            m_Sink.Clear();

            MoveExecutor.Revert(board, outcome.Record, m_Sink);

            PalsMovedMessage message = m_Sink.Last<PalsMovedMessage>();
            Assert.That((message.FromTube, message.ToTube, message.MovedCount, message.ReturnedCount, message.IsUndo),
                Is.EqualTo((1, 0, 2, 0, true)));
        }

        [Test]
        public void Revert_AfterMove_EmitsNothingElse()
        {
            BoardModel board = TestBoards.Build("T4:RGBB|T4:");
            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);
            m_Sink.Clear();

            MoveExecutor.Revert(board, outcome.Record, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved);
        }

        [Test]
        public void Revert_AfterReveal_KeepsRevealedPalRevealed()
        {
            BoardModel board = TestBoards.Build("T4:R?BG|T4:");
            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            MoveExecutor.Revert(board, outcome.Record, m_Sink);

            Assert.That(board.GetTube(0).PeekAt(1).IsHidden, Is.False);
        }

        [Test]
        public void Revert_NullGameEventSink_DoesNotThrow()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");
            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, NullGameEventSink.Instance);

            Assert.DoesNotThrow(() => MoveExecutor.Revert(board, outcome.Record, NullGameEventSink.Instance));
        }

        [Test]
        public void Revert_NullSink_ThrowsArgumentNull()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");
            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.Throws<ArgumentNullException>(() => MoveExecutor.Revert(board, outcome.Record, null));
        }

        [Test]
        public void Revert_NullBoard_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => MoveExecutor.Revert(null, new MoveRecord(0, 1, 1), m_Sink));
        }
    }
}
