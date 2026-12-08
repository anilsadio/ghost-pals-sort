namespace GhostPalsSort.Logic.Session
{
    /// <summary>Development-only jump to any level of the sequence (editor and development builds).</summary>
    public interface ILevelDebugNavigation
    {
        /// <summary>Starts the level at <paramref name="index"/>, clamped to the sequence.</summary>
        void Load(int index);
    }
}
