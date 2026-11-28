using System;

namespace GhostPalsSort.Logic.Flow
{
    public sealed class LevelProgression
    {
        public LevelProgression(int levelCount, int startIndex)
        {
            if (levelCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(levelCount));
            }

            Count = levelCount;
            Current = Clamp(startIndex);
        }

        public int Current { get; private set; }
        public int Count { get; }

        public void Advance()
        {
            Current = Current + 1 >= Count ? 0 : Current + 1;
        }

        public void Set(int index)
        {
            Current = Clamp(index);
        }

        private int Clamp(int index)
        {
            if (index < 0)
            {
                return 0;
            }

            return index >= Count ? Count - 1 : index;
        }
    }
}
