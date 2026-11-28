using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    public sealed class StaticStack : ISupplyRule
    {
        public static readonly StaticStack Instance = new StaticStack();

        private StaticStack()
        {
        }

        public int FreeSlots(TubeModel tube)
        {
            return tube.Capacity - tube.Count;
        }

        public bool CanBeEmptyTarget(TubeModel tube)
        {
            return true;
        }

        public SupplyResult OnTopTaken(TubeModel tube)
        {
            return SupplyResult.NoChange;
        }
    }
}
