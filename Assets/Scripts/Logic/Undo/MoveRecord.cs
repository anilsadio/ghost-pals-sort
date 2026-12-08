namespace GhostPalsSort.Logic.Undo
{
    internal readonly struct MoveRecord
    {
        public readonly int From;
        public readonly int To;
        public readonly int Count;

        public MoveRecord(int from, int to, int count)
        {
            From = from;
            To = to;
            Count = count;
        }
    }
}
