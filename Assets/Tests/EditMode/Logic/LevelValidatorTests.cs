using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Tests.Support;
using GhostPalsSort.Logic.Validation;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class LevelValidatorTests
    {
        private const string k_Valid = "T4:RRBB|T4:BBRR|T4:";

        private static ValidationReport Validate(string dsl)
        {
            return LevelValidator.Validate(LevelDataFactory.Parse(dsl));
        }

        private static bool Has(ValidationReport report, ValidationIssueKind kind, int tubeIndex)
        {
            for (int index = 0; index < report.Issues.Count; index++)
            {
                if (report.Issues[index].Kind == kind && report.Issues[index].TubeIndex == tubeIndex)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasWarning(ValidationReport report, ValidationIssueKind kind, int tubeIndex)
        {
            for (int index = 0; index < report.Warnings.Count; index++)
            {
                if (report.Warnings[index].Kind == kind && report.Warnings[index].TubeIndex == tubeIndex)
                {
                    return true;
                }
            }

            return false;
        }

        private static int Count(ValidationReport report, ValidationIssueKind kind)
        {
            int count = 0;
            for (int index = 0; index < report.Issues.Count; index++)
            {
                if (report.Issues[index].Kind == kind)
                {
                    count++;
                }
            }

            return count;
        }

        // Replaces one tube of the valid fixture.
        private static LevelData WithTube(int tubeIndex, Func<TubeData, TubeData> change)
        {
            LevelData level = LevelDataFactory.Parse(k_Valid);
            var tubes = new List<TubeData>(level.Tubes);
            tubes[tubeIndex] = change(tubes[tubeIndex]);
            return level with { Tubes = tubes };
        }

        [Test]
        public void Validate_ValidLevel_IsValid()
        {
            ValidationReport report = Validate(k_Valid);

            Assert.That(report.IsValid, Is.True);
        }

        [Test]
        public void Validate_NullLevel_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => LevelValidator.Validate(null));
        }

        [Test]
        public void Validate_ColorWithWrongPalCount_ReportsColorTotalMismatch()
        {
            ValidationReport report = Validate("T4:RRB|T4:BBB|T4:");

            Assert.That(Has(report, ValidationIssueKind.ColorTotalMismatch, -1), Is.True);
        }

        [Test]
        public void Validate_FewerTargetsThanColors_ReportsTheUnplacedColor()
        {
            ValidationReport report = Validate("T4:RRRR|R3:BBB|R1:B");

            Assert.That(Has(report, ValidationIssueKind.ColorTotalMismatch, -1), Is.True);
            Assert.That(Has(report, ValidationIssueKind.NotEnoughTargets, -1), Is.False);
        }

        [Test]
        public void Validate_TenOfAColorOverA4AndA6Target_IsValid()
        {
            ValidationReport report = Validate("cap=4 T4:YYYY|T6:YYYYYY");

            Assert.That(report.IsValid, Is.True);
        }

        [Test]
        public void Validate_TenAndSixOverTargets4And6And6WithReserves_IsValid()
        {
            ValidationReport report = Validate("cap=4 T4:YYYY|T6:YYYYYY|T6:BBB|R3:BBB");

            Assert.That(report.IsValid, Is.True);
        }

        [Test]
        public void Validate_ColorFitsOnlyIfAnotherColorGivesWay_FindsTheCover()
        {
            // Greedy would give 6 to the 6-tube and leave 10 = 4 + 6 impossible; the cover puts 6 in the second 6-tube.
            ValidationReport report = Validate("cap=4 T6:BBBBBB|T4:YYYY|T6:YYYYYY|T5:GGGGG");

            Assert.That(report.IsValid, Is.True);
        }

        [Test]
        public void Validate_BoundColorSpreadOverItsTubeAndAFreeTarget_ReportsColorTotalMismatch()
        {
            ValidationReport report = Validate("cap=4 T4@R:RRRR|T4:RRRR");

            Assert.That(Has(report, ValidationIssueKind.ColorTotalMismatch, -1), Is.True);
        }

        [TestCase(63, false)]
        [TestCase(64, true)]
        public void Validate_ColorTotal_IsCappedAt63(int total, bool rejected)
        {
            ValidationReport report = Validate("T4:RRRR|G1:queue=" + new string('Y', total));

            Assert.That(Has(report, ValidationIssueKind.ColorTotalTooLarge, -1), Is.EqualTo(rejected));
        }

        [Test]
        public void Validate_YellowCanLockTheFourTubeOf4And6And10WithSixBlues_WarnsLockTrapButStaysValid()
        {
            ValidationReport report = Validate("cap=4 T4:YYY|T6:BBBBBY|T10:YYYYYYB|R2:");

            Assert.That((report.IsValid, HasWarning(report, ValidationIssueKind.LockTrap, 0)), Is.EqualTo((true, true)));
        }

        [Test]
        public void Validate_TenYellowsOver4And6Alone_DoesNotWarn()
        {
            ValidationReport report = Validate("cap=4 T4:YYYY|T6:YYYYYY");

            Assert.That(report.Warnings.Count, Is.EqualTo(0));
        }

        [Test]
        public void Validate_NoSplitColors_DoesNotWarn()
        {
            ValidationReport report = Validate("T4:RRBB|T4:BBRR|T4:|T4:GGGG");

            Assert.That(report.Warnings.Count, Is.EqualTo(0));
        }

        [Test]
        public void Validate_SeveralColorsLeftOver_ReportsEachOnce()
        {
            ValidationReport report = Validate("cap=4 T4:RRRR|R3:BBB|R3:GGG");

            Assert.That(Count(report, ValidationIssueKind.ColorTotalMismatch), Is.EqualTo(2));
        }

        [Test]
        public void Validate_MixedTargetCapacitiesWithMatchingColors_IsValid()
        {
            ValidationReport report = Validate("T4:RRRR|T6:BBBBBB|T6:GGGGGG");

            Assert.That(report.IsValid, Is.True);
        }

        [Test]
        public void Validate_ThreeSixColorsForTargets4And6And6_ReportsColorTotalMismatch()
        {
            ValidationReport report = Validate("cap=4 T4:|T6:BBBBBB|T6:GGGGGG|R3:RRR|R3:RRR");

            Assert.That(Has(report, ValidationIssueKind.ColorTotalMismatch, -1), Is.True);
        }

        [Test]
        public void Validate_BoundColorMatchesItsOwnTube_IsValid()
        {
            ValidationReport report = Validate("T6@R:RRRRRR|T6:BBBBBB");

            Assert.That(report.IsValid, Is.True);
        }

        [Test]
        public void Validate_BoundColorTotalDiffersFromItsTube_ReportsColorTotalMismatch()
        {
            ValidationReport report = Validate("T5@R:RRRR|T4:BBBB|T4:");

            Assert.That(Has(report, ValidationIssueKind.ColorTotalMismatch, -1), Is.True);
        }

        [Test]
        public void Validate_MoreTargetsThanColors_IsValid()
        {
            ValidationReport report = Validate("T4:RRRR|T6:|T4:");

            Assert.That(report.IsValid, Is.True);
        }

        [Test]
        public void Validate_TargetCapacity11_IsAccepted()
        {
            ValidationReport report = Validate("cap=4 T11:RRRRRRRRRRR");

            Assert.That(report.IsValid, Is.True);
        }

        [Test]
        public void Validate_TargetCapacity12_ReportsTargetCapacityOutOfRange()
        {
            ValidationReport report = Validate("cap=4 T12:RRRRRRRRRRRR");

            Assert.That(Has(report, ValidationIssueKind.TargetCapacityOutOfRange, 0), Is.True);
        }

        [TestCase(3, true)]
        [TestCase(4, false)]
        [TestCase(11, false)]
        [TestCase(12, true)]
        public void Validate_ExtraTubeCapacity_IsRangeChecked(int capacity, bool rejected)
        {
            ValidationReport report = Validate($"cap={capacity} T4:RRRR");

            Assert.That(Has(report, ValidationIssueKind.ExtraTubeCapacityOutOfRange, -1), Is.EqualTo(rejected));
        }

        [Test]
        public void Validate_TargetCapacityBelowMinimum_ReportsTargetCapacityOutOfRange()
        {
            ValidationReport report = Validate("cap=4 T3:RRR");

            Assert.That(Has(report, ValidationIssueKind.TargetCapacityOutOfRange, 0), Is.True);
        }

        [Test]
        public void Validate_TargetCapacityAboveMaximum_ReportsTargetCapacityOutOfRange()
        {
            ValidationReport report = Validate("cap=4 T12:RRRRRRRRRRRR");

            Assert.That(Has(report, ValidationIssueKind.TargetCapacityOutOfRange, 0), Is.True);
        }

        [Test]
        public void Validate_ReserveCapacityAboveMaximum_ReportsReserveCapacityOutOfRange()
        {
            ValidationReport report = Validate("T4:RRRR|R4:");

            Assert.That(Has(report, ValidationIssueKind.ReserveCapacityOutOfRange, 1), Is.True);
        }

        [Test]
        public void Validate_GiverSlotsAboveMaximum_ReportsGiverSlotsOutOfRange()
        {
            ValidationReport report = Validate("T4:RRRR|G7:queue=");

            Assert.That(Has(report, ValidationIssueKind.GiverSlotsOutOfRange, 1), Is.True);
        }

        [Test]
        public void Validate_GiverSlotsBelowMinimum_ReportsGiverSlotsOutOfRange()
        {
            LevelData level = WithTube(2, tube => new TubeData(TubeKind.Giver, 0, 0f, 0f) { GiverVisibleSlots = 0 });

            ValidationReport report = LevelValidator.Validate(level);

            Assert.That(Has(report, ValidationIssueKind.GiverSlotsOutOfRange, 2), Is.True);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void Validate_GiverSlotsWithinRange_DoesNotReportGiverSlotsOutOfRange(int slots)
        {
            ValidationReport report = Validate("T4:RRRR|G" + slots + ":queue=");

            Assert.That(Has(report, ValidationIssueKind.GiverSlotsOutOfRange, 1), Is.False);
            Assert.That(Has(report, ValidationIssueKind.GiverCapacityMismatch, 1), Is.False);
        }

        [Test]
        public void Validate_GiverCapacityDiffersFromSlots_ReportsGiverCapacityMismatch()
        {
            LevelData level = WithTube(2, tube => new TubeData(TubeKind.Giver, 3, 0f, 0f) { GiverVisibleSlots = 2 });

            ValidationReport report = LevelValidator.Validate(level);

            Assert.That(Has(report, ValidationIssueKind.GiverCapacityMismatch, 2), Is.True);
        }

        [Test]
        public void Validate_SameBoundColorTwiceWithOtherCapacity_ReportsDuplicateAndJudgesTheFirstTube()
        {
            ValidationReport report = Validate("cap=4 T4@R:RRRR|T6@R:|T4:BBBB");

            Assert.That(
                (Has(report, ValidationIssueKind.DuplicateBoundColor, 1), Has(report, ValidationIssueKind.ColorTotalMismatch, -1)),
                Is.EqualTo((true, false)));
        }

        [Test]
        public void Validate_SameBoundColorTwice_ReportsDuplicateBoundColor()
        {
            ValidationReport report = Validate("T4@R:RRRR|T4@R:");

            Assert.That(Has(report, ValidationIssueKind.DuplicateBoundColor, 1), Is.True);
        }

        [Test]
        public void Validate_BoundColorNotInLevel_ReportsBoundColorUnused()
        {
            ValidationReport report = Validate("T4@B:RRRR");

            Assert.That(Has(report, ValidationIssueKind.BoundColorUnused, 0), Is.True);
        }

        [Test]
        public void Validate_CoverColorNotInLevel_ReportsCoverColorMissing()
        {
            ValidationReport report = Validate("T4:RRRR|T4C(B):");

            Assert.That(Has(report, ValidationIssueKind.CoverColorMissing, 1), Is.True);
        }

        [Test]
        public void Validate_ContentsOverCapacity_ReportsContentsExceedCapacity()
        {
            var pals = new List<PalData>();
            for (int palIndex = 0; palIndex < 5; palIndex++)
            {
                pals.Add(new PalData(PalColor.Red, false));
            }

            LevelData level = WithTube(2, tube => tube with { Contents = pals });

            ValidationReport report = LevelValidator.Validate(level);

            Assert.That(Has(report, ValidationIssueKind.ContentsExceedCapacity, 2), Is.True);
        }

        [Test]
        public void Validate_PalWithNoneColor_ReportsInvalidPalColor()
        {
            var pals = new List<PalData> { new PalData(PalColor.None, false) };
            LevelData level = WithTube(2, tube => tube with { Contents = pals });

            ValidationReport report = LevelValidator.Validate(level);

            Assert.That(Has(report, ValidationIssueKind.InvalidPalColor, 2), Is.True);
        }

        [Test]
        public void Validate_PalWithHiddenColor_ReportsInvalidPalColor()
        {
            var pals = new List<PalData> { new PalData(PalColor.Hidden, false) };
            LevelData level = WithTube(2, tube => tube with { Contents = pals });

            ValidationReport report = LevelValidator.Validate(level);

            Assert.That(Has(report, ValidationIssueKind.InvalidPalColor, 2), Is.True);
        }

        [Test]
        public void Validate_NaNExtraTubeSpot_ReportsExtraTubeSpotMissing()
        {
            LevelData level = LevelDataFactory.Parse(k_Valid) with { ExtraTubeSpotX = float.NaN };

            ValidationReport report = LevelValidator.Validate(level);

            Assert.That(Has(report, ValidationIssueKind.ExtraTubeSpotMissing, -1), Is.True);
        }
    }
}
