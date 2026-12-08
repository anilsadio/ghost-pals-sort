using System;
using System.Collections.Generic;

namespace GhostPalsSort.Logic.Services
{
    public sealed class LevelRewardLedger : IRewardSummary
    {
        private readonly ILevelRewardTable m_Table;
        private readonly IInventoryService m_Inventory;
        private readonly List<LevelRewardLine> m_Pending = new List<LevelRewardLine>();

        public LevelRewardLedger(ILevelRewardTable table, IInventoryService inventory)
        {
            m_Table = table ?? throw new ArgumentNullException(nameof(table));
            m_Inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        }

        public IReadOnlyList<LevelRewardLine> Pending => m_Pending;

        public void Grant(int rosterSlot)
        {
            if (!m_Table.TryGet(rosterSlot, out IReadOnlyList<LevelRewardLine> lines))
            {
                return;
            }

            for (int lineIndex = 0; lineIndex < lines.Count; lineIndex++)
            {
                LevelRewardLine line = lines[lineIndex];
                if (line.Count <= 0)
                {
                    continue;
                }

                m_Inventory.Add(line.Item, line.Count);
                AddPending(line);
            }
        }

        public void ClearPending()
        {
            m_Pending.Clear();
        }

        private void AddPending(LevelRewardLine line)
        {
            for (int pendingIndex = 0; pendingIndex < m_Pending.Count; pendingIndex++)
            {
                if (m_Pending[pendingIndex].Item == line.Item)
                {
                    m_Pending[pendingIndex] = new LevelRewardLine(line.Item, m_Pending[pendingIndex].Count + line.Count);
                    return;
                }
            }

            m_Pending.Add(line);
        }
    }
}
