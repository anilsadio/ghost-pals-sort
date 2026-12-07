using System;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class LevelDataFactoryTests
    {
        private const float k_Spacing = 1.5f;

        [Test]
        public void Parse_TwoTargetTubes_ReturnsTwoTubes()
        {
            // Arrange / Act
            LevelData level = LevelDataFactory.Parse("T4:RG|T4:");

            // Assert
            Assert.That(level.Tubes.Count, Is.EqualTo(2));
        }

        [Test]
        public void Parse_TargetKind_IsTarget()
        {
            LevelData level = LevelDataFactory.Parse("T4:R");

            Assert.That(level.Tubes[0].Kind, Is.EqualTo(TubeKind.Target));
        }

        [Test]
        public void Parse_ReserveKind_IsReserve()
        {
            LevelData level = LevelDataFactory.Parse("cap=4 R2:R");

            Assert.That(level.Tubes[0].Kind, Is.EqualTo(TubeKind.Reserve));
        }

        [Test]
        public void Parse_Capacity_IsRead()
        {
            LevelData level = LevelDataFactory.Parse("T6:R");

            Assert.That(level.Tubes[0].Capacity, Is.EqualTo(6));
        }

        [Test]
        public void Parse_Contents_AreOrderedBottomToTop()
        {
            LevelData level = LevelDataFactory.Parse("T4:RGB");

            var colors = new[] { level.Tubes[0].Contents[0].Color, level.Tubes[0].Contents[1].Color, level.Tubes[0].Contents[2].Color };
            Assert.That(colors, Is.EqualTo(new[] { PalColor.Red, PalColor.Green, PalColor.Blue }));
        }

        [Test]
        public void Parse_AllColorLetters_MapToColors()
        {
            LevelData level = LevelDataFactory.Parse("T11:ROYGTBPKWLN");

            var expected = new[]
            {
                PalColor.Red, PalColor.Orange, PalColor.Yellow, PalColor.Green, PalColor.Teal,
                PalColor.Blue, PalColor.Purple, PalColor.Pink, PalColor.White, PalColor.Black, PalColor.Brown
            };
            var actual = new PalColor[11];
            for (int palIndex = 0; palIndex < 11; palIndex++)
            {
                actual[palIndex] = level.Tubes[0].Contents[palIndex].Color;
            }

            Assert.That(actual, Is.EqualTo(expected));
        }

        [Test]
        public void Parse_EmptyContents_YieldsEmptyTube()
        {
            LevelData level = LevelDataFactory.Parse("T4:");

            Assert.That(level.Tubes[0].Contents.Count, Is.EqualTo(0));
        }

        [Test]
        public void Parse_QuestionMarkPrefix_MarksMysteryPal()
        {
            LevelData level = LevelDataFactory.Parse("T4:R?G");

            Assert.That(level.Tubes[0].Contents[1].IsMystery, Is.True);
        }

        [Test]
        public void Parse_QuestionMarkPrefix_KeepsColor()
        {
            LevelData level = LevelDataFactory.Parse("T4:R?G");

            Assert.That(level.Tubes[0].Contents[1].Color, Is.EqualTo(PalColor.Green));
        }

        [Test]
        public void Parse_PalWithoutPrefix_IsNotMystery()
        {
            LevelData level = LevelDataFactory.Parse("T4:R?G");

            Assert.That(level.Tubes[0].Contents[0].IsMystery, Is.False);
        }

        [Test]
        public void Parse_BoundSuffix_SetsBoundColor()
        {
            LevelData level = LevelDataFactory.Parse("T4@R:RRGB");

            Assert.That(level.Tubes[0].BoundColor, Is.EqualTo(PalColor.Red));
        }

        [Test]
        public void Parse_NoBoundSuffix_BoundColorIsNone()
        {
            LevelData level = LevelDataFactory.Parse("T4:RRGB");

            Assert.That(level.Tubes[0].BoundColor, Is.EqualTo(PalColor.None));
        }

        [Test]
        public void Parse_CoverSuffix_SetsCoverColor()
        {
            LevelData level = LevelDataFactory.Parse("T4C(B):RRGG");

            Assert.That(level.Tubes[0].CoverColor, Is.EqualTo(PalColor.Blue));
        }

        [Test]
        public void Parse_CoverSuffix_LeavesBoundColorNone()
        {
            LevelData level = LevelDataFactory.Parse("T4C(B):RRGG");

            Assert.That(level.Tubes[0].BoundColor, Is.EqualTo(PalColor.None));
        }

        [Test]
        public void Parse_BoundAndCoverCombined_SetsBoth()
        {
            LevelData level = LevelDataFactory.Parse("T4@RC(B):RRGG");

            Assert.That((level.Tubes[0].BoundColor, level.Tubes[0].CoverColor), Is.EqualTo((PalColor.Red, PalColor.Blue)));
        }

        [Test]
        public void Parse_Giver_SetsKindAndVisibleSlots()
        {
            LevelData level = LevelDataFactory.Parse("cap=4 G2:queue=RGB?Y");

            Assert.That((level.Tubes[0].Kind, level.Tubes[0].GiverVisibleSlots), Is.EqualTo((TubeKind.Giver, 2)));
        }

        [Test]
        public void Parse_Giver_CapacityEqualsVisibleSlots()
        {
            LevelData level = LevelDataFactory.Parse("cap=4 G2:queue=RGB?Y");

            Assert.That(level.Tubes[0].Capacity, Is.EqualTo(2));
        }

        [Test]
        public void Parse_Giver_QueueIsOrderedFrontFirst()
        {
            LevelData level = LevelDataFactory.Parse("cap=4 G2:queue=RGB?Y");

            var colors = new PalColor[level.Tubes[0].GiverQueue.Count];
            for (int palIndex = 0; palIndex < colors.Length; palIndex++)
            {
                colors[palIndex] = level.Tubes[0].GiverQueue[palIndex].Color;
            }

            Assert.That(colors, Is.EqualTo(new[] { PalColor.Red, PalColor.Green, PalColor.Blue, PalColor.Yellow }));
        }

        [Test]
        public void Parse_Giver_QueueKeepsMysteryFlag()
        {
            LevelData level = LevelDataFactory.Parse("cap=4 G2:queue=RGB?Y");

            Assert.That(level.Tubes[0].GiverQueue[3].IsMystery, Is.True);
        }

        [Test]
        public void Parse_Giver_ContentsAreEmpty()
        {
            LevelData level = LevelDataFactory.Parse("cap=4 G2:queue=RGB?Y");

            Assert.That(level.Tubes[0].Contents.Count, Is.EqualTo(0));
        }

        [Test]
        public void Parse_NonGiverTube_HasEmptyGiverQueue()
        {
            LevelData level = LevelDataFactory.Parse("T4:R");

            Assert.That(level.Tubes[0].GiverQueue.Count, Is.EqualTo(0));
        }

        [Test]
        public void Parse_CapOption_SetsTargetCapacity()
        {
            LevelData level = LevelDataFactory.Parse("cap=5 T4:R|T4:G");

            Assert.That(level.TargetCapacity, Is.EqualTo(5));
        }

        [Test]
        public void Parse_NoCapOption_UsesMostCommonTargetCapacity()
        {
            LevelData level = LevelDataFactory.Parse("T3:R|T4:G|T4:B|R2:");

            Assert.That(level.TargetCapacity, Is.EqualTo(4));
        }

        [Test]
        public void Parse_ExtraOption_SetsExtraTubeSpot()
        {
            LevelData level = LevelDataFactory.Parse("extra=5,2 T4:R");

            Assert.That((level.ExtraTubeSpotX, level.ExtraTubeSpotY), Is.EqualTo((5f, 2f)));
        }

        [Test]
        public void Parse_NoExtraOption_PlacesSpotRightOfLastTube()
        {
            LevelData level = LevelDataFactory.Parse("T4:R|T4:G");

            Assert.That((level.ExtraTubeSpotX, level.ExtraTubeSpotY), Is.EqualTo((2 * k_Spacing, 0f)));
        }

        [Test]
        public void Parse_BothOptions_AreApplied()
        {
            LevelData level = LevelDataFactory.Parse("cap=4 extra=5,0 T4:R|T4:G");

            Assert.That((level.TargetCapacity, level.ExtraTubeSpotX), Is.EqualTo((4, 5f)));
        }

        [Test]
        public void Parse_ThreeTubes_AreSpacedAlongX()
        {
            LevelData level = LevelDataFactory.Parse("T4:R|T4:G|T4:B");

            Assert.That(
                new[] { level.Tubes[0].X, level.Tubes[1].X, level.Tubes[2].X },
                Is.EqualTo(new[] { 0f, k_Spacing, 2 * k_Spacing }));
        }

        [Test]
        public void Parse_Tubes_HaveZeroY()
        {
            LevelData level = LevelDataFactory.Parse("T4:R|T4:G");

            Assert.That(level.Tubes[1].Y, Is.EqualTo(0f));
        }

        [Test]
        public void Parse_ExampleLevel_ParsesAllFourTubes()
        {
            LevelData level = LevelDataFactory.Parse("T4:RRGB|T4:GGBR|T4:|R2:");

            Assert.That(level.Tubes.Count, Is.EqualTo(4));
        }

        [Test]
        public void Parse_UnknownColorLetter_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("T4:RX"));
        }

        [Test]
        public void Parse_MissingColon_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("T4RG"));
        }

        [Test]
        public void Parse_UnknownTubeKind_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("Z4:R"));
        }

        [Test]
        public void Parse_ContentsExceedCapacity_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("T2:RGB"));
        }

        [Test]
        public void Parse_EmptyString_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("  "));
        }

        [Test]
        public void Parse_NoTargetTubeAndNoCap_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("R2:R|G2:queue=RG"));
        }

        [Test]
        public void Parse_NoTargetTubeWithCap_Succeeds()
        {
            LevelData level = LevelDataFactory.Parse("cap=4 R2:R");

            Assert.That(level.TargetCapacity, Is.EqualTo(4));
        }

        [Test]
        public void Parse_BoundWithoutColor_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("T4@:R"));
        }

        [Test]
        public void Parse_MalformedCover_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("T4C(B:R"));
        }

        [Test]
        public void Parse_DanglingQuestionMark_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("T4:R?"));
        }

        [Test]
        public void Parse_MissingCapacity_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("T:R"));
        }

        [Test]
        public void Parse_ZeroCapacity_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("T0:"));
        }

        [Test]
        public void Parse_BadCapOption_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("cap=x T4:R"));
        }

        [Test]
        public void Parse_BadExtraOption_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("extra=1 T4:R"));
        }

        [Test]
        public void Parse_CoveredGiver_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("cap=4 G2C(B):queue=RG"));
        }

        [Test]
        public void Parse_BoundGiver_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelDataFactory.Parse("cap=4 G2@R:queue=RG"));
        }

        [Test]
        public void Parse_ErrorMessage_NamesTheOffendingTube()
        {
            var ex = Assert.Throws<FormatException>(() => LevelDataFactory.Parse("T4:RX"));

            Assert.That(ex.Message, Does.Contain("T4:RX"));
        }
    }
}
