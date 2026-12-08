using System.Collections.Generic;
using GhostPalsSort.Logic.Services;
using UnityEngine;

namespace GhostPalsSort.Config.Inventory
{
    // Every item the inventory knows. An item without an entry here has start amount 0.
    [CreateAssetMenu(menuName = "GhostPalsSort/Inventory Item Catalog", fileName = "InventoryItemCatalog")]
    public sealed class InventoryItemCatalog : ScriptableObject
    {
        [SerializeField] private InventoryItemInfo[] m_Items = new InventoryItemInfo[0];

        public IReadOnlyList<InventoryItemInfo> Items => m_Items;

        public bool TryGetInfo(InventoryItemType type, out InventoryItemInfo info)
        {
            for (int itemIndex = 0; itemIndex < m_Items.Length; itemIndex++)
            {
                if (m_Items[itemIndex] != null && m_Items[itemIndex].Type == type)
                {
                    info = m_Items[itemIndex];
                    return true;
                }
            }

            info = null;
            return false;
        }

        public int GetStartAmount(InventoryItemType type)
        {
            return TryGetInfo(type, out InventoryItemInfo info) ? info.StartAmount : 0;
        }

        private void OnValidate()
        {
            for (int itemIndex = 0; itemIndex < m_Items.Length; itemIndex++)
            {
                if (m_Items[itemIndex] == null)
                {
                    Debug.LogWarning(name + ": entry " + itemIndex + " is empty.", this);
                    continue;
                }

                for (int earlierIndex = 0; earlierIndex < itemIndex; earlierIndex++)
                {
                    if (m_Items[earlierIndex] != null && m_Items[earlierIndex].Type == m_Items[itemIndex].Type)
                    {
                        Debug.LogWarning(name + ": " + m_Items[itemIndex].Type + " is listed twice.", this);
                    }
                }
            }
        }
    }
}
