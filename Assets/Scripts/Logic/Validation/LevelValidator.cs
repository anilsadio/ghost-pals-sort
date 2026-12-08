using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Validation
{
    public static class LevelValidator
    {
        public const int k_MinTargetCapacity = 4;
        public const int k_MaxTargetCapacity = 10;
        public const int k_MinReserveCapacity = 1;
        public const int k_MaxReserveCapacity = 3;
        public const int k_MinGiverSlots = 1;
        public const int k_MaxGiverSlots = 4;

        public static ValidationReport Validate(LevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            var report = new ValidationReport();
            var colorTotals = new int[PalColors.k_TableSize];
            int targetCount = 0;

            for (int tubeIndex = 0; tubeIndex < level.Tubes.Count; tubeIndex++)
            {
                TubeData tube = level.Tubes[tubeIndex];
                CountPals(report, tubeIndex, tube.Contents, colorTotals);
                CountPals(report, tubeIndex, tube.GiverQueue, colorTotals);
                CheckTube(report, level, tube, tubeIndex);
                if (tube.Kind == TubeKind.Target)
                {
                    targetCount++;
                }
            }

            CheckColors(report, level, colorTotals, targetCount);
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
                    CheckTarget(report, level, tube, tubeIndex);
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

        private static void CheckTarget(ValidationReport report, LevelData level, TubeData tube, int tubeIndex)
        {
            if (tube.Capacity != level.TargetCapacity)
            {
                report.Add(ValidationIssueKind.TargetCapacityMismatch, tubeIndex, $"Target tube {tubeIndex} capacity {tube.Capacity} differs from level target capacity {level.TargetCapacity}");
            }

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

        private static void CheckColors(ValidationReport report, LevelData level, int[] colorTotals, int targetCount)
        {
            int colorCount = 0;
            for (int index = 0; index < PalColors.Playable.Count; index++)
            {
                int color = (int)PalColors.Playable[index];
                if (colorTotals[color] == 0)
                {
                    continue;
                }

                colorCount++;
                if (colorTotals[color] != level.TargetCapacity)
                {
                    report.Add(ValidationIssueKind.ColorTotalMismatch, TubeIds.k_NoTube, $"Color {(PalColor)color} has {colorTotals[color]} Pals, expected {level.TargetCapacity}");
                }
            }

            if (targetCount < colorCount)
            {
                report.Add(ValidationIssueKind.NotEnoughTargets, TubeIds.k_NoTube, $"Level has {targetCount} target tubes for {colorCount} colors");
            }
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
