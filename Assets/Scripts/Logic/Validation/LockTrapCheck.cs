using System.Collections.Generic;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Validation
{
    // Warns about a lock the runtime rule allows but that leaves the level unwinnable. The lock rule looks at one color
    // only: a full tube of color c locks when the rest of c fits other targets that accept it. That lock can still take a
    // target another color needs (10 yellows + 6 blues over 4/6/10: yellow locking the 4-tube leaves the 6-tube to both).
    // Only first locks are checked (one target given to the color); deeper lock chains are not explored, which keeps this
    // a handful of exact covers per level. Editor and tests only.
    internal static class LockTrapCheck
    {
        public static void Warn(
            ValidationReport report,
            List<PalColor> colors,
            int[] colorTotals,
            List<int> capacities,
            List<int> tubeIndices)
        {
            for (int colorIndex = 0; colorIndex < colors.Count; colorIndex++)
            {
                PalColor color = colors[colorIndex];
                int total = colorTotals[(int)color];
                var trapByCapacity = new Dictionary<int, bool>();
                for (int target = 0; target < capacities.Count; target++)
                {
                    int capacity = capacities[target];
                    if (capacity >= total)
                    {
                        continue;
                    }

                    if (!trapByCapacity.TryGetValue(capacity, out bool trap))
                    {
                        trap = IsTrap(colors, colorTotals, capacities, color, target);
                        trapByCapacity[capacity] = trap;
                    }

                    if (trap)
                    {
                        report.AddWarning(ValidationIssueKind.LockTrap, tubeIndices[target],
                            $"Filling tube {tubeIndices[target]} with {color} locks it, but then the other colors can no longer all be placed (trap)");
                    }
                }
            }
        }

        // The target may lock for the color (its rest is a subset sum of the other targets), yet no exact cover of all
        // colors exists once the target belongs to it.
        private static bool IsTrap(List<PalColor> colors, int[] colorTotals, List<int> capacities, PalColor color, int target)
        {
            int rest = colorTotals[(int)color] - capacities[target];
            var others = new List<int>(capacities);
            others.RemoveAt(target);
            if (!IsSubsetSum(others, rest))
            {
                return false;
            }

            var totals = (int[])colorTotals.Clone();
            totals[(int)color] = rest;
            bool[] placed = ColorPlacement.Place(colors, totals, others);
            for (int index = 0; index < placed.Length; index++)
            {
                if (!placed[index])
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsSubsetSum(List<int> capacities, int sum)
        {
            var reachable = new bool[sum + 1];
            reachable[0] = true;
            for (int index = 0; index < capacities.Count; index++)
            {
                int capacity = capacities[index];
                for (int value = sum; value >= capacity; value--)
                {
                    reachable[value] |= reachable[value - capacity];
                }
            }

            return reachable[sum];
        }
    }
}
