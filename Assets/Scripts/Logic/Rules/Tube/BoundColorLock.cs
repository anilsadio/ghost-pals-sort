using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    internal sealed class BoundColorLock : ILockRule
    {
        public static readonly BoundColorLock Instance = new BoundColorLock();

        private BoundColorLock()
        {
        }

        public bool CanLock(TubeModel tube, BoardModel board)
        {
            return !tube.IsEmpty && WouldLockWith(tube, tube.BoundColor, 0, board);
        }

        public bool WouldLockWith(TubeModel tube, PalColor color, int count, BoardModel board)
        {
            return color == tube.BoundColor
                && tube.Count + count == tube.Capacity
                && tube.HoldsOnly(color);
        }
    }
}
