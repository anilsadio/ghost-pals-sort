using System;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Editor.LevelEditor
{
    // How many Pals of each color a level holds (a mystery Pal counts as its true color). Reused between repaints.
    public sealed class LevelTally
    {
        private readonly int[] m_Counts = new int[PalColors.k_TableSize];

        public void Clear()
        {
            Array.Clear(m_Counts, 0, m_Counts.Length);
        }

        // Colors that are not playable (None, Hidden) are not counted.
        public void Add(PalColor color)
        {
            if (PalColors.IsPlayable(color))
            {
                m_Counts[(int)color]++;
            }
        }

        public int CountOf(PalColor color)
        {
            return m_Counts[(int)color];
        }

        // How many Pals a used color should have: a full tube's worth. An unused color needs none.
        public int Needed(PalColor color, int targetCapacity)
        {
            return CountOf(color) > 0 ? targetCapacity : 0;
        }
    }
}
