using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Validation
{
    public static class LevelValidator
    {
        public const int k_MinTargetCapacity = 4;
        public const int k_MaxTargetCapacity = 11;
        public const int k_MinReserveCapacity = 1;
        public const int k_MaxReserveCapacity = 3;
        public const int k_MinGiverSlots = 1;
        public const int k_MaxGiverSlots = 6;

        // The lock check places a color's remaining Pals with a 64-bit subset sum (BoardModel.CanPlaceRest).
        public const int k_MaxColorTotal = BoardModel.k_MaxPlaceableRest;

        public static ValidationReport Validate(LevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            var report = new ValidationReport();
            var colorTotals = new int[PalColors.k_TableSize];

            for (int tubeIndex = 0; tubeIndex < level.Tubes.Count; tubeIndex++)
            {
                TubeData tube = level.Tubes[tubeIndex];
                CountPals(report, tubeIndex, tube.Contents, colorTotals);
                CountPals(report, tubeIndex, tube.GiverQueue, colorTotals);
                CheckTube(report, level, tube, tubeIndex);
            }

            CheckExtraTubeCapacity(report, level);
            CheckColors(report, level, colorTotals);
            CheckBoundAndCover(report, level, colorTotals);
            if (float.IsNaN(level.ExtraTubeSpotX) || float.IsNaN(level.ExtraTubeSpotY))
            {
                report.Add(ValidationIssueKind.ExtraTubeSpotMissing, TubeIds.k_NoTube, "Extra tube spot is not set");
            }

            return report;
        }

        private static void CountPals(ValidationReport report, int tubeIndex, IReadOnlyList<PalData> pals, int[] colorTotals)
        {
            if (pals == null)
            {
                return;
            }

            for (int index = 0; index < pals.Count; index++)
            {
                PalColor color = pals[index].Color;
                if (!PalColors.IsPlayable(color))
                {
                    report.Add(ValidationIssueKind.InvalidPalColor, tubeIndex, $"Tube {tubeIndex} has a Pal with color {color}");
                    continue;
                }

                colorTotals[(int)color]++;
            }
        }

        private static void CheckTube(ValidationReport report, LevelData level, TubeData tube, int tubeIndex)
        {
            int contentCount = tube.Contents == null ? 0 : tube.Contents.Count;
            if (contentCount > tube.Capacity)
            {
                report.Add(ValidationIssueKind.ContentsExceedCapacity, tubeIndex, $"Tube {tubeIndex} holds {contentCount} Pals but capacity is {tube.Capacity}");
            }

            switch (tube.Kind)
            {
                case TubeKind.Target:
                    CheckTarget(report, tube, tubeIndex);
                    break;
                case TubeKind.Reserve:
                    if (tube.Capacity < k_MinReserveCapacity || tube.Capacity > k_MaxReserveCapacity)
                    {
                        report.Add(ValidationIssueKind.ReserveCapacityOutOfRange, tubeIndex, $"Reserve tube {tubeIndex} capacity {tube.Capacity} is outside {k_MinReserveCapacity}-{k_MaxReserveCapacity}");
                    }

                    break;
                case TubeKind.Giver:
                    CheckGiver(report, tube, tubeIndex);
                    break;
            }
        }

        private static void CheckTarget(ValidationReport report, TubeData tube, int tubeIndex)
        {
            if (tube.Capacity < k_MinTargetCapacity || tube.Capacity > k_MaxTargetCapacity)
            {
                report.Add(ValidationIssueKind.TargetCapacityOutOfRange, tubeIndex, $"Target tube {tubeIndex} capacity {tube.Capacity} is outside {k_MinTargetCapacity}-{k_MaxTargetCapacity}");
            }
        }

        private static void CheckGiver(ValidationReport report, TubeData tube, int tubeIndex)
        {
            if (tube.GiverVisibleSlots < k_MinGiverSlots || tube.GiverVisibleSlots > k_MaxGiverSlots)
            {
                report.Add(ValidationIssueKind.GiverSlotsOutOfRange, tubeIndex, $"Giver tube {tubeIndex} has {tube.GiverVisibleSlots} visible slots, expected {k_MinGiverSlots} to {k_MaxGiverSlots}");
            }

            if (tube.Capacity != tube.GiverVisibleSlots)
            {
                report.Add(ValidationIssueKind.GiverCapacityMismatch, tubeIndex, $"Giver tube {tubeIndex} capacity {tube.Capacity} differs from visible slots {tube.GiverVisibleSlots} (a giver's capacity is its visible slots)");
            }
        }

        private static void CheckExtraTubeCapacity(ValidationReport report, LevelData level)
        {
            if (level.ExtraTubeCapacity < k_MinTargetCapacity || level.ExtraTubeCapacity > k_MaxTargetCapacity)
            {
                report.Add(ValidationIssueKind.ExtraTubeCapacityOutOfRange, TubeIds.k_NoTube, $"Extra tube capacity {level.ExtraTubeCapacity} is outside {k_MinTargetCapacity}-{k_MaxTargetCapacity}");
            }
        }

        // A bound color fills its own Color tube. Every other color fills a set of unbound targets whose capacities add
        // up to its total, no target shared between colors (a small exact cover, solved by ColorPlacement).
        private static void CheckColors(ValidationReport report, LevelData level, int[] colorTotals)
        {
            var boundTubeCapacity = new int[PalColors.k_TableSize];
            var freeCapacities = new List<int>();
            var freeTubeIndices = new List<int>();
            CollectTargets(level, freeCapacities, freeTubeIndices, boundTubeCapacity);

            var freeColors = new List<PalColor>();
            for (int index = 0; index < PalColors.Playable.Count; index++)
            {
                PalColor color = PalColors.Playable[index];
                int total = colorTotals[(int)color];
                if (total == 0)
                {
                    continue;
                }

                if (total > k_MaxColorTotal)
                {
                    report.Add(ValidationIssueKind.ColorTotalTooLarge, TubeIds.k_NoTube, $"Color {color} has {total} Pals, more than {k_MaxColorTotal}");
                }

                if (boundTubeCapacity[(int)color] > 0)
                {
                    CheckBoundTotal(report, color, total, boundTubeCapacity[(int)color]);
                }
                else
                {
                    freeColors.Add(color);
                }
            }

            bool[] placed = ColorPlacement.Place(freeColors, colorTotals, freeCapacities);
            bool allPlaced = true;
            for (int index = 0; index < freeColors.Count; index++)
            {
                if (!placed[index])
                {
                    allPlaced = false;
                    PalColor color = freeColors[index];
                    report.Add(ValidationIssueKind.ColorTotalMismatch, TubeIds.k_NoTube, $"Color {color} has {colorTotals[(int)color]} Pals, which no set of free target tubes adds up to ({DescribeFree(freeCapacities)})");
                }
            }

            if (allPlaced)
            {
                LockTrapCheck.Warn(report, freeColors, colorTotals, freeCapacities, freeTubeIndices);
            }
        }

        private static void CollectTargets(LevelData level, List<int> freeCapacities, List<int> freeTubeIndices, int[] boundTubeCapacity)
        {
            for (int tubeIndex = 0; tubeIndex < level.Tubes.Count; tubeIndex++)
            {
                TubeData tube = level.Tubes[tubeIndex];
                if (tube.Kind != TubeKind.Target)
                {
                    continue;
                }

                if (tube.BoundColor != PalColor.None)
                {
                    // A second Color tube of the same color is DuplicateBoundColor (CheckBound); the first one counts.
                    if (boundTubeCapacity[(int)tube.BoundColor] == 0)
                    {
                        boundTubeCapacity[(int)tube.BoundColor] = tube.Capacity;
                    }
                }
                else if (tube.Capacity > 0)
                {
                    freeCapacities.Add(tube.Capacity);
                    freeTubeIndices.Add(tubeIndex);
                }
            }
        }

        private static void CheckBoundTotal(ValidationReport report, PalColor color, int total, int tubeCapacity)
        {
            if (total != tubeCapacity)
            {
                report.Add(ValidationIssueKind.ColorTotalMismatch, TubeIds.k_NoTube, $"Color {color} has {total} Pals but its Color tube has capacity {tubeCapacity}");
            }
        }

        private static string DescribeFree(List<int> freeCapacities)
        {
            if (freeCapacities.Count == 0)
            {
                return "no free target tube";
            }

            var text = new System.Text.StringBuilder("free target capacities: ");
            for (int index = 0; index < freeCapacities.Count; index++)
            {
                text.Append(index > 0 ? ", " : string.Empty).Append(freeCapacities[index]);
            }

            return text.ToString();
        }

        private static void CheckBoundAndCover(ValidationReport report, LevelData level, int[] colorTotals)
        {
            var boundSeen = new bool[PalColors.k_TableSize];
            for (int tubeIndex = 0; tubeIndex < level.Tubes.Count; tubeIndex++)
            {
                TubeData tube = level.Tubes[tubeIndex];
                CheckBound(report, tube, tubeIndex, colorTotals, boundSeen);
                if (tube.CoverColor != PalColor.None && colorTotals[(int)tube.CoverColor] == 0)
                {
                    report.Add(ValidationIssueKind.CoverColorMissing, tubeIndex, $"Tube {tubeIndex} is covered by {tube.CoverColor}, which is not in the level");
                }
            }
        }

        private static void CheckBound(ValidationReport report, TubeData tube, int tubeIndex, int[] colorTotals, bool[] boundSeen)
        {
            if (tube.BoundColor == PalColor.None)
            {
                return;
            }

            int color = (int)tube.BoundColor;
            if (boundSeen[color])
            {
                report.Add(ValidationIssueKind.DuplicateBoundColor, tubeIndex, $"Bound color {tube.BoundColor} is used by more than one tube");
            }

            boundSeen[color] = true;
            if (colorTotals[color] == 0)
            {
                report.Add(ValidationIssueKind.BoundColorUnused, tubeIndex, $"Bound color {tube.BoundColor} is not in the level");
            }
        }
    }
}
