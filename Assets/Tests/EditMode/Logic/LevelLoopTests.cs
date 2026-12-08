using System;
using GhostPalsSort.Logic.Flow;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class LevelLoopTests
    {
        private const int k_Roster = 100;
        private const int k_LoopStart = 20;

        [TestCase(0, 0)]
        [TestCase(19, 19)]
        [TestCase(99, 99)]
        public void SlotOf_InsideTheRoster_IsTheRawIndex(int raw, int slot)
        {
            Assert.That(new LevelLoop(k_Roster, k_LoopStart).SlotOf(raw), Is.EqualTo(slot));
        }

        [Test]
        public void SlotOf_FirstLoopStep_IsTheLoopStart()
        {
            Assert.That(new LevelLoop(k_Roster, k_LoopStart).SlotOf(100), Is.EqualTo(20));
        }

        [Test]
        public void SlotOf_EndOfTheFirstLoop_IsTheLastSlot()
        {
            Assert.That(new LevelLoop(k_Roster, k_LoopStart).SlotOf(179), Is.EqualTo(99));
        }

        [Test]
        public void SlotOf_NextCycle_StartsAgainAtTheLoopStart()
        {
            Assert.That(new LevelLoop(k_Roster, k_LoopStart).SlotOf(180), Is.EqualTo(20));
            Assert.That(new LevelLoop(k_Roster, k_LoopStart).SlotOf(183), Is.EqualTo(23));
        }

        [Test]
        public void Constructor_LoopStartAtOrPastTheRoster_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelLoop(10, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelLoop(10, -1));
        }

        [Test]
        public void Constructor_EmptyRoster_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelLoop(0, 0));
        }
    }
}
