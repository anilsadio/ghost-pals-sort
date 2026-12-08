using GhostPalsSort.Logic.Flow;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class LevelProgressionTests
    {
        [Test]
        public void Constructor_SetsCurrent()
        {
            Assert.That(new LevelProgression(3).Current, Is.EqualTo(3));
        }

        [Test]
        public void Constructor_NegativeStart_ClampsToZero()
        {
            Assert.That(new LevelProgression(-4).Current, Is.EqualTo(0));
        }

        [Test]
        public void Constructor_LargeStart_IsKeptRaw()
        {
            Assert.That(new LevelProgression(250).Current, Is.EqualTo(250));
        }

        [Test]
        public void Advance_MovesToNextLevel()
        {
            var progression = new LevelProgression(1);

            progression.Advance();

            Assert.That(progression.Current, Is.EqualTo(2));
        }

        [Test]
        public void Advance_PastAnyRosterLength_NeverWraps()
        {
            var progression = new LevelProgression(99);

            progression.Advance();
            progression.Advance();

            Assert.That(progression.Current, Is.EqualTo(101));
        }

        [Test]
        public void Set_ValidIndex_SetsCurrent()
        {
            var progression = new LevelProgression(0);

            progression.Set(2);

            Assert.That(progression.Current, Is.EqualTo(2));
        }

        [Test]
        public void Set_NegativeIndex_ClampsToZero()
        {
            var progression = new LevelProgression(3);

            progression.Set(-1);

            Assert.That(progression.Current, Is.EqualTo(0));
        }

        [Test]
        public void Next_IsTheFollowingIndexAndDoesNotMove()
        {
            var progression = new LevelProgression(2);

            Assert.That(progression.Next, Is.EqualTo(3));
            Assert.That(progression.Current, Is.EqualTo(2));
        }
    }
}
