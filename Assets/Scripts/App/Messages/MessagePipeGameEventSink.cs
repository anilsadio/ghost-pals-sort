using GhostPalsSort.Logic.Events;
using MessagePipe;

namespace GhostPalsSort.App.Messages
{
    public sealed class MessagePipeGameEventSink : IGameEventSink
    {
        private readonly IPublisher<LevelStartedMessage> m_LevelStarted;
        private readonly IPublisher<GroupLiftedMessage> m_GroupLifted;
        private readonly IPublisher<GroupDroppedMessage> m_GroupDropped;
        private readonly IPublisher<PalsMovedMessage> m_PalsMoved;
        private readonly IPublisher<PalRevealedMessage> m_PalRevealed;
        private readonly IPublisher<TubeLockedMessage> m_TubeLocked;
        private readonly IPublisher<CoverOpenedMessage> m_CoverOpened;
        private readonly IPublisher<GiverRefilledMessage> m_GiverRefilled;
        private readonly IPublisher<GiverClosedMessage> m_GiverClosed;
        private readonly IPublisher<ExtraTubeAddedMessage> m_ExtraTubeAdded;
        private readonly IPublisher<BoosterStateChangedMessage> m_BoosterStateChanged;
        private readonly IPublisher<NoMovesMessage> m_NoMoves;
        private readonly IPublisher<MovesRestoredMessage> m_MovesRestored;
        private readonly IPublisher<LevelWonMessage> m_LevelWon;

        public MessagePipeGameEventSink(
            IPublisher<LevelStartedMessage> levelStarted,
            IPublisher<GroupLiftedMessage> groupLifted,
            IPublisher<GroupDroppedMessage> groupDropped,
            IPublisher<PalsMovedMessage> palsMoved,
            IPublisher<PalRevealedMessage> palRevealed,
            IPublisher<TubeLockedMessage> tubeLocked,
            IPublisher<CoverOpenedMessage> coverOpened,
            IPublisher<GiverRefilledMessage> giverRefilled,
            IPublisher<GiverClosedMessage> giverClosed,
            IPublisher<ExtraTubeAddedMessage> extraTubeAdded,
            IPublisher<BoosterStateChangedMessage> boosterStateChanged,
            IPublisher<NoMovesMessage> noMoves,
            IPublisher<MovesRestoredMessage> movesRestored,
            IPublisher<LevelWonMessage> levelWon)
        {
            m_LevelStarted = levelStarted;
            m_GroupLifted = groupLifted;
            m_GroupDropped = groupDropped;
            m_PalsMoved = palsMoved;
            m_PalRevealed = palRevealed;
            m_TubeLocked = tubeLocked;
            m_CoverOpened = coverOpened;
            m_GiverRefilled = giverRefilled;
            m_GiverClosed = giverClosed;
            m_ExtraTubeAdded = extraTubeAdded;
            m_BoosterStateChanged = boosterStateChanged;
            m_NoMoves = noMoves;
            m_MovesRestored = movesRestored;
            m_LevelWon = levelWon;
        }

        public void OnLevelStarted(in LevelStartedMessage message)
        {
            m_LevelStarted.Publish(message);
        }

        public void OnGroupLifted(in GroupLiftedMessage message)
        {
            m_GroupLifted.Publish(message);
        }

        public void OnGroupDropped(in GroupDroppedMessage message)
        {
            m_GroupDropped.Publish(message);
        }

        public void OnPalsMoved(in PalsMovedMessage message)
        {
            m_PalsMoved.Publish(message);
        }

        public void OnPalRevealed(in PalRevealedMessage message)
        {
            m_PalRevealed.Publish(message);
        }

        public void OnTubeLocked(in TubeLockedMessage message)
        {
            m_TubeLocked.Publish(message);
        }

        public void OnCoverOpened(in CoverOpenedMessage message)
        {
            m_CoverOpened.Publish(message);
        }

        public void OnGiverRefilled(in GiverRefilledMessage message)
        {
            m_GiverRefilled.Publish(message);
        }

        public void OnGiverClosed(in GiverClosedMessage message)
        {
            m_GiverClosed.Publish(message);
        }

        public void OnExtraTubeAdded(in ExtraTubeAddedMessage message)
        {
            m_ExtraTubeAdded.Publish(message);
        }

        public void OnBoosterStateChanged(in BoosterStateChangedMessage message)
        {
            m_BoosterStateChanged.Publish(message);
        }

        public void OnNoMoves(in NoMovesMessage message)
        {
            m_NoMoves.Publish(message);
        }

        public void OnMovesRestored(in MovesRestoredMessage message)
        {
            m_MovesRestored.Publish(message);
        }

        public void OnLevelWon(in LevelWonMessage message)
        {
            m_LevelWon.Publish(message);
        }
    }
}
