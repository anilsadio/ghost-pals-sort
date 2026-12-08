using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Events
{
    public readonly struct LevelStartedMessage
    {
        public readonly int LevelIndex;
        public readonly LevelDifficulty Difficulty;

        public LevelStartedMessage(int levelIndex, LevelDifficulty difficulty)
        {
            LevelIndex = levelIndex;
            Difficulty = difficulty;
        }
    }
}
