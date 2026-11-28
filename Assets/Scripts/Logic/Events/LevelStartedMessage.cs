namespace GhostPalsSort.Logic.Events
{
    public readonly struct LevelStartedMessage
    {
        public readonly int LevelIndex;

        public LevelStartedMessage(int levelIndex)
        {
            LevelIndex = levelIndex;
        }
    }
}
