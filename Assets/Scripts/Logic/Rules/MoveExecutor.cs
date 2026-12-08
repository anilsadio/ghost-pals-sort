using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules.Tube;
using GhostPalsSort.Logic.Undo;

namespace GhostPalsSort.Logic.Rules
{
    internal static class MoveExecutor
    {
        public static MoveOutcome Apply(BoardModel board, int srcId, int dstId, IGameEventSink sink)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (sink == null)
            {
                throw new ArgumentNullException(nameof(sink));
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
            sink.OnPalsMoved(new PalsMovedMessage(srcId, dstId, moved, returned, false));

            int revealedPalId = MysteryReveal.RevealTop(src, sink);
            bool locked = TryLock(board, dst, group.Color, sink);
            bool coverOpened = locked && OpenCovers(board, group.Color, sink);
            bool supplied = ApplySupply(src, sink);

            bool irreversible = locked || coverOpened || supplied;
            return new MoveOutcome(moved, returned, locked, irreversible, revealedPalId, new MoveRecord(srcId, dstId, moved));
        }

        // Undo of a reversible move (no lock, cover open or supply). A Mystery Pal the move revealed stays revealed.
        public static void Revert(BoardModel board, MoveRecord record, IGameEventSink sink)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (sink == null)
            {
                throw new ArgumentNullException(nameof(sink));
            }

            Transfer(board.GetTube(record.To), board.GetTube(record.From), record.Count);
            sink.OnPalsMoved(new PalsMovedMessage(record.To, record.From, record.Count, 0, true));
        }

        private static bool OpenCovers(BoardModel board, PalColor lockedColor, IGameEventSink sink)
        {
            bool opened = false;
            for (int tubeIndex = 0; tubeIndex < board.TubeCount; tubeIndex++)
            {
                TubeModel tube = board.GetTube(tubeIndex);
                if (!tube.Access.TryOpen(tube, lockedColor))
                {
                    continue;
                }

                opened = true;
                sink.OnCoverOpened(new CoverOpenedMessage(tube.Id));
                MysteryReveal.RevealTop(tube, sink);
            }

            return opened;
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

        private static bool TryLock(BoardModel board, TubeModel dst, PalColor color, IGameEventSink sink)
        {
            if (!MoveRules.CanLock(dst, board))
            {
                return false;
            }

            MysteryReveal.RevealAll(dst, sink);
            dst.MarkLocked();
            if (board.IsColorLocked(color))
            {
                board.AddLockedColor();
            }

            sink.OnTubeLocked(new TubeLockedMessage(dst.Id, color));
            return true;
        }

        private static bool ApplySupply(TubeModel src, IGameEventSink sink)
        {
            SupplyResult result = src.Supply.OnTopTaken(src);
            switch (result.Kind)
            {
                case SupplyResultKind.Refilled:
                    sink.OnGiverRefilled(new GiverRefilledMessage(src.Id, result.Count, src.GiverRemaining));
                    return true;
                case SupplyResultKind.Closed:
                    sink.OnGiverClosed(new GiverClosedMessage(src.Id));
                    return true;
                default:
                    return false;
            }
        }
    }
}
