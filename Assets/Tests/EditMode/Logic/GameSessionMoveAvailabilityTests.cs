using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class GameSessionMoveAvailabilityTests : GameSessionFixture
    {
        [Test]
        public void Tap_MoveThatLeavesNoMoves_EmitsNoMovesAfterMove()
        {
            Start(k_StuckAfterMoveLevel);
            m_Sink.Clear();

            Taps(1, 0);

            m_Sink.AssertSequence(EventKind.GroupLifted, EventKind.PalsMoved, EventKind.BoosterStateChanged, EventKind.NoMoves);
        }

        [Test]
        public void Tap_WhileStillStuck_DoesNotEmitNoMovesAgain()
        {
            Start(k_StuckAfterMoveLevel);
            Taps(1, 0);
            m_Sink.Clear();

            Taps(0, -1);

            Assert.That(m_Sink.CountOf(EventKind.NoMoves), Is.EqualTo(0));
        }

        [Test]
        public void Start_BoardWithMoves_DoesNotEmitMovesRestored()
        {
            Start(k_StuckAfterMoveLevel);

            Assert.That(m_Sink.CountOf(EventKind.MovesRestored), Is.EqualTo(0));
        }

        [Test]
        public void Undo_AfterMoveThatLeftNoMoves_EmitsMovesRestored()
        {
            Start(k_StuckAfterMoveLevel);
            Taps(1, 0);
            m_Sink.Clear();

            m_Session.Undo();

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.BoosterStateChanged, EventKind.MovesRestored);
        }
    }
}
