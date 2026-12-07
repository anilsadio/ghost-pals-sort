namespace GhostPalsSort.Logic.Solving
{
    public readonly struct SolverMove
    {
        public readonly int From;
        public readonly int To;

        public SolverMove(int from, int to)
        {
            From = from;
            To = to;
        }
    }
}
