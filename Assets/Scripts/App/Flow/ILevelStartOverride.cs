namespace GhostPalsSort.App.Flow
{
    /// <summary>A one-shot request to start somewhere other than the saved level (editor "play this level").</summary>
    public interface ILevelStartOverride
    {
        /// <summary>Returns true and consumes the request when one is pending.</summary>
        bool TryTake(out LevelStartRequest request);
    }
}
