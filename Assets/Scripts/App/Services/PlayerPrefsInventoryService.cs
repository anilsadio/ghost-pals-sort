using System;
using System.Collections.Generic;
using GhostPalsSort.Config.Inventory;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Services;
using MessagePipe;
using VContainer;

namespace GhostPalsSort.App.Services
{
    /// <summary>
    /// Inventory saved as one JSON string in PlayerPrefs. The first launch grants every catalog item its start amount
    /// once; later launches only read the save.
    /// </summary>
    public sealed class PlayerPrefsInventoryService : IInventoryService
    {
        public const string SaveKey = "gps.inventory";

        private readonly InventoryItemCatalog m_Catalog;
        private readonly IPublisher<InventoryChangedMessage> m_Changed;
        private readonly string m_Key;
        private readonly Dictionary<InventoryItemType, int> m_Amounts = new();

        [Inject]
        public PlayerPrefsInventoryService(InventoryItemCatalog catalog, IPublisher<InventoryChangedMessage> changed)
            : this(catalog, changed, SaveKey)
        {
        }

        // A null publisher is allowed for tools and tests that do not observe changes.
        public PlayerPrefsInventoryService(
            InventoryItemCatalog catalog, IPublisher<InventoryChangedMessage> changed, string key)
        {
            m_Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            m_Changed = changed;
            m_Key = key;
            Load();
        }

        public int GetAmount(InventoryItemType type)
        {
            return m_Amounts.TryGetValue(type, out int amount) ? amount : 0;
        }

        public void Add(InventoryItemType type, int amount)
        {
            long total = (long)GetAmount(type) + amount;
            Set(type, (int)Math.Clamp(total, 0L, int.MaxValue));
        }

        public bool TrySpend(InventoryItemType type, int amount)
        {
            if (amount < 0 || GetAmount(type) < amount)
            {
                return false;
            }

            Set(type, GetAmount(type) - amount);
            return true;
        }

        public void Set(InventoryItemType type, int amount)
        {
            int clamped = Math.Max(0, amount);
            if (GetAmount(type) == clamped)
            {
                return;
            }

            m_Amounts[type] = clamped;
            Save();
            m_Changed?.Publish(new InventoryChangedMessage(type, clamped));
        }

        // An entry in the save means that item was granted; catalog items without one get their start amount now, so
        // an item added later reaches existing players too. A corrupt save counts as empty.
        private void Load()
        {
            InventorySave save = ReadSave();
            for (int entryIndex = 0; entryIndex < save.Items.Count; entryIndex++)
            {
                m_Amounts[(InventoryItemType)save.Items[entryIndex].Type] = Math.Max(0, save.Items[entryIndex].Amount);
            }

            bool granted = false;
            for (int itemIndex = 0; itemIndex < m_Catalog.Items.Count; itemIndex++)
            {
                InventoryItemInfo info = m_Catalog.Items[itemIndex];
                if (info != null && !m_Amounts.ContainsKey(info.Type))
                {
                    m_Amounts[info.Type] = info.StartAmount;
                    granted = true;
                }
            }

            if (granted)
            {
                Save();
            }
        }

        private InventorySave ReadSave()
        {
            string json = UnityEngine.PlayerPrefs.GetString(m_Key, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                return new InventorySave();
            }

            try
            {
                return UnityEngine.JsonUtility.FromJson<InventorySave>(json) ?? new InventorySave();
            }
            catch (ArgumentException)
            {
                WarnCorruptSave();
                return new InventorySave();
            }
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private static void WarnCorruptSave()
        {
            UnityEngine.Debug.LogWarning("Inventory save is corrupt; start amounts are granted again.");
        }

        private void Save()
        {
            var save = new InventorySave();
            foreach (KeyValuePair<InventoryItemType, int> pair in m_Amounts)
            {
                save.Items.Add(new InventoryEntry { Type = (int)pair.Key, Amount = pair.Value });
            }

            UnityEngine.PlayerPrefs.SetString(m_Key, UnityEngine.JsonUtility.ToJson(save));
            UnityEngine.PlayerPrefs.Save();
        }

        [Serializable]
        private sealed class InventorySave
        {
            public List<InventoryEntry> Items = new();
        }

        [Serializable]
        private struct InventoryEntry
        {
            public int Type;
            public int Amount;
        }
    }
}
