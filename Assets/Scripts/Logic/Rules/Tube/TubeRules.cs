namespace GhostPalsSort.Logic.Rules.Tube
{
    internal readonly struct TubeRules
    {
        public readonly IAccessRule Access;
        public readonly ILockRule Lock;
        public readonly ISupplyRule Supply;

        public TubeRules(IAccessRule access, ILockRule lockRule, ISupplyRule supply)
        {
            Access = access;
            Lock = lockRule;
            Supply = supply;
        }
    }
}
