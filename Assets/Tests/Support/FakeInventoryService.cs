using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.Tests.Support
{
    public sealed class FakeInventoryService : IInventoryService
    {
        private readonly Dictionary<InventoryItemType, int> m_Amounts = new();

        // Plenty of stock by default so tests of other behavior never run out.
        public FakeInventoryService(int undo = 99, int extraTube = 99)
        {
            m_Amounts[InventoryItemType.Undo] = undo;
            m_Amounts[InventoryItemType.ExtraTube] = extraTube;
        }

        public int GetAmount(InventoryItemType type)
        {
            return m_Amounts.TryGetValue(type, out int amount) ? amount : 0;
        }

        public void Add(InventoryItemType type, int amount)
        {
            Set(type, GetAmount(type) + amount);
        }

        public bool TrySpend(InventoryItemType type, int amount)
        {
            if (GetAmount(type) < amount)
            {
                return false;
            }

            Set(type, GetAmount(type) - amount);
            return true;
        }

        public void Set(InventoryItemType type, int amount)
        {
            m_Amounts[type] = Math.Max(0, amount);
        }
    }
}
