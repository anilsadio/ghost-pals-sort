namespace GhostPalsSort.Logic.Events
{
    /// <summary>
    /// Output port of the game logic: one method per domain event, called synchronously in causal order
    /// (for example PalsMoved before the PalRevealed and TubeLocked it caused). Logic never checks for a null sink;
    /// callers that want no events pass <see cref="NullGameEventSink.Instance"/>.
    /// </summary>
    public interface IGameEventSink
    {
        void OnLevelStarted(in LevelStartedMessage message);
        void OnGroupLifted(in GroupLiftedMessage message);
        void OnGroupDropped(in GroupDroppedMessage message);
        void OnPalsMoved(in PalsMovedMessage message);
        void OnPalRevealed(in PalRevealedMessage message);
        void OnTubeLocked(in TubeLockedMessage message);
        void OnCoverOpened(in CoverOpenedMessage message);
        void OnGiverRefilled(in GiverRefilledMessage message);
        void OnGiverClosed(in GiverClosedMessage message);
        void OnExtraTubeAdded(in ExtraTubeAddedMessage message);
        void OnBoosterStateChanged(in BoosterStateChangedMessage message);
        void OnNoMoves(in NoMovesMessage message);
        void OnMovesRestored(in MovesRestoredMessage message);
        void OnLevelWon(in LevelWonMessage message);
    }
}
