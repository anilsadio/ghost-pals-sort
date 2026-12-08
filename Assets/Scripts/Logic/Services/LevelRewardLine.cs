namespace GhostPalsSort.Logic.Services
{
    public readonly struct LevelRewardLine
    {
        public readonly InventoryItemType Item;
        public readonly int Count;

        public LevelRewardLine(InventoryItemType item, int count)
        {
            Item = item;
            Count = count;
        }
    }
}
