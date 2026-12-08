using GhostPalsSort.App.Flow;
using GhostPalsSort.App.Tests.Support;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using NUnit.Framework;

namespace GhostPalsSort.App.Tests
{
    [TestFixture]
    public sealed class PopupInputBlockerTests
    {
        private RecordingInputGate m_Gate;
        private MessageChannel<LevelStartedMessage> m_LevelStarted;
        private MessageChannel<LevelWonMessage> m_LevelWon;
        private MessageChannel<LevelCompleteReadyMessage> m_LevelCompleteReady;
        private MessageChannel<LevelFailedMessage> m_LevelFailed;
        private PopupInputBlocker m_Blocker;

        [SetUp]
        public void SetUp()
        {
            m_Gate = new RecordingInputGate();
            m_LevelStarted = new MessageChannel<LevelStartedMessage>();
            m_LevelWon = new MessageChannel<LevelWonMessage>();
            m_LevelCompleteReady = new MessageChannel<LevelCompleteReadyMessage>();
            m_LevelFailed = new MessageChannel<LevelFailedMessage>();
            m_Blocker = new PopupInputBlocker(m_Gate, m_LevelStarted, m_LevelWon, m_LevelCompleteReady, m_LevelFailed);
            m_Blocker.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            m_Blocker.Dispose();
        }

        [Test]
        public void LevelWon_BlocksForTheWinPresentation()
        {
            m_LevelWon.Publish(new LevelWonMessage(0));

            Assert.That(m_Gate.Reasons, Is.EqualTo(InputBlockReason.WinPresenting));
        }

        [Test]
        public void LevelCompleteReady_AddsThePopupBlock()
        {
            m_LevelWon.Publish(new LevelWonMessage(0));

            m_LevelCompleteReady.Publish(new LevelCompleteReadyMessage());

            Assert.That(m_Gate.Reasons, Is.EqualTo(InputBlockReason.WinPresenting | InputBlockReason.Popup));
        }

        [Test]
        public void LevelFailed_BlocksForThePopup()
        {
            m_LevelFailed.Publish(new LevelFailedMessage());

            Assert.That(m_Gate.Reasons, Is.EqualTo(InputBlockReason.Popup));
        }

        [Test]
        public void LevelStarted_ClearsFlowBlocksButKeepsTheRefitBlock()
        {
            m_Gate.Block(InputBlockReason.Refit);
            m_LevelWon.Publish(new LevelWonMessage(0));
            m_LevelCompleteReady.Publish(new LevelCompleteReadyMessage());

            m_LevelStarted.Publish(new LevelStartedMessage(1, LevelDifficulty.Normal));

            Assert.That(m_Gate.Reasons, Is.EqualTo(InputBlockReason.Refit));
        }

        [Test]
        public void Dispose_StopsListening()
        {
            m_Blocker.Dispose();

            m_LevelFailed.Publish(new LevelFailedMessage());

            Assert.That(m_Gate.IsBlocked, Is.False);
        }
    }
}
