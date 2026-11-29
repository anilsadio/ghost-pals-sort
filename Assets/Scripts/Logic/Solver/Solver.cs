using System;
using System.Collections.Generic;
using System.Threading;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Session;

namespace GhostPalsSort.Logic.Solving
{
    public static class Solver
    {
        public const int DefaultMaxStates = 2000000;

        private const int k_CancelCheckMask = 1023;
        private const int k_ScoreLock = 1000;
        private const int k_ScoreProgress = 100;
        private const int k_ScoreSameColor = 10;
        private const int k_ScoreEmpty = 1;

        public static SolverResult Solve(LevelData level, int maxStates = DefaultMaxStates, CancellationToken cancellationToken = default)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return new SolverResult(SolverStatus.Unknown, Array.Empty<SolverMove>(), 0);
            }

            BoardModel board = LevelBuilder.Build(level);
            var hasher = new StateHasher(board.TubeCount);
            var visited = new HashSet<ulong> { hasher.Hash(board) };
            var frames = new List<Frame> { new Frame(board) };
            int explored = 1;

            if (IsWon(board))
            {
                return new SolverResult(SolverStatus.Solvable, Array.Empty<SolverMove>(), explored);
            }

            GenerateMoves(frames[0], -1, -1);
            int depth = 0;
            int iterations = 0;
            while (depth >= 0)
            {
                Frame frame = frames[depth];
                if (frame.Next >= frame.Count)
                {
                    depth--;
                    continue;
                }

                iterations++;
                if ((iterations & k_CancelCheckMask) == 0 && cancellationToken.IsCancellationRequested)
                {
                    return new SolverResult(SolverStatus.Unknown, Array.Empty<SolverMove>(), explored);
                }

                int moveIndex = frame.Next;
                frame.Next++;
                int src = frame.Src[moveIndex];
                int dst = frame.Dst[moveIndex];

                Frame child = GetFrame(frames, depth + 1, board);
                child.Board.CopyStateFrom(frame.Board);
                MoveOutcome outcome = MoveExecutor.Apply(child.Board, src, dst, null);
                if (!visited.Add(hasher.Hash(child.Board)))
                {
                    continue;
                }

                explored++;
                if (IsWon(child.Board))
                {
                    return new SolverResult(SolverStatus.Solvable, CollectPath(frames, depth + 1), explored);
                }

                if (explored >= maxStates)
                {
                    return new SolverResult(SolverStatus.Unknown, Array.Empty<SolverMove>(), explored);
                }

                bool plainMove = outcome.RevealedPalId < 0 && !outcome.Irreversible && outcome.Returned == 0;
                GenerateMoves(child, plainMove ? src : -1, plainMove ? dst : -1);
                depth++;
            }

            return new SolverResult(SolverStatus.Unsolvable, Array.Empty<SolverMove>(), explored);
        }

        private static bool IsWon(BoardModel board)
        {
            return board.LockedColorCount == board.ColorCount;
        }

        private static Frame GetFrame(List<Frame> frames, int index, BoardModel template)
        {
            if (index == frames.Count)
            {
                frames.Add(new Frame(template.Clone()));
            }

            return frames[index];
        }

        private static SolverMove[] CollectPath(List<Frame> frames, int length)
        {
            var moves = new SolverMove[length];
            for (int index = 0; index < length; index++)
            {
                Frame frame = frames[index];
                moves[index] = new SolverMove(frame.Src[frame.Next - 1], frame.Dst[frame.Next - 1]);
            }

            return moves;
        }

        private static void GenerateMoves(Frame frame, int prevSrc, int prevDst)
        {
            BoardModel board = frame.Board;
            frame.Count = 0;
            frame.Next = 0;
            for (int srcIndex = 0; srcIndex < board.TubeCount; srcIndex++)
            {
                TubeModel src = board.GetTube(srcIndex);
                TopGroup group = MoveRules.GetTopGroup(src);
                if (!group.IsValid)
                {
                    continue;
                }

                for (int dstIndex = 0; dstIndex < board.TubeCount; dstIndex++)
                {
                    TubeModel dst = board.GetTube(dstIndex);
                    if (!MoveRules.IsValidTarget(src, dst, group.Color))
                    {
                        continue;
                    }

                    if ((srcIndex == prevDst && dstIndex == prevSrc) || IsRelabel(src, dst, group))
                    {
                        continue;
                    }

                    AddMove(frame, srcIndex, dstIndex, Score(src, dst, group));
                }
            }
        }

        private static bool IsRelabel(TubeModel src, TubeModel dst, TopGroup group)
        {
            return dst.IsEmpty
                && group.Count == src.Count
                && group.Count < dst.Capacity
                && src.Kind != TubeKind.Giver
                && src.Kind == dst.Kind
                && src.Capacity == dst.Capacity
                && src.BoundColor == dst.BoundColor;
        }

        private static int Score(TubeModel src, TubeModel dst, TopGroup group)
        {
            int moved = MoveRules.MoveCount(group.Count, dst);
            if (WouldFillUniform(dst, group.Color, moved))
            {
                return k_ScoreLock;
            }

            bool revealsBelow = moved == group.Count && src.Count > moved && src.PeekAt(src.Count - moved - 1).IsHidden;
            bool refills = src.Kind == TubeKind.Giver && moved == src.Count;
            if (revealsBelow || refills)
            {
                return k_ScoreProgress;
            }

            return dst.IsEmpty ? k_ScoreEmpty : k_ScoreSameColor;
        }

        private static bool WouldFillUniform(TubeModel dst, PalColor color, int moved)
        {
            if (dst.Kind != TubeKind.Target || dst.Count + moved != dst.Capacity)
            {
                return false;
            }

            for (int slot = 0; slot < dst.Count; slot++)
            {
                Pal pal = dst.PeekAt(slot);
                if (pal.IsHidden || pal.Color != color)
                {
                    return false;
                }
            }

            return true;
        }

        private static void AddMove(Frame frame, int src, int dst, int score)
        {
            int position = frame.Count;
            while (position > 0 && frame.Score[position - 1] < score)
            {
                frame.Src[position] = frame.Src[position - 1];
                frame.Dst[position] = frame.Dst[position - 1];
                frame.Score[position] = frame.Score[position - 1];
                position--;
            }

            frame.Src[position] = src;
            frame.Dst[position] = dst;
            frame.Score[position] = score;
            frame.Count++;
        }

        private sealed class Frame
        {
            public Frame(BoardModel board)
            {
                Board = board;
                int capacity = board.TubeCount * board.TubeCount;
                Src = new int[capacity];
                Dst = new int[capacity];
                Score = new int[capacity];
            }

            public BoardModel Board { get; }
            public int[] Src { get; }
            public int[] Dst { get; }
            public int[] Score { get; }
            public int Count { get; set; }
            public int Next { get; set; }
        }
    }
}
