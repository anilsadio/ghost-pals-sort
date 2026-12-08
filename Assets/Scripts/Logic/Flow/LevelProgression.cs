namespace GhostPalsSort.Logic.Flow
{
    public sealed class LevelProgression
    {
        public LevelProgression(int startIndex)
        {
            Current = Clamp(startIndex);
        }

        public int Current { get; private set; }

        public int Next => Current + 1;

        public void Advance()
        {
            Current = Next;
        }

        public void Set(int index)
        {
            Current = Clamp(index);
        }

        private static int Clamp(int index)
        {
            return index < 0 ? 0 : index;
        }
    }
}
