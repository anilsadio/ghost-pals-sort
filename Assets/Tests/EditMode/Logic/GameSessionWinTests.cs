using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class GameSessionWinTests : GameSessionFixture
    {
        [Test]
        public void Tap_SolvingLevel_EmitsLevelWonExactlyOnce()
        {
            Start(k_WinLevel);

            Taps(0, 2, 1, 0, 2, 1);

            Assert.That(m_Sink.CountOf(EventKind.LevelWon), Is.EqualTo(1));
        }

        [Test]
        public void Tap_SolvingLevel_ReportsLevelIndexInWin()
        {
            m_Session.Start(LevelDataFactory.Parse(k_WinLevel), 3, true);

            Taps(0, 2, 1, 0, 2, 1);

            Assert.That(m_Sink.Last<LevelWonMessage>().LevelIndex, Is.EqualTo(3));
        }

        [Test]
        public void Tap_SolvingLevel_SetsIsFinished()
        {
            Start(k_WinLevel);

            Taps(0, 2, 1, 0, 2, 1);

            Assert.That(m_Session.IsFinished, Is.True);
        }

        [Test]
        public void Tap_FirstLockOfTwoColors_DoesNotWin()
        {
            Start(k_WinLevel);

            Taps(0, 2, 1, 0);

            Assert.That(m_Session.IsFinished, Is.False);
        }

        [Test]
        public void Tap_WinningMove_EmitsLevelWonLast()
        {
            Start(k_WinLevel);

            Taps(0, 2, 1, 0, 2, 1);

            Assert.That(m_Sink.Kinds[m_Sink.Count - 1], Is.EqualTo(EventKind.LevelWon));
        }

        [Test]
        public void Tap_WinningMoveLeavesNoMoves_DoesNotEmitNoMoves()
        {
            Start(k_WinLevel);

            Taps(0, 2, 1, 0, 2, 1);

            Assert.That(m_Sink.CountOf(EventKind.NoMoves), Is.EqualTo(0));
        }

        [Test]
        public void Tap_AfterWin_EmitsNothing()
        {
            Start(k_WinLevel);
            Taps(0, 2, 1, 0, 2, 1);
            m_Sink.Clear();

            Taps(0, 1, 2, -1);

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Undo_AfterWin_EmitsNothing()
        {
            Start(k_WinLevel);
            Taps(0, 2, 1, 0, 2, 1);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void UseExtraTube_AfterWin_EmitsNothing()
        {
            Start(k_WinLevel);
            Taps(0, 2, 1, 0, 2, 1);
            m_Sink.Clear();

            m_Session.UseExtraTube();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }
    }
}
