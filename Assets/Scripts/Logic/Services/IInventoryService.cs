namespace GhostPalsSort.Logic.Services
{
    // Counted items the player owns (boosters), saved on the device. Amounts never go below zero.
    public interface IInventoryService
    {
        int GetAmount(InventoryItemType type);

        void Add(InventoryItemType type, int amount);

        /// <summary>Removes the amount when the stock covers it; otherwise changes nothing and returns false.</summary>
        bool TrySpend(InventoryItemType type, int amount);

        void Set(InventoryItemType type, int amount);
    }
}
