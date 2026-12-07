using System;
using GhostPalsSort.Logic.Flow;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class LevelProgressionTests
    {
        [Test]
        public void Constructor_ZeroLevels_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelProgression(0, 0));
        }

        [Test]
        public void Constructor_NegativeLevelCount_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelProgression(-2, 0));
        }

        [Test]
        public void Constructor_ValidStart_SetsCurrent()
        {
            var progression = new LevelProgression(5, 3);

            Assert.That(progression.Current, Is.EqualTo(3));
        }

        [Test]
        public void Constructor_LevelCount_IsExposed()
        {
            var progression = new LevelProgression(5, 0);

            Assert.That(progression.Count, Is.EqualTo(5));
        }

        [Test]
        public void Constructor_NegativeStart_ClampsToZero()
        {
            var progression = new LevelProgression(5, -4);

            Assert.That(progression.Current, Is.EqualTo(0));
        }

        [Test]
        public void Constructor_StartPastEnd_ClampsToLastLevel()
        {
            var progression = new LevelProgression(5, 99);

            Assert.That(progression.Current, Is.EqualTo(4));
        }

        [Test]
        public void Advance_MidList_MovesToNextLevel()
        {
            var progression = new LevelProgression(5, 1);

            progression.Advance();

            Assert.That(progression.Current, Is.EqualTo(2));
        }

        [Test]
        public void Advance_AtLastLevel_WrapsToFirst()
        {
            var progression = new LevelProgression(5, 4);

            progression.Advance();

            Assert.That(progression.Current, Is.EqualTo(0));
        }

        [Test]
        public void Advance_SingleLevelList_StaysAtZero()
        {
            var progression = new LevelProgression(1, 0);

            progression.Advance();

            Assert.That(progression.Current, Is.EqualTo(0));
        }

        [Test]
        public void Set_ValidIndex_SetsCurrent()
        {
            var progression = new LevelProgression(5, 0);

            progression.Set(2);

            Assert.That(progression.Current, Is.EqualTo(2));
        }

        [Test]
        public void Set_NegativeIndex_ClampsToZero()
        {
            var progression = new LevelProgression(5, 3);

            progression.Set(-1);

            Assert.That(progression.Current, Is.EqualTo(0));
        }

        [Test]
        public void Set_IndexPastEnd_ClampsToLastLevel()
        {
            var progression = new LevelProgression(5, 0);

            progression.Set(5);

            Assert.That(progression.Current, Is.EqualTo(4));
        }

        [Test]
        public void Next_MiddleLevel_IsTheFollowingIndexAndDoesNotMove()
        {
            var progression = new LevelProgression(5, 2);

            Assert.That(progression.Next, Is.EqualTo(3));
            Assert.That(progression.Current, Is.EqualTo(2));
        }

        [Test]
        public void Next_LastLevel_WrapsToZero()
        {
            var progression = new LevelProgression(5, 4);

            Assert.That(progression.Next, Is.EqualTo(0));
        }
    }
}
