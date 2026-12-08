namespace GhostPalsSort.Logic.Session
{
    /// <summary>Player-facing level navigation used by the HUD and popups.</summary>
    public interface ILevelFlow
    {
        /// <summary>Starts the level after the current one (continuing past the roster by looping).</summary>
        void Next();

        /// <summary>Starts the current level again from its initial state.</summary>
        void Restart();
    }
}
