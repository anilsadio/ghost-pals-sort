using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.Logic.Tests.Support
{
    public sealed class FakeSaveService : ISaveService
    {
        private int m_LevelIndex;

        public int WriteCount { get; private set; }

        public int LevelIndex
        {
            get => m_LevelIndex;
            set
            {
                m_LevelIndex = value;
                WriteCount++;
            }
        }
    }
}
