namespace GhostPalsSort.App.Flow
{
    /// <summary>Player builds: there is never an override, the saved level always wins.</summary>
    public sealed class NoLevelStartOverride : ILevelStartOverride
    {
        public bool TryTake(out LevelStartRequest request)
        {
            request = default;
            return false;
        }
    }
}
