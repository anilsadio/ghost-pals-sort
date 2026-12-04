using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules.Tube;
using GhostPalsSort.Logic.Undo;

namespace GhostPalsSort.Logic.Rules
{
    public static class MoveExecutor
    {
        public static MoveOutcome Apply(BoardModel board, int srcId, int dstId, IGameEventSink sink)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            TubeModel src = board.GetTube(srcId);
            TubeModel dst = board.GetTube(dstId);
            TopGroup group = MoveRules.GetTopGroup(src);
            if (!group.IsValid || !MoveRules.IsValidTarget(src, dst, group.Color))
            {
                throw new InvalidOperationException("Move is not valid");
            }

            int moved = MoveRules.MoveCount(group.Count, dst);
            int returned = group.Count - moved;
            Transfer(src, dst, moved);
            sink?.OnPalsMoved(new PalsMovedMessage(srcId, dstId, moved, returned, false));

            int revealedPalId = RevealNewTop(src, srcId, sink);
            bool locked = TryLock(board, dst, group.Color, sink, out bool coverOpened);
            bool refilled = ApplySupply(src, srcId, sink);

            bool irreversible = locked || coverOpened || refilled;
            return new MoveOutcome(moved, returned, locked, irreversible, revealedPalId, new MoveRecord(srcId, dstId, moved));
        }

        public static void ApplyUndo(BoardModel board, MoveRecord record, IGameEventSink sink)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            TubeModel from = board.GetTube(record.From);
            TubeModel to = board.GetTube(record.To);
            Transfer(to, from, record.Count);
            sink?.OnPalsMoved(new PalsMovedMessage(record.To, record.From, record.Count, 0, true));
        }

        private static void Transfer(TubeModel from, TubeModel to, int count)
        {
            int baseSlot = from.Count - count;
            for (int offset = 0; offset < count; offset++)
            {
                to.Push(from.PeekAt(baseSlot + offset));
            }

            for (int offset = 0; offset < count; offset++)
            {
                from.Pop();
            }
        }

        private static int RevealNewTop(TubeModel src, int srcId, IGameEventSink sink)
        {
            if (src.IsEmpty || src.IsCovered || !src.Top.IsHidden)
            {
                return -1;
            }

            Pal revealed = src.Top.WithRevealed();
            src.SetAt(src.Count - 1, revealed);
            sink?.OnPalRevealed(new PalRevealedMessage(srcId, revealed.PalId, revealed.Color));
            RevealSameColorBelow(src, src.Count - 1, revealed.Color, sink);
            return revealed.PalId;
        }

        // Hidden Pals directly below a revealed Pal open with it while they share its color (GDD 5.7.1, v1.2).
        internal static void RevealSameColorBelow(TubeModel tube, int revealedSlot, PalColor color, IGameEventSink sink)
        {
            for (int slot = revealedSlot - 1; slot >= 0; slot--)
            {
                Pal below = tube.PeekAt(slot);
                if (!below.IsHidden || below.Color != color)
                {
                    return;
                }

                Pal revealed = below.WithRevealed();
                tube.SetAt(slot, revealed);
                sink?.OnPalRevealed(new PalRevealedMessage(tube.Id, revealed.PalId, revealed.Color));
            }
        }

        private static bool TryLock(BoardModel board, TubeModel dst, PalColor color, IGameEventSink sink, out bool coverOpened)
        {
            coverOpened = false;
            if (!MoveRules.CanLock(dst, board))
            {
                return false;
            }

            RevealAll(dst, sink);
            dst.IsLocked = true;
            board.LockedColorCount++;
            sink?.OnTubeLocked(new TubeLockedMessage(dst.Id, color));

            for (int tubeIndex = 0; tubeIndex < board.TubeCount; tubeIndex++)
            {
                TubeModel tube = board.GetTube(tubeIndex);
                if (tube.Access.TryOpen(tube, color))
                {
                    coverOpened = true;
                    sink?.OnCoverOpened(new CoverOpenedMessage(tube.Id));
                    RevealOpenedTop(tube, sink);
                }
            }

            return true;
        }

        private static void RevealOpenedTop(TubeModel tube, IGameEventSink sink)
        {
            RevealNewTop(tube, tube.Id, sink);
        }

        private static void RevealAll(TubeModel tube, IGameEventSink sink)
        {
            for (int slot = 0; slot < tube.Count; slot++)
            {
                Pal pal = tube.PeekAt(slot);
                if (!pal.IsHidden)
                {
                    continue;
                }

                Pal revealed = pal.WithRevealed();
                tube.SetAt(slot, revealed);
                sink?.OnPalRevealed(new PalRevealedMessage(tube.Id, revealed.PalId, revealed.Color));
            }
        }

        private static bool ApplySupply(TubeModel src, int srcId, IGameEventSink sink)
        {
            SupplyResult result = src.Supply.OnTopTaken(src);
            switch (result.Kind)
            {
                case SupplyResultKind.Refilled:
                    sink?.OnGiverRefilled(new GiverRefilledMessage(srcId, result.Count, src.GiverRemaining));
                    return true;
                case SupplyResultKind.Closed:
                    sink?.OnGiverClosed(new GiverClosedMessage(srcId));
                    return true;
                default:
                    return false;
            }
        }
    }
}
