using GhostPalsSort.App.Messages;
using GhostPalsSort.App.Tests.Support;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using NUnit.Framework;

namespace GhostPalsSort.App.Tests
{
    // Each sink method forwards its message, unchanged, to the publisher of the same type and to no other.
    [TestFixture]
    public sealed class MessagePipeGameEventSinkTests
    {
        private MessageChannel<LevelStartedMessage> m_LevelStarted;
        private MessageChannel<GroupLiftedMessage> m_GroupLifted;
        private MessageChannel<GroupDroppedMessage> m_GroupDropped;
        private MessageChannel<PalsMovedMessage> m_PalsMoved;
        private MessageChannel<PalRevealedMessage> m_PalRevealed;
        private MessageChannel<TubeLockedMessage> m_TubeLocked;
        private MessageChannel<CoverOpenedMessage> m_CoverOpened;
        private MessageChannel<GiverRefilledMessage> m_GiverRefilled;
        private MessageChannel<GiverClosedMessage> m_GiverClosed;
        private MessageChannel<ExtraTubeAddedMessage> m_ExtraTubeAdded;
        private MessageChannel<BoosterStateChangedMessage> m_BoosterStateChanged;
        private MessageChannel<NoMovesMessage> m_NoMoves;
        private MessageChannel<MovesRestoredMessage> m_MovesRestored;
        private MessageChannel<LevelWonMessage> m_LevelWon;
        private MessagePipeGameEventSink m_Sink;

        [SetUp]
        public void SetUp()
        {
            m_LevelStarted = new MessageChannel<LevelStartedMessage>();
            m_GroupLifted = new MessageChannel<GroupLiftedMessage>();
            m_GroupDropped = new MessageChannel<GroupDroppedMessage>();
            m_PalsMoved = new MessageChannel<PalsMovedMessage>();
            m_PalRevealed = new MessageChannel<PalRevealedMessage>();
            m_TubeLocked = new MessageChannel<TubeLockedMessage>();
            m_CoverOpened = new MessageChannel<CoverOpenedMessage>();
            m_GiverRefilled = new MessageChannel<GiverRefilledMessage>();
            m_GiverClosed = new MessageChannel<GiverClosedMessage>();
            m_ExtraTubeAdded = new MessageChannel<ExtraTubeAddedMessage>();
            m_BoosterStateChanged = new MessageChannel<BoosterStateChangedMessage>();
            m_NoMoves = new MessageChannel<NoMovesMessage>();
            m_MovesRestored = new MessageChannel<MovesRestoredMessage>();
            m_LevelWon = new MessageChannel<LevelWonMessage>();
            m_Sink = new MessagePipeGameEventSink(
                m_LevelStarted,
                m_GroupLifted,
                m_GroupDropped,
                m_PalsMoved,
                m_PalRevealed,
                m_TubeLocked,
                m_CoverOpened,
                m_GiverRefilled,
                m_GiverClosed,
                m_ExtraTubeAdded,
                m_BoosterStateChanged,
                m_NoMoves,
                m_MovesRestored,
                m_LevelWon);
        }

        [Test]
        public void OnLevelStarted_PublishesTheMessage()
        {
            LevelStartedMessage message = new LevelStartedMessage(3, LevelDifficulty.Hard);

            m_Sink.OnLevelStarted(message);

            Assert.That(m_LevelStarted.Published, Is.EqualTo(new[] { message }));
        }

        [Test]
        public void OnGroupLifted_PublishesTheMessage()
        {
            GroupLiftedMessage message = new GroupLiftedMessage(1, 2);

            m_Sink.OnGroupLifted(message);

            Assert.That(m_GroupLifted.Published, Is.EqualTo(new[] { message }));
        }

        [Test]
        public void OnGroupDropped_PublishesTheMessage()
        {
            GroupDroppedMessage message = new GroupDroppedMessage(1, 2);

            m_Sink.OnGroupDropped(message);

            Assert.That(m_GroupDropped.Published, Is.EqualTo(new[] { message }));
        }

        [Test]
        public void OnPalsMoved_PublishesTheMessage()
        {
            PalsMovedMessage message = new PalsMovedMessage(0, 1, 2, 0, false);

            m_Sink.OnPalsMoved(message);

            Assert.That(m_PalsMoved.Published, Is.EqualTo(new[] { message }));
        }

        [Test]
        public void OnPalRevealed_PublishesTheMessage()
        {
            PalRevealedMessage message = new PalRevealedMessage(1, 7, PalColor.Blue);

            m_Sink.OnPalRevealed(message);

            Assert.That(m_PalRevealed.Published, Is.EqualTo(new[] { message }));
        }

        [Test]
        public void OnTubeLocked_PublishesTheMessage()
        {
            TubeLockedMessage message = new TubeLockedMessage(1, PalColor.Red);

            m_Sink.OnTubeLocked(message);

            Assert.That(m_TubeLocked.Published, Is.EqualTo(new[] { message }));
        }

        [Test]
        public void OnCoverOpened_PublishesTheMessage()
        {
            CoverOpenedMessage message = new CoverOpenedMessage(2);

            m_Sink.OnCoverOpened(message);

            Assert.That(m_CoverOpened.Published, Is.EqualTo(new[] { message }));
        }

        [Test]
        public void OnGiverRefilled_PublishesTheMessage()
        {
            GiverRefilledMessage message = new GiverRefilledMessage(1, 2, 3);

            m_Sink.OnGiverRefilled(message);

            Assert.That(m_GiverRefilled.Published, Is.EqualTo(new[] { message }));
        }

        [Test]
        public void OnGiverClosed_PublishesTheMessage()
        {
            GiverClosedMessage message = new GiverClosedMessage(1);

            m_Sink.OnGiverClosed(message);

            Assert.That(m_GiverClosed.Published, Is.EqualTo(new[] { message }));
        }

        [Test]
        public void OnExtraTubeAdded_PublishesTheMessage()
        {
            ExtraTubeAddedMessage message = new ExtraTubeAddedMessage(4);

            m_Sink.OnExtraTubeAdded(message);

            Assert.That(m_ExtraTubeAdded.Published, Is.EqualTo(new[] { message }));
        }

        [Test]
        public void OnBoosterStateChanged_PublishesTheMessage()
        {
            BoosterStateChangedMessage message = new BoosterStateChangedMessage(true, 2, 0, true, false);

            m_Sink.OnBoosterStateChanged(message);

            Assert.That(m_BoosterStateChanged.Published, Is.EqualTo(new[] { message }));
        }

        [Test]
        public void OnNoMoves_PublishesTheMessage()
        {
            NoMovesMessage message = new NoMovesMessage();

            m_Sink.OnNoMoves(message);

            Assert.That(m_NoMoves.Published, Is.EqualTo(new[] { message }));
        }

        [Test]
        public void OnMovesRestored_PublishesTheMessage()
        {
            MovesRestoredMessage message = new MovesRestoredMessage();

            m_Sink.OnMovesRestored(message);

            Assert.That(m_MovesRestored.Published, Is.EqualTo(new[] { message }));
        }

        [Test]
        public void OnLevelWon_PublishesTheMessage()
        {
            LevelWonMessage message = new LevelWonMessage(5);

            m_Sink.OnLevelWon(message);

            Assert.That(m_LevelWon.Published, Is.EqualTo(new[] { message }));
        }
    }
}
