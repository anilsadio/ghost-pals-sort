namespace GhostPalsSort.Logic.Events
{
    // Null Object: lets the solver and the level builder run the move logic without listeners.
    public sealed class NullGameEventSink : IGameEventSink
    {
        public static readonly NullGameEventSink Instance = new NullGameEventSink();

        private NullGameEventSink()
        {
        }

        public void OnLevelStarted(in LevelStartedMessage message)
        {
        }

        public void OnGroupLifted(in GroupLiftedMessage message)
        {
        }

        public void OnGroupDropped(in GroupDroppedMessage message)
        {
        }

        public void OnPalsMoved(in PalsMovedMessage message)
        {
        }

        public void OnPalRevealed(in PalRevealedMessage message)
        {
        }

        public void OnTubeLocked(in TubeLockedMessage message)
        {
        }

        public void OnCoverOpened(in CoverOpenedMessage message)
        {
        }

        public void OnGiverRefilled(in GiverRefilledMessage message)
        {
        }

        public void OnGiverClosed(in GiverClosedMessage message)
        {
        }

        public void OnExtraTubeAdded(in ExtraTubeAddedMessage message)
        {
        }

        public void OnBoosterStateChanged(in BoosterStateChangedMessage message)
        {
        }

        public void OnNoMoves(in NoMovesMessage message)
        {
        }

        public void OnMovesRestored(in MovesRestoredMessage message)
        {
        }

        public void OnLevelWon(in LevelWonMessage message)
        {
        }
    }
}
