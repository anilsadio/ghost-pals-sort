using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Services;
using UnityEngine;

namespace GhostPalsSort.Config
{
    // Boosters paid for winning a roster level. Level numbers are 1-based roster numbers; exact match, no fallback.
    [CreateAssetMenu(menuName = "GhostPalsSort/LevelRewardConfig", fileName = "LevelRewardConfig")]
    public sealed class LevelRewardConfig : ScriptableObject, ILevelRewardTable
    {
        [Serializable]
        public sealed class Line
        {
            [SerializeField] private InventoryItemType m_Item;
            [SerializeField, Min(0)] private int m_Count = 1;

            public InventoryItemType Item => m_Item;
            public int Count => m_Count;
        }

        [Serializable]
        public sealed class Row
        {
            [SerializeField, Min(1)] private int m_LevelNumber = 1;
            [SerializeField] private Line[] m_Lines = Array.Empty<Line>();

            public int LevelNumber => m_LevelNumber;
            public Line[] Lines => m_Lines;
        }

        [SerializeField] private List<Row> m_Rows = new List<Row>();

        private Dictionary<int, LevelRewardLine[]> m_Converted;

        public bool TryGet(int rosterSlot, out IReadOnlyList<LevelRewardLine> lines)
        {
            Dictionary<int, LevelRewardLine[]> converted = Converted();
            if (converted.TryGetValue(rosterSlot + 1, out LevelRewardLine[] found))
            {
                lines = found;
                return true;
            }

            lines = null;
            return false;
        }

        private Dictionary<int, LevelRewardLine[]> Converted()
        {
            if (m_Converted != null)
            {
                return m_Converted;
            }

            m_Converted = new Dictionary<int, LevelRewardLine[]>();
            for (int rowIndex = 0; rowIndex < m_Rows.Count; rowIndex++)
            {
                Row row = m_Rows[rowIndex];
                if (row == null || m_Converted.ContainsKey(row.LevelNumber))
                {
                    continue;
                }

                var lines = new LevelRewardLine[row.Lines.Length];
                for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
                {
                    lines[lineIndex] = new LevelRewardLine(row.Lines[lineIndex].Item, row.Lines[lineIndex].Count);
                }

                m_Converted.Add(row.LevelNumber, lines);
            }

            return m_Converted;
        }

        private void OnValidate()
        {
            m_Converted = null;
            for (int rowIndex = 0; rowIndex < m_Rows.Count; rowIndex++)
            {
                for (int otherIndex = rowIndex + 1; otherIndex < m_Rows.Count; otherIndex++)
                {
                    if (m_Rows[rowIndex] != null && m_Rows[otherIndex] != null
                        && m_Rows[rowIndex].LevelNumber == m_Rows[otherIndex].LevelNumber)
                    {
                        Debug.LogWarning($"LevelRewardConfig: level {m_Rows[rowIndex].LevelNumber} is listed twice.", this);
                    }
                }
            }
        }
    }
}
