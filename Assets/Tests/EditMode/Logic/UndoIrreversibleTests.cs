using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class UndoIrreversibleTests
    {
        // Every level here starts with one reversible move, then plays an irreversible one.
        private const string k_LockLevel = "T2:RG|T2:GR|T2:";
        private const string k_CoverLevel = "T4:BBB|T4:RB|T4:|T4C(B):RG";
        private const string k_RefillLevel = "T4:BG|T4:|T4:|G1:queue=RG";
        private const string k_CloseLevel = "T4:BG|T4:|T4:|G1:queue=R";

        private RecordingEventSink m_Sink;
        private GameSession m_Session;

        [SetUp]
        public void SetUp()
        {
            m_Sink = new RecordingEventSink();
            m_Session = new GameSession(m_Sink, new FakeInventoryService());
        }

        private void Start(string dsl)
        {
            m_Session.Start(LevelDataFactory.Parse(dsl), 0, true);
        }

        private void Taps(params int[] tubes)
        {
            for (int index = 0; index < tubes.Length; index++)
            {
                m_Session.Tap(tubes[index]);
            }
        }

        // Control

        [Test]
        public void Undo_AfterReversibleMove_Works()
        {
            Start("T4:RG|T4:|T4:");
            Taps(0, 1);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Last<PalsMovedMessage>().IsUndo, Is.True);
        }

        // Lock

        [Test]
        public void Undo_AfterLockingMove_EmitsNothing()
        {
            Start(k_LockLevel);
            Taps(0, 2, 1, 0);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Tap_LockingMove_ClearsEarlierHistoryInBoosterState()
        {
            Start(k_LockLevel);
            Taps(0, 2, 1, 0);

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanUndo, Is.False);
        }

        [Test]
        public void Undo_AfterLockingMove_KeepsBoardUnchanged()
        {
            Start(k_LockLevel);
            Taps(0, 2, 1, 0);

            m_Session.Undo();

            Assert.That((m_Session.Board.GetCount(0), m_Session.Board.GetCount(1)), Is.EqualTo((2, 1)));
        }

        // Cover

        [Test]
        public void Tap_CoverOpeningMove_EmitsCoverOpened()
        {
            Start(k_CoverLevel);

            Taps(1, 2, 2, 0);

            Assert.That(m_Sink.CountOf(EventKind.CoverOpened), Is.EqualTo(1));
        }

        [Test]
        public void Undo_AfterCoverOpeningMove_EmitsNothing()
        {
            Start(k_CoverLevel);
            Taps(1, 2, 2, 0);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Tap_CoverOpeningMove_ClearsEarlierHistoryInBoosterState()
        {
            Start(k_CoverLevel);
            Taps(1, 2, 2, 0);

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanUndo, Is.False);
        }

        [Test]
        public void Undo_AfterCutByCover_WorksAgainForNextReversibleMove()
        {
            Start(k_CoverLevel);
            Taps(1, 2, 2, 0, 3, 2);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Last<PalsMovedMessage>().IsUndo, Is.True);
        }

        // Refill

        [Test]
        public void Tap_GiverRefillMove_EmitsGiverRefilled()
        {
            Start(k_RefillLevel);

            Taps(0, 1, 3, 2);

            Assert.That(m_Sink.CountOf(EventKind.GiverRefilled), Is.EqualTo(1));
        }

        [Test]
        public void Undo_AfterGiverRefillMove_EmitsNothing()
        {
            Start(k_RefillLevel);
            Taps(0, 1, 3, 2);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Tap_GiverRefillMove_ClearsEarlierHistoryInBoosterState()
        {
            Start(k_RefillLevel);
            Taps(0, 1, 3, 2);

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanUndo, Is.False);
        }

        // Close

        [Test]
        public void Tap_GiverClosingMove_EmitsGiverClosed()
        {
            Start(k_CloseLevel);

            Taps(0, 1, 3, 2);

            Assert.That(m_Sink.CountOf(EventKind.GiverClosed), Is.EqualTo(1));
        }

        [Test]
        public void Undo_AfterGiverClosingMove_EmitsNothing()
        {
            Start(k_CloseLevel);
            Taps(0, 1, 3, 2);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Tap_GiverClosingMove_ClearsEarlierHistoryInBoosterState()
        {
            Start(k_CloseLevel);
            Taps(0, 1, 3, 2);

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanUndo, Is.False);
        }
    }
}
