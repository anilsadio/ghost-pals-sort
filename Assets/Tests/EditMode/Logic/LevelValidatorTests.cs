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
        public void Validate_FewerTargetsThanColors_ReportsNotEnoughTargets()
        {
            ValidationReport report = Validate("T4:RRRR|R3:BBB|R1:B");

            Assert.That(Has(report, ValidationIssueKind.NotEnoughTargets, -1), Is.True);
        }

        [Test]
        public void Validate_TargetCapacityDiffersFromLevel_ReportsTargetCapacityMismatch()
        {
            ValidationReport report = Validate("cap=4 T5:RRRR|T4:");

            Assert.That(Has(report, ValidationIssueKind.TargetCapacityMismatch, 0), Is.True);
        }

        [Test]
        public void Validate_TargetCapacityBelowMinimum_ReportsTargetCapacityOutOfRange()
        {
            ValidationReport report = Validate("T3:RRR");

            Assert.That(Has(report, ValidationIssueKind.TargetCapacityOutOfRange, 0), Is.True);
        }

        [Test]
        public void Validate_TargetCapacityAboveMaximum_ReportsTargetCapacityOutOfRange()
        {
            ValidationReport report = Validate("T11:RRRRRRRRRRR");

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
            ValidationReport report = Validate("T4:RRRR|G5:queue=");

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
