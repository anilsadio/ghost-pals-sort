using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    public sealed class AnyColorLock : ILockRule
    {
        public static readonly AnyColorLock Instance = new AnyColorLock();

        private AnyColorLock()
        {
        }

        public bool CanLock(TubeModel tube, BoardModel board)
        {
            if (tube.Count == 0 || tube.Count != tube.Capacity)
            {
                return false;
            }

            PalColor color = tube.PeekAt(0).Color;
            for (int slot = 1; slot < tube.Count; slot++)
            {
                if (tube.PeekAt(slot).Color != color)
                {
                    return false;
                }
            }

            // A tube completes only when it holds every Pal of its color: a tall tube (e.g. capacity 10) completes with
            // the color that has 10 Pals, and a 4-tube full of that color does not lock early.
            int total = board.GetColorTotal(color);
            if (total > 0 && tube.Count != total)
            {
                return false;
            }

            return !board.HasColorTube(color);
        }
    }
}
