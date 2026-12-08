using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    internal sealed class AnyColorLock : ILockRule
    {
        public static readonly AnyColorLock Instance = new AnyColorLock();

        private AnyColorLock()
        {
        }

        public bool CanLock(TubeModel tube, BoardModel board)
        {
            return !tube.IsEmpty && WouldLockWith(tube, tube.PeekAt(0).Color, 0, board);
        }

        // A color with its own bound tube only locks there.
        public bool WouldLockWith(TubeModel tube, PalColor color, int count, BoardModel board)
        {
            return tube.Count + count == tube.Capacity
                && tube.HoldsOnly(color)
                && Accepts(tube, color, board.HasBoundTubeFor(color));
        }

        public bool Accepts(TubeModel tube, PalColor color, bool colorHasBoundTube)
        {
            return !colorHasBoundTube;
        }
    }
}
