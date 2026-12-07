using System;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class MoveRulesTests
    {
        // GetTopGroup (DSL contents are bottom to top)

        [Test]
        public void GetTopGroup_ReserveWithGroup_ReturnsGroup()
        {
            BoardModel board = TestBoards.Build("T4:R|R3:GBB");

            TopGroup group = MoveRules.GetTopGroup(board.GetTube(1));

            Assert.That((group.Color, group.Count), Is.EqualTo((PalColor.Blue, 2)));
        }

        [Test]
        public void GetTopGroup_ThreeSameColorOnTop_ReturnsCountThree()
        {
            BoardModel board = TestBoards.Build("T4:RGGG");

            Assert.That(MoveRules.GetTopGroup(board.GetTube(0)).Count, Is.EqualTo(3));
        }

        [Test]
        public void GetTopGroup_ThreeSameColorOnTop_ReturnsThatColor()
        {
            BoardModel board = TestBoards.Build("T4:RGGG");

            Assert.That(MoveRules.GetTopGroup(board.GetTube(0)).Color, Is.EqualTo(PalColor.Green));
        }

        [Test]
        public void GetTopGroup_ValidTube_ReportsTubeId()
        {
            BoardModel board = TestBoards.Build("T4:R|T4:RG");

            Assert.That(MoveRules.GetTopGroup(board.GetTube(1)).TubeId, Is.EqualTo(1));
        }

        [Test]
        public void GetTopGroup_SingleDifferentTop_ReturnsCountOne()
        {
            BoardModel board = TestBoards.Build("T4:GGR");

            Assert.That(MoveRules.GetTopGroup(board.GetTube(0)).Count, Is.EqualTo(1));
        }

        [Test]
        public void GetTopGroup_WholeTubeSameColor_ReturnsFullCount()
        {
            BoardModel board = TestBoards.Build("T4:GGGG");

            Assert.That(MoveRules.GetTopGroup(board.GetTube(0)).Count, Is.EqualTo(4));
        }

        [Test]
        public void GetTopGroup_HiddenPalOfSameColorBelow_StopsAtHiddenPal()
        {
            BoardModel board = TestBoards.Build("T4:R?GG");

            Assert.That(MoveRules.GetTopGroup(board.GetTube(0)).Count, Is.EqualTo(1));
        }

        [Test]
        public void GetTopGroup_HiddenPalOnTop_ReturnsNone()
        {
            BoardModel board = TestBoards.Build("T4:RG");
            TubeModel tube = board.GetTube(0);
            Pal top = tube.Pop();
            tube.Push(new Pal(top.PalId, top.Color, true));

            Assert.That(MoveRules.GetTopGroup(tube).IsValid, Is.False);
        }

        [Test]
        public void GetTopGroup_EmptyTube_ReturnsNone()
        {
            BoardModel board = TestBoards.Build("T4:");

            Assert.That(MoveRules.GetTopGroup(board.GetTube(0)).IsValid, Is.False);
        }

        [Test]
        public void GetTopGroup_LockedTube_ReturnsNone()
        {
            BoardModel board = TestBoards.Build("T4:GGGG");
            board.GetTube(0).MarkLocked();

            Assert.That(MoveRules.GetTopGroup(board.GetTube(0)).IsValid, Is.False);
        }

        [Test]
        public void GetTopGroup_NoneValue_HasZeroCount()
        {
            Assert.That(TopGroup.None.Count, Is.EqualTo(0));
        }

        [Test]
        public void GetTopGroup_NullTube_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => MoveRules.GetTopGroup(null));
        }

        // IsValidTarget

        [Test]
        public void IsValidTarget_EmptyTarget_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Green), Is.True);
        }

        [Test]
        public void IsValidTarget_EmptyReserve_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:RG|R2:");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Green), Is.True);
        }

        [Test]
        public void IsValidTarget_MatchingTopWithRoom_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:BG");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Green), Is.True);
        }

        [Test]
        public void IsValidTarget_MatchingTopWithoutRoom_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:GGGG");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Green), Is.False);
        }

        [Test]
        public void IsValidTarget_ColorMismatch_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:BR");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Green), Is.False);
        }

        [Test]
        public void IsValidTarget_LockedEmptyDestination_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");
            board.GetTube(1).MarkLocked();

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Green), Is.False);
        }

        [Test]
        public void IsValidTarget_LockedMatchingDestination_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:BG");
            board.GetTube(1).MarkLocked();

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Green), Is.False);
        }

        [Test]
        public void IsValidTarget_SameTube_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(0), PalColor.Green), Is.False);
        }

        [Test]
        public void IsValidTarget_NullSource_ThrowsArgumentNull()
        {
            BoardModel board = TestBoards.Build("T4:RG");

            Assert.Throws<ArgumentNullException>(() => MoveRules.IsValidTarget(null, board.GetTube(0), PalColor.Green));
        }

        [Test]
        public void IsValidTarget_NullDestination_ThrowsArgumentNull()
        {
            BoardModel board = TestBoards.Build("T4:RG");

            Assert.Throws<ArgumentNullException>(() => MoveRules.IsValidTarget(board.GetTube(0), null, PalColor.Green));
        }

        // MoveCount

        [Test]
        public void MoveCount_GroupLargerThanFreeSlots_ReturnsFreeSlots()
        {
            BoardModel board = TestBoards.Build("T4:BB");

            Assert.That(MoveRules.MoveCount(3, board.GetTube(0)), Is.EqualTo(2));
        }

        [Test]
        public void MoveCount_GroupSmallerThanFreeSlots_ReturnsGroupSize()
        {
            BoardModel board = TestBoards.Build("T4:B");

            Assert.That(MoveRules.MoveCount(2, board.GetTube(0)), Is.EqualTo(2));
        }

        [Test]
        public void MoveCount_GroupEqualToFreeSlots_ReturnsGroupSize()
        {
            BoardModel board = TestBoards.Build("T4:BB");

            Assert.That(MoveRules.MoveCount(2, board.GetTube(0)), Is.EqualTo(2));
        }

        [Test]
        public void MoveCount_FullDestination_ReturnsZero()
        {
            BoardModel board = TestBoards.Build("T4:BBBB");

            Assert.That(MoveRules.MoveCount(2, board.GetTube(0)), Is.EqualTo(0));
        }

        [Test]
        public void MoveCount_NullDestination_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => MoveRules.MoveCount(1, null));
        }

        // CanLock

        [Test]
        public void CanLock_FullSingleColorTarget_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4:RRRR");

            Assert.That(MoveRules.CanLock(board.GetTube(0), board), Is.True);
        }

        [Test]
        public void CanLock_FullSingleColorReserve_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("cap=4 R2:RR");

            Assert.That(MoveRules.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_BelowCapacity_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RRR");

            Assert.That(MoveRules.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_MixedFullTube_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RRRG");

            Assert.That(MoveRules.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_AlreadyLocked_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RRRR");
            board.GetTube(0).MarkLocked();

            Assert.That(MoveRules.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_ColorTubeExistsForThatColor_NormalTubeCannotLock()
        {
            BoardModel board = TestBoards.Build("T4:RRRR|T4@R:");

            Assert.That(MoveRules.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_ColorTubeFullOfBoundColor_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4@R:RRRR");

            Assert.That(MoveRules.CanLock(board.GetTube(0), board), Is.True);
        }

        [Test]
        public void CanLock_ColorTubeFullOfOtherColor_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4@R:GGGG");

            Assert.That(MoveRules.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_Giver_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("cap=4 G2:queue=RR");

            Assert.That(MoveRules.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void CanLock_NullTube_ThrowsArgumentNull()
        {
            BoardModel board = TestBoards.Build("T4:R");

            Assert.Throws<ArgumentNullException>(() => MoveRules.CanLock(null, board));
        }
    }
}
