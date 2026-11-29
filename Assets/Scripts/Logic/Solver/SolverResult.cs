using System.Collections.Generic;

namespace GhostPalsSort.Logic.Solving
{
    public sealed class SolverResult
    {
        public SolverResult(SolverStatus status, IReadOnlyList<SolverMove> moves, int exploredStates)
        {
            Status = status;
            Moves = moves;
            ExploredStates = exploredStates;
        }

        public SolverStatus Status { get; }
        public IReadOnlyList<SolverMove> Moves { get; }
        public int ExploredStates { get; }
    }
}
