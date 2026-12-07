using System;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules.Tube;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class LevelBuilderTests
    {
        [Test]
        public void Build_NullLevel_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => LevelBuilder.Build(null));
        }

        [Test]
        public void Build_ThreeTubes_CreatesThreeTubes()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:B|T4:");

            Assert.That(board.TubeCount, Is.EqualTo(3));
        }

        [Test]
        public void Build_TargetCapacityAndExtraSpot_AreCarriedOver()
        {
            BoardModel board = TestBoards.Build("cap=5 extra=7,2 T4:R");

            Assert.That((board.TargetCapacity, board.ExtraTubeSpotX, board.ExtraTubeSpotY), Is.EqualTo((5, 7f, 2f)));
        }

        [Test]
        public void Build_Contents_KeepBottomToTopOrder()
        {
            BoardModel board = TestBoards.Build("T4:RGB");

            TubeModel tube = board.GetTube(0);
            Assert.That(
                new[] { tube.PeekAt(0).Color, tube.PeekAt(1).Color, tube.PeekAt(2).Color },
                Is.EqualTo(new[] { PalColor.Red, PalColor.Green, PalColor.Blue }));
        }

        [Test]
        public void Build_NonGiverTubes_AssignUniqueSequentialPalIds()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:BR|T4:");

            var ids = new[]
            {
                board.GetTube(0).PeekAt(0).PalId, board.GetTube(0).PeekAt(1).PalId,
                board.GetTube(1).PeekAt(0).PalId, board.GetTube(1).PeekAt(1).PalId
            };
            Assert.That(ids, Is.EqualTo(new[] { 0, 1, 2, 3 }));
        }

        [Test]
        public void Build_GiverQueue_ContinuesPalIdsAfterContents()
        {
            BoardModel board = TestBoards.Build("T4:RG|G2:queue=BRY");

            TubeModel giver = board.GetTube(1);
            Assert.That(
                new[] { giver.QueueAt(0).PalId, giver.QueueAt(1).PalId, giver.QueueAt(2).PalId },
                Is.EqualTo(new[] { 2, 3, 4 }));
        }

        [Test]
        public void Build_MysteryPalBelowTop_IsHidden()
        {
            BoardModel board = TestBoards.Build("T4:?RG");

            Assert.That(board.GetTube(0).PeekAt(0).IsHidden, Is.True);
        }

        [Test]
        public void Build_PlainPal_IsNotHidden()
        {
            BoardModel board = TestBoards.Build("T4:?RG");

            Assert.That(board.GetTube(0).PeekAt(1).IsHidden, Is.False);
        }

        [Test]
        public void Build_HiddenPalOnTopOfOpenTube_IsRevealed()
        {
            BoardModel board = TestBoards.Build("T4:R?G");

            Assert.That(board.GetTube(0).Top.IsHidden, Is.False);
        }

        [Test]
        public void Build_HiddenPalOnTopOfOpenTube_KeepsItsColor()
        {
            BoardModel board = TestBoards.Build("T4:R?G");

            Assert.That(board.GetTube(0).Top.Color, Is.EqualTo(PalColor.Green));
        }

        [Test]
        public void Build_HiddenPalOnTopOfCoveredTube_StaysHidden()
        {
            BoardModel board = TestBoards.Build("T4C(B):R?G");

            Assert.That(board.GetTube(0).Top.IsHidden, Is.True);
        }

        [Test]
        public void Build_HiddenPalBelowRevealedTop_StaysHidden()
        {
            BoardModel board = TestBoards.Build("T4:?R?G");

            Assert.That(board.GetTube(0).PeekAt(0).IsHidden, Is.True);
        }

        [Test]
        public void Build_GiverWithMoreQueueThanSlots_FillsVisibleSlots()
        {
            BoardModel board = TestBoards.Build("cap=4 G2:queue=RGB?Y");

            Assert.That(board.GetTube(0).Count, Is.EqualTo(2));
        }

        [Test]
        public void Build_GiverWithMoreQueueThanSlots_KeepsRestInQueue()
        {
            BoardModel board = TestBoards.Build("cap=4 G2:queue=RGB?Y");

            Assert.That(board.GetTube(0).GiverRemaining, Is.EqualTo(2));
        }

        [Test]
        public void Build_GiverWithMoreQueueThanSlots_VisibleStartsWithFrontOfQueue()
        {
            BoardModel board = TestBoards.Build("cap=4 G2:queue=RGB?Y");

            TubeModel giver = board.GetTube(0);
            Assert.That((giver.PeekAt(0).Color, giver.PeekAt(1).Color), Is.EqualTo((PalColor.Red, PalColor.Green)));
        }

        [Test]
        public void Build_GiverWithShorterQueueThanSlots_FillsOnlyQueueLength()
        {
            BoardModel board = TestBoards.Build("cap=4 G3:queue=RG");

            Assert.That(board.GetTube(0).Count, Is.EqualTo(2));
        }

        [Test]
        public void Build_GiverWithShorterQueueThanSlots_LeavesNothingRemaining()
        {
            BoardModel board = TestBoards.Build("cap=4 G3:queue=RG");

            Assert.That(board.GetTube(0).GiverRemaining, Is.EqualTo(0));
        }

        [Test]
        public void Build_GiverVisibleSlots_AreExposedByTube()
        {
            BoardModel board = TestBoards.Build("cap=4 G3:queue=RG");

            Assert.That(board.GetTube(0).VisibleSlots, Is.EqualTo(3));
        }

        [Test]
        public void Build_RepeatedColors_CountDistinctColorsOnly()
        {
            BoardModel board = TestBoards.Build("T4:RRG|T4:BG|T4:");

            Assert.That(board.ColorCount, Is.EqualTo(3));
        }

        [Test]
        public void Build_ColorsOnlyInGiverQueue_AreCounted()
        {
            BoardModel board = TestBoards.Build("T4:R|G1:queue=YB");

            Assert.That(board.ColorCount, Is.EqualTo(3));
        }

        [Test]
        public void Build_ColorsInsideMysteryPals_AreCounted()
        {
            BoardModel board = TestBoards.Build("T4:?R?G");

            Assert.That(board.ColorCount, Is.EqualTo(2));
        }

        [Test]
        public void Build_BoardWithOnlyEmptyTubes_HasZeroColors()
        {
            BoardModel board = TestBoards.Build("T4:|T4:");

            Assert.That(board.ColorCount, Is.EqualTo(0));
        }

        [Test]
        public void Build_ExtraTube_FitsInReservedSlot()
        {
            BoardModel board = TestBoards.Build("T4:R|T4:G");
            var extra = new TubeModel(
                board.TubeCount, TubeKind.Target, board.TargetCapacity, 0f, 0f,
                PalColor.None, PalColor.None, 0, 0, TubeRuleComposer.ComposeExtraTube());

            Assert.DoesNotThrow(() => board.AddTube(extra));
        }

        [Test]
        public void Build_SecondExtraTube_ThrowsInvalidOperation()
        {
            BoardModel board = TestBoards.Build("T4:R|T4:G");
            board.AddTube(CreateExtra(board));

            Assert.Throws<InvalidOperationException>(() => board.AddTube(CreateExtra(board)));
        }

        [Test]
        public void Reader_HiddenPal_IsMaskedAsHiddenColor()
        {
            BoardModel board = TestBoards.Build("T4:?RG");

            Assert.That(TestBoards.Read(board).GetPal(0, 0).Color, Is.EqualTo(PalColor.Hidden));
        }

        [Test]
        public void Reader_HiddenPal_ReportsHiddenFlag()
        {
            BoardModel board = TestBoards.Build("T4:?RG");

            Assert.That(TestBoards.Read(board).GetPal(0, 0).IsHidden, Is.True);
        }

        [Test]
        public void Reader_VisiblePal_ShowsRealColor()
        {
            BoardModel board = TestBoards.Build("T4:?RG");

            Assert.That(TestBoards.Read(board).GetPal(0, 1).Color, Is.EqualTo(PalColor.Green));
        }

        [Test]
        public void Reader_CoveredTubeContents_AreMaskedAsHiddenColor()
        {
            BoardModel board = TestBoards.Build("T4C(B):RG");

            Assert.That(TestBoards.Read(board).GetPal(0, 1).Color, Is.EqualTo(PalColor.Hidden));
        }

        [Test]
        public void Reader_CoveredTubeContents_KeepPalId()
        {
            BoardModel board = TestBoards.Build("T4C(B):RG");

            Assert.That(TestBoards.Read(board).GetPal(0, 1).PalId, Is.EqualTo(1));
        }

        [Test]
        public void Reader_IsCovered_ReflectsCoverColor()
        {
            BoardModel board = TestBoards.Build("T4C(B):RG|T4:");

            Assert.That((board.GetTube(0).IsCovered, board.GetTube(1).IsCovered), Is.EqualTo((true, false)));
        }

        [Test]
        public void Reader_CoverAndBoundColors_AreReported()
        {
            BoardModel board = TestBoards.Build("T4@RC(B):RG");

            Assert.That((board.GetTube(0).BoundColor, board.GetTube(0).CoverColor), Is.EqualTo((PalColor.Red, PalColor.Blue)));
        }

        [Test]
        public void Reader_GetGiverRemaining_MatchesQueue()
        {
            BoardModel board = TestBoards.Build("cap=4 G2:queue=RGB?Y");

            Assert.That(board.GetTube(0).GiverRemaining, Is.EqualTo(2));
        }

        [Test]
        public void Reader_NewBoard_HasNoLockedOrClosedTubes()
        {
            BoardModel board = TestBoards.Build("T4:RRRR");

            Assert.That((board.GetTube(0).IsLocked, board.GetTube(0).IsClosed), Is.EqualTo((false, false)));
        }

        [Test]
        public void CreateExtraTube_Always_BuildsReserve()
        {
            BoardModel board = TestBoards.Build("T4:R|T4:G");

            Assert.That(LevelBuilder.CreateExtraTube(board).Kind, Is.EqualTo(TubeKind.Reserve));
        }

        [Test]
        public void CreateExtraTube_Always_UsesTargetCapacity()
        {
            BoardModel board = TestBoards.Build("cap=5 T4:R|T4:G");

            Assert.That(LevelBuilder.CreateExtraTube(board).Capacity, Is.EqualTo(5));
        }

        [Test]
        public void CreateExtraTube_Always_IsPlacedAtExtraSpot()
        {
            BoardModel board = TestBoards.Build("extra=7,2 T4:R|T4:G");

            TubeModel tube = LevelBuilder.CreateExtraTube(board);

            Assert.That((tube.X, tube.Y), Is.EqualTo((7f, 2f)));
        }

        [Test]
        public void CreateExtraTube_Always_TakesNextTubeId()
        {
            BoardModel board = TestBoards.Build("T4:R|T4:G");

            Assert.That(LevelBuilder.CreateExtraTube(board).Id, Is.EqualTo(2));
        }

        [Test]
        public void CreateExtraTube_Always_StartsEmpty()
        {
            BoardModel board = TestBoards.Build("T4:R|T4:G");

            Assert.That(LevelBuilder.CreateExtraTube(board).Count, Is.EqualTo(0));
        }

        [Test]
        public void CreateExtraTube_Always_NeverLocks()
        {
            BoardModel board = TestBoards.Build("T4:R|T4:G");

            Assert.That(LevelBuilder.CreateExtraTube(board).Lock, Is.SameAs(NeverLock.Instance));
        }

        [Test]
        public void CreateExtraTube_NullBoard_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => LevelBuilder.CreateExtraTube(null));
        }

        [Test]
        public void CreateExtraTube_Result_FitsInBoardsReservedSlot()
        {
            BoardModel board = TestBoards.Build("T4:R|T4:G");

            Assert.DoesNotThrow(() => board.AddTube(LevelBuilder.CreateExtraTube(board)));
        }

        private static TubeModel CreateExtra(BoardModel board)
        {
            return new TubeModel(
                board.TubeCount, TubeKind.Target, board.TargetCapacity, 0f, 0f,
                PalColor.None, PalColor.None, 0, 0, TubeRuleComposer.ComposeExtraTube());
        }
    }
}
