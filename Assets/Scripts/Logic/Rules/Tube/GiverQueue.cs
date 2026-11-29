using System;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    public sealed class GiverQueue : ISupplyRule
    {
        public static readonly GiverQueue Instance = new GiverQueue();

        private GiverQueue()
        {
        }

        public int FreeSlots(TubeModel tube)
        {
            return tube.IsClosed ? 0 : tube.VisibleSlots - tube.Count;
        }

        public bool CanBeEmptyTarget(TubeModel tube)
        {
            return false;
        }

        public SupplyResult OnTopTaken(TubeModel tube)
        {
            if (tube.Count > 0)
            {
                return SupplyResult.NoChange;
            }

            if (tube.GiverRemaining <= 0)
            {
                tube.IsClosed = true;
                return new SupplyResult(SupplyResultKind.Closed, 0);
            }

            int count = Math.Min(tube.VisibleSlots, tube.GiverRemaining);
            for (int index = 0; index < count; index++)
            {
                tube.Push(tube.DequeueGiverPal().WithRevealed());
            }

            return new SupplyResult(SupplyResultKind.Refilled, count);
        }
    }
}
