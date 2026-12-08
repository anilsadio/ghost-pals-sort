using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.Logic.Events
{
    // An inventory amount changed (spend, add or set); Amount is the new amount.
    public readonly struct InventoryChangedMessage
    {
        public readonly InventoryItemType Type;
        public readonly int Amount;

        public InventoryChangedMessage(InventoryItemType type, int amount)
        {
            Type = type;
            Amount = amount;
        }
    }
}
