namespace GhostPalsSort.Logic.Events
{
    public readonly struct LevelWonMessage
    {
        public readonly int LevelIndex;

        public LevelWonMessage(int levelIndex)
        {
            LevelIndex = levelIndex;
        }
    }
}
