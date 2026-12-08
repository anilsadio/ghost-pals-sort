using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Validation
{
    // Exact cover of color totals by target capacities: each color takes a set of targets whose capacities add up to
    // its total, and no target serves two colors. Backtracking, largest totals first, targets sorted largest first.
    // When no full cover exists it keeps the assignment that places the most colors, so the rest can be reported.
    // Editor and tests only (a few colors and a few dozen tubes).
    internal sealed class ColorPlacement
    {
        private readonly int[] m_Totals;
        private readonly int[] m_ColorOrder;
        private readonly int[] m_Capacities;
        private readonly bool[] m_Used;
        private readonly bool[] m_Placed;
        private readonly bool[] m_BestPlaced;
        private int m_BestCount = -1;

        private ColorPlacement(IReadOnlyList<PalColor> colors, int[] colorTotals, IReadOnlyList<int> capacities)
        {
            m_Totals = new int[colors.Count];
            m_ColorOrder = new int[colors.Count];
            for (int index = 0; index < colors.Count; index++)
            {
                m_Totals[index] = colorTotals[(int)colors[index]];
                m_ColorOrder[index] = index;
            }

            Array.Sort(m_ColorOrder, (left, right) => m_Totals[right].CompareTo(m_Totals[left]));

            m_Capacities = new int[capacities.Count];
            for (int index = 0; index < capacities.Count; index++)
            {
                m_Capacities[index] = capacities[index];
            }

            Array.Sort(m_Capacities, (left, right) => right.CompareTo(left));
            m_Used = new bool[m_Capacities.Length];
            m_Placed = new bool[colors.Count];
            m_BestPlaced = new bool[colors.Count];
        }

        // Returns, per color (same order as colors), whether it got a set of targets.
        public static bool[] Place(IReadOnlyList<PalColor> colors, int[] colorTotals, IReadOnlyList<int> capacities)
        {
            if (colors == null)
            {
                throw new ArgumentNullException(nameof(colors));
            }

            if (colorTotals == null)
            {
                throw new ArgumentNullException(nameof(colorTotals));
            }

            if (capacities == null)
            {
                throw new ArgumentNullException(nameof(capacities));
            }

            var placement = new ColorPlacement(colors, colorTotals, capacities);
            placement.SearchColor(0, 0);
            return placement.m_BestPlaced;
        }

        // True once every color is placed (search can stop).
        private bool SearchColor(int orderIndex, int placedCount)
        {
            int remaining = m_ColorOrder.Length - orderIndex;
            if (placedCount + remaining <= m_BestCount)
            {
                return false;
            }

            if (remaining == 0)
            {
                m_BestCount = placedCount;
                Array.Copy(m_Placed, m_BestPlaced, m_Placed.Length);
                return placedCount == m_ColorOrder.Length;
            }

            int color = m_ColorOrder[orderIndex];
            m_Placed[color] = true;
            if (SearchSubset(orderIndex, placedCount, m_Totals[color], 0))
            {
                return true;
            }

            m_Placed[color] = false;
            return SearchColor(orderIndex + 1, placedCount);
        }

        // Picks unused targets from start on whose capacities add up to left, then moves to the next color.
        private bool SearchSubset(int orderIndex, int placedCount, int left, int start)
        {
            if (left == 0)
            {
                return SearchColor(orderIndex + 1, placedCount + 1);
            }

            for (int target = start; target < m_Capacities.Length; target++)
            {
                if (m_Used[target] || m_Capacities[target] > left || IsRepeatedChoice(target, start))
                {
                    continue;
                }

                m_Used[target] = true;
                bool done = SearchSubset(orderIndex, placedCount, left - m_Capacities[target], target + 1);
                m_Used[target] = false;
                if (done)
                {
                    return true;
                }
            }

            return false;
        }

        // Equal capacities are interchangeable: at one choice point, try only the first free one of each size.
        private bool IsRepeatedChoice(int target, int start)
        {
            return target > start && !m_Used[target - 1] && m_Capacities[target - 1] == m_Capacities[target];
        }
    }
}
