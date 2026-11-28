using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    public interface ISupplyRule
    {
        int FreeSlots(TubeModel tube);
        bool CanBeEmptyTarget(TubeModel tube);
        SupplyResult OnTopTaken(TubeModel tube);
    }
}
