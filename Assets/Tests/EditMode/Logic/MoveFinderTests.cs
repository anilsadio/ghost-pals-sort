using System;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class MoveFinderTests
    {
        [Test]
        public void HasAnyMove_NullBoard_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => MoveFinder.HasAnyMove(null));
        }

        [Test]
        public void HasAnyMove_EmptyTubeAndGroupElsewhere_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");

            Assert.That(MoveFinder.HasAnyMove(board), Is.True);
        }

        [Test]
        public void HasAnyMove_MatchingTopWithRoom_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:RGBR|T4:BR");

            Assert.That(MoveFinder.HasAnyMove(board), Is.True);
        }

        [Test]
        public void HasAnyMove_OnlyEmptyReserveHasRoom_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:RGBR|T4:GBRG|R2:");

            Assert.That(MoveFinder.HasAnyMove(board), Is.True);
        }

        [Test]
        public void HasAnyMove_AllTubesFullAndMixed_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RGBR|T4:GBRG");

            Assert.That(MoveFinder.HasAnyMove(board), Is.False);
        }

        [Test]
        public void HasAnyMove_MatchingTopButDestinationFull_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:BRGG|T4:RGGG");

            Assert.That(MoveFinder.HasAnyMove(board), Is.False);
        }

        [Test]
        public void HasAnyMove_SingleTubeWithGroup_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RG");

            Assert.That(MoveFinder.HasAnyMove(board), Is.False);
        }

        [Test]
        public void HasAnyMove_OnlyEmptyTubes_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:|T4:");

            Assert.That(MoveFinder.HasAnyMove(board), Is.False);
        }

        [Test]
        public void HasAnyMove_AllTubesLocked_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RRRR|T4:");
            board.GetTube(0).MarkLocked();
            board.GetTube(1).MarkLocked();

            Assert.That(MoveFinder.HasAnyMove(board), Is.False);
        }

        [Test]
        public void HasAnyMove_OnlyDestinationLocked_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");
            board.GetTube(1).MarkLocked();

            Assert.That(MoveFinder.HasAnyMove(board), Is.False);
        }

        [Test]
        public void HasAnyMove_OnlyHiddenTops_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");
            TubeModel tube = board.GetTube(0);
            Pal top = tube.Pop();
            tube.Push(new Pal(top.PalId, top.Color, true));

            Assert.That(MoveFinder.HasAnyMove(board), Is.False);
        }

        [Test]
        public void HasAnyMove_EmptyTubeIsLastIndex_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:RGBR|T4:GBRG|T4:BRGB|T4:");

            Assert.That(MoveFinder.HasAnyMove(board), Is.True);
        }
    }
}
