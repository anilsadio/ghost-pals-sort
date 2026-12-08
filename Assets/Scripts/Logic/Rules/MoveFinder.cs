using System;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules
{
    internal static class MoveFinder
    {
        public static bool HasAnyMove(BoardModel board)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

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
                    if (MoveRules.IsValidTarget(src, board.GetTube(dstIndex), group.Color))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
