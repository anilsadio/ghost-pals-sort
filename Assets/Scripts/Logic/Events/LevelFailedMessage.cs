namespace GhostPalsSort.Logic.Events
{
    public readonly struct LevelFailedMessage
    {
        public readonly int LevelIndex;

        public LevelFailedMessage(int levelIndex)
        {
            LevelIndex = levelIndex;
        }
    }
}
