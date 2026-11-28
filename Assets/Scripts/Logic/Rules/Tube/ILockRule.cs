using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    public interface ILockRule
    {
        bool CanLock(TubeModel tube, BoardModel board);
    }
}
