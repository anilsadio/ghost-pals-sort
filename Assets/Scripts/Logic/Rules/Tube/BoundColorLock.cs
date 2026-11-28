using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    public sealed class BoundColorLock : ILockRule
    {
        public static readonly BoundColorLock Instance = new BoundColorLock();

        private BoundColorLock()
        {
        }

        public bool CanLock(TubeModel tube, BoardModel board)
        {
            if (tube.Count == 0 || tube.Count != tube.Capacity)
            {
                return false;
            }

            for (int slot = 0; slot < tube.Count; slot++)
            {
                if (tube.PeekAt(slot).Color != tube.BoundColor)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
