using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    public sealed class OpenAccess : IAccessRule
    {
        public static readonly OpenAccess Instance = new OpenAccess();

        private OpenAccess()
        {
        }

        public bool CanSelect(TubeModel tube)
        {
            return true;
        }

        public bool CanReceive(TubeModel tube)
        {
            return true;
        }

        public bool TryOpen(TubeModel tube, PalColor lockedColor)
        {
            return false;
        }
    }
}
