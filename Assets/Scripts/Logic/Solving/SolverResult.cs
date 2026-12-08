using System.Collections.Generic;

namespace GhostPalsSort.Logic.Solving
{
    public sealed record SolverResult(SolverStatus Status, IReadOnlyList<SolverMove> Moves, int ExploredStates);
}
