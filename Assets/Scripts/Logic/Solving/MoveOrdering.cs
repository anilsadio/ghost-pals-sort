using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;

namespace GhostPalsSort.Logic.Solving
{
    // Candidate moves for one search depth, pruned and ranked: lock > reveal/refill > same color > empty tube.
    internal static class MoveOrdering
    {
        public const int k_ScoreLock = 1000;
        public const int k_ScoreProgress = 100;
        public const int k_ScoreSameColor = 10;
        public const int k_ScoreEmpty = 1;

        // skipSrc/skipDst: the inverse of the previous move when that move had no side effects, else k_NoTube.
        public static void Fill(SolverFrame frame, int skipSrc, int skipDst)
        {
            BoardModel board = frame.Board;
            frame.Clear();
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
                    bool isSkipped = srcIndex == skipSrc && dstIndex == skipDst;
                    if (isSkipped || !MoveRules.IsValidTarget(src, dst, group.Color) || IsRelabel(src, dst, group))
                    {
                        continue;
                    }

                    frame.Insert(srcIndex, dstIndex, Score(src, dst, group, board));
                }
            }
        }

        public static int Score(TubeModel src, TubeModel dst, TopGroup group, BoardModel board)
        {
            int moved = MoveRules.MoveCount(group.Count, dst);
            if (dst.Lock.WouldLockWith(dst, group.Color, moved, board) && board.CanPlaceRest(group.Color, dst, moved))
            {
                return k_ScoreLock;
            }

            bool revealsBelow = moved == group.Count && src.Count > moved && src.PeekAt(src.Count - moved - 1).IsHidden;
            bool triggersSupply = moved == src.Count && src.Supply.ReactsToEmptying(src);
            if (revealsBelow || triggersSupply)
            {
                return k_ScoreProgress;
            }

            return dst.IsEmpty ? k_ScoreEmpty : k_ScoreSameColor;
        }

        // Moving a whole single-color tube into an empty tube that behaves the same only renames the tubes,
        // unless the move fills (and may lock) the destination. Access needs no check: both tubes already passed
        // IsValidTarget/GetTopGroup, and an opened cover never closes again.
        public static bool IsRelabel(TubeModel src, TubeModel dst, TopGroup group)
        {
            return dst.IsEmpty
                && group.Count == src.Count
                && group.Count < dst.Capacity
                && src.Lock == dst.Lock
                && src.Supply == dst.Supply
                && src.Capacity == dst.Capacity
                && src.BoundColor == dst.BoundColor;
        }
    }
}
