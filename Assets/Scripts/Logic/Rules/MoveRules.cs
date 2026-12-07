using System;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules
{
    internal static class MoveRules
    {
        public static TopGroup GetTopGroup(TubeModel tube)
        {
            if (tube == null)
            {
                throw new ArgumentNullException(nameof(tube));
            }

            if (tube.IsLocked || tube.IsEmpty || !tube.Access.CanSelect(tube))
            {
                return TopGroup.None;
            }

            Pal top = tube.Top;
            if (top.IsHidden)
            {
                return TopGroup.None;
            }

            int count = 1;
            for (int slot = tube.Count - 2; slot >= 0; slot--)
            {
                Pal pal = tube.PeekAt(slot);
                if (pal.IsHidden || pal.Color != top.Color)
                {
                    break;
                }

                count++;
            }

            return new TopGroup(tube.Id, top.Color, count);
        }

        public static bool IsValidTarget(TubeModel src, TubeModel dst, PalColor color)
        {
            if (src == null)
            {
                throw new ArgumentNullException(nameof(src));
            }

            if (dst == null)
            {
                throw new ArgumentNullException(nameof(dst));
            }

            if (dst == src || dst.IsLocked || !dst.Access.CanReceive(dst))
            {
                return false;
            }

            if (dst.IsEmpty)
            {
                return dst.Supply.CanBeEmptyTarget(dst);
            }

            return dst.Top.Color == color && dst.Supply.FreeSlots(dst) > 0;
        }

        public static int MoveCount(int groupSize, TubeModel dst)
        {
            if (dst == null)
            {
                throw new ArgumentNullException(nameof(dst));
            }

            return Math.Min(groupSize, dst.Supply.FreeSlots(dst));
        }

        public static bool CanLock(TubeModel tube, BoardModel board)
        {
            if (tube == null)
            {
                throw new ArgumentNullException(nameof(tube));
            }

            return !tube.IsLocked && tube.Lock.CanLock(tube, board);
        }
    }
}
