using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class GameSessionStartTests : GameSessionFixture
    {
        [Test]
        public void Constructor_NullSink_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => new GameSession(null, new FakeInventoryService()));
        }

        [Test]
        public void Constructor_NullInventory_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => new GameSession(m_Sink, null));
        }

        [Test]
        public void Start_NullLevel_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => m_Session.Start(null, 0, true));
        }

        [Test]
        public void Start_BoardWithMoves_EmitsLevelStartedThenBoosterState()
        {
            Start(k_WinLevel);

            m_Sink.AssertSequence(EventKind.LevelStarted, EventKind.BoosterStateChanged);
        }

        [Test]
        public void Start_LevelIndex_IsReportedInLevelStarted()
        {
            m_Session.Start(LevelDataFactory.Parse(k_WinLevel), 7, true);

            Assert.That(m_Sink.Last<LevelStartedMessage>().LevelIndex, Is.EqualTo(7));
        }

        [Test]
        public void Start_Booster_ReportsCannotUndoAndCanExtra()
        {
            Start(k_WinLevel);

            BoosterStateChangedMessage message = m_Sink.Last<BoosterStateChangedMessage>();
            Assert.That((message.CanUndo, message.CanExtraTube), Is.EqualTo((false, true)));
        }

        [Test]
        public void Start_BoardWithoutMoves_EmitsNoMovesLast()
        {
            Start(k_StuckAtStartLevel);

            m_Sink.AssertSequence(EventKind.LevelStarted, EventKind.BoosterStateChanged, EventKind.NoMoves);
        }

        [Test]
        public void Start_Level_ExposesBoard()
        {
            Start(k_WinLevel);

            Assert.That(m_Session.Board.TubeCount, Is.EqualTo(3));
        }

        [Test]
        public void Start_AfterWin_ResetsIsFinished()
        {
            Start(k_WinLevel);
            Taps(0, 2, 1, 0, 2, 1);

            Start(k_WinLevel);

            Assert.That(m_Session.IsFinished, Is.False);
        }

        [Test]
        public void Tap_BeforeStart_EmitsNothing()
        {
            m_Session.Tap(0);

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Undo_BeforeStart_EmitsNothing()
        {
            m_Session.Undo();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void UseExtraTube_BeforeStart_EmitsNothing()
        {
            m_Session.UseExtraTube();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Board_BeforeStart_HasNoTubes()
        {
            Assert.That(m_Session.Board.TubeCount, Is.EqualTo(0));
        }

        [Test]
        public void Reader_AfterRestart_ReflectsNewLevelOnSameReference()
        {
            IBoardReader reader = m_Session.Board;
            Start("T4:RG|T4:");

            Start("T4:R|T4:|T4:");

            Assert.That(reader.TubeCount, Is.EqualTo(3));
        }

        [Test]
        public void Reader_AfterRestart_ReturnsSameReaderInstance()
        {
            Start("T4:RG|T4:");
            IBoardReader first = m_Session.Board;

            Start("T4:R|T4:|T4:");

            Assert.That(m_Session.Board, Is.SameAs(first));
        }
    }
}
