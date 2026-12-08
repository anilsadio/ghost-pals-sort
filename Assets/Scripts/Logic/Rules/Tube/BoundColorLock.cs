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
            return Accepts(tube, color, true)
                && tube.Count + count == tube.Capacity
                && tube.HoldsOnly(color);
        }

        public bool Accepts(TubeModel tube, PalColor color, bool colorHasBoundTube)
        {
            return color == tube.BoundColor;
        }
    }
}
