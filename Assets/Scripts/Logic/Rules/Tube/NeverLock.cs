using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    internal sealed class NeverLock : ILockRule
    {
        public static readonly NeverLock Instance = new NeverLock();

        private NeverLock()
        {
        }

        public bool CanLock(TubeModel tube, BoardModel board)
        {
            return false;
        }

        public bool WouldLockWith(TubeModel tube, PalColor color, int count, BoardModel board)
        {
            return false;
        }

        public bool Accepts(TubeModel tube, PalColor color, bool colorHasBoundTube)
        {
            return false;
        }
    }
}
