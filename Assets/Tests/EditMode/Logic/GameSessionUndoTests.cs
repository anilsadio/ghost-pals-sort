using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class GameSessionUndoTests : GameSessionFixture
    {
        [Test]
        public void Undo_AfterMove_EmitsUndoPalsMoved()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Last<PalsMovedMessage>().IsUndo, Is.True);
        }

        [Test]
        public void Undo_AfterMove_RestoresBoard()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);

            m_Session.Undo();

            Assert.That((m_Session.Board.GetCount(0), m_Session.Board.GetCount(1)), Is.EqualTo((2, 0)));
        }

        [Test]
        public void Undo_LastRecord_DisablesUndoInBoosterState()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanUndo, Is.False);
        }

        [Test]
        public void Undo_EmptyHistory_EmitsNothing()
        {
            Start("T4:RG|T4:");
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Undo_WithSelection_DropsSelectionBeforeUndoMove()
        {
            Start(k_StuckAfterMoveLevel);
            Taps(1, 0, 1);
            m_Sink.Clear();

            m_Session.Undo();

            m_Sink.AssertSequence(EventKind.GroupDropped, EventKind.PalsMoved, EventKind.BoosterStateChanged, EventKind.MovesRestored);
        }

        [Test]
        public void Undo_WithSelection_ClearsSelection()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);
            m_Session.Tap(1);

            m_Session.Undo();
            m_Sink.Clear();
            m_Session.Tap(1);

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Undo_AfterLockingMove_IsNoOp()
        {
            Start(k_WinLevel);
            Taps(0, 2, 1, 0);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Tap_LockingMove_DisablesUndoInBoosterState()
        {
            Start(k_WinLevel);
            Taps(0, 2);

            Taps(1, 0);

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanUndo, Is.False);
        }

        [Test]
        public void Undo_AfterLockingMove_LeavesLockedTubeLocked()
        {
            Start(k_WinLevel);
            Taps(0, 2, 1, 0);

            m_Session.Undo();

            Assert.That(m_Session.Board.IsLocked(0), Is.True);
        }
    }
}
