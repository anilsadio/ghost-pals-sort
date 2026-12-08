namespace GhostPalsSort.Logic.Session
{
    /// <summary>Development-only level shortcuts (editor and development builds).</summary>
    public interface ILevelDebugNavigation
    {
        /// <summary>Starts the level at <paramref name="index"/>, clamped to the sequence.</summary>
        void Load(int index);

        /// <summary>Wins the level in play as if its last color had locked. Ignored once the level is over.</summary>
        void ForceWin();

        /// <summary>Fails the level in play as if the no-move grace had elapsed. Ignored once the level is over.</summary>
        void ForceFail();
    }
}
