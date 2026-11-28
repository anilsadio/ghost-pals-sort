namespace GhostPalsSort.Logic.Rules.Tube
{
    public readonly struct SupplyResult
    {
        public static readonly SupplyResult NoChange = new SupplyResult(SupplyResultKind.None, 0);

        public readonly SupplyResultKind Kind;
        public readonly int Count;

        public SupplyResult(SupplyResultKind kind, int count)
        {
            Kind = kind;
            Count = count;
        }
    }
}
