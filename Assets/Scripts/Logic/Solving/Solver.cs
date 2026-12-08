using System;
using System.Collections.Generic;
using System.Threading;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Session;

namespace GhostPalsSort.Logic.Solving
{
    // Design-time solvability check: greedy depth-first search over the true board state (hidden colors included).
    // Visited states are kept as 64-bit hashes only. Two different states can collide, which would wrongly prune one
    // of them; at a few million states the chance is about 1e-7, acceptable for an editor/test tool, never used at runtime.
    public static class Solver
    {
        public const int DefaultMaxStates = 2000000;

        private const int k_CancelCheckMask = 1023;

        public static SolverResult Solve(LevelData level, int maxStates = DefaultMaxStates, CancellationToken cancellationToken = default)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return Unfinished(SolverStatus.Unknown, 0);
            }

            BoardModel board = LevelBuilder.Build(level);
            if (board.IsSolved)
            {
                return new SolverResult(SolverStatus.Solvable, Array.Empty<SolverMove>(), 1);
            }

            return Search(board, maxStates, cancellationToken);
        }

        private static SolverResult Search(BoardModel board, int maxStates, CancellationToken cancellationToken)
        {
            var hasher = new StateHasher(board.TubeCount);
            var visited = new HashSet<ulong> { hasher.Hash(board) };
            var frames = new List<SolverFrame> { new SolverFrame(board) };
            MoveOrdering.Fill(frames[0], TubeIds.k_NoTube, TubeIds.k_NoTube);
            int explored = 1;
            int iterations = 0;
            int depth = 0;
            while (depth >= 0)
            {
                SolverFrame frame = frames[depth];
                if (!frame.HasNext)
                {
                    depth--;
                    continue;
                }

                iterations++;
                if ((iterations & k_CancelCheckMask) == 0 && cancellationToken.IsCancellationRequested)
                {
                    return Unfinished(SolverStatus.Unknown, explored);
                }

                SolverFrame child = GetFrame(frames, depth + 1, board);
                if (!TryExpand(frame, child, hasher, visited))
                {
                    continue;
                }

                explored++;
                if (child.Board.IsSolved)
                {
                    return new SolverResult(SolverStatus.Solvable, CollectPath(frames, depth + 1), explored);
                }

                if (explored >= maxStates)
                {
                    return Unfinished(SolverStatus.Unknown, explored);
                }

                depth++;
            }

            return Unfinished(SolverStatus.Unsolvable, explored);
        }

        // Applies the frame's next move on the child's board. Returns false when that state was already visited;
        // otherwise fills the child's candidate moves.
        private static bool TryExpand(SolverFrame frame, SolverFrame child, StateHasher hasher, HashSet<ulong> visited)
        {
            SolverMove move = frame.TakeNext();
            child.Board.CopyStateFrom(frame.Board);
            MoveOutcome outcome = MoveExecutor.Apply(child.Board, move.From, move.To, NullGameEventSink.Instance);
            if (!visited.Add(hasher.Hash(child.Board)))
            {
                return false;
            }

            if (IsPlainMove(outcome))
            {
                MoveOrdering.Fill(child, move.To, move.From);
            }
            else
            {
                MoveOrdering.Fill(child, TubeIds.k_NoTube, TubeIds.k_NoTube);
            }

            return true;
        }

        // A plain move can be undone by its exact inverse, so the inverse is never worth exploring right after it.
        private static bool IsPlainMove(MoveOutcome outcome)
        {
            return !outcome.Revealed && !outcome.Irreversible && outcome.Returned == 0;
        }

        private static SolverFrame GetFrame(List<SolverFrame> frames, int index, BoardModel template)
        {
            if (index == frames.Count)
            {
                frames.Add(new SolverFrame(template.Clone()));
            }

            return frames[index];
        }

        private static SolverMove[] CollectPath(List<SolverFrame> frames, int length)
        {
            var moves = new SolverMove[length];
            for (int index = 0; index < length; index++)
            {
                moves[index] = frames[index].Taken;
            }

            return moves;
        }

        private static SolverResult Unfinished(SolverStatus status, int explored)
        {
            return new SolverResult(status, Array.Empty<SolverMove>(), explored);
        }
    }
}
