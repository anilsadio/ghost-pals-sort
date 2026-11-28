using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    public interface IAccessRule
    {
        bool CanSelect(TubeModel tube);
        bool CanReceive(TubeModel tube);
        bool TryOpen(TubeModel tube, PalColor lockedColor);
    }
}
