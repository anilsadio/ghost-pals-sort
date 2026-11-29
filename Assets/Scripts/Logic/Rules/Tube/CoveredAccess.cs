using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    public sealed class CoveredAccess : IAccessRule
    {
        public static readonly CoveredAccess Instance = new CoveredAccess();

        private CoveredAccess()
        {
        }

        public bool CanSelect(TubeModel tube)
        {
            return !tube.IsCovered;
        }

        public bool CanReceive(TubeModel tube)
        {
            return !tube.IsCovered;
        }

        public bool TryOpen(TubeModel tube, PalColor lockedColor)
        {
            if (!tube.IsCovered || tube.CoverColor != lockedColor)
            {
                return false;
            }

            tube.IsCovered = false;
            return true;
        }
    }
}
