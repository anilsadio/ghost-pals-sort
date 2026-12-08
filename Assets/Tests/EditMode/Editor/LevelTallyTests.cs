using GhostPalsSort.Editor.LevelEditor;
using GhostPalsSort.Logic.Model;
using NUnit.Framework;

namespace GhostPalsSort.Editor.Tests
{
    public sealed class LevelTallyTests
    {
        [Test]
        public void Add_SameColorTwice_CountsTwo()
        {
            var tally = new LevelTally();

            tally.Add(PalColor.Red);
            tally.Add(PalColor.Red);

            Assert.That(tally.CountOf(PalColor.Red), Is.EqualTo(2));
        }

        [Test]
        public void Add_OtherColor_DoesNotCountForFirst()
        {
            var tally = new LevelTally();

            tally.Add(PalColor.Blue);

            Assert.That(tally.CountOf(PalColor.Red), Is.EqualTo(0));
        }

        [Test]
        public void Add_NoneColor_IsIgnored()
        {
            var tally = new LevelTally();

            tally.Add(PalColor.None);

            Assert.That(tally.CountOf(PalColor.None), Is.EqualTo(0));
        }

        [Test]
        public void Clear_ResetsCounts()
        {
            var tally = new LevelTally();
            tally.Add(PalColor.Green);

            tally.Clear();

            Assert.That(tally.CountOf(PalColor.Green), Is.EqualTo(0));
        }

        [Test]
        public void Needed_UsedColor_IsTargetCapacity()
        {
            var tally = new LevelTally();
            tally.Add(PalColor.Pink);

            Assert.That(tally.Needed(PalColor.Pink, 5), Is.EqualTo(5));
        }

        [Test]
        public void Needed_UnusedColor_IsZero()
        {
            var tally = new LevelTally();

            Assert.That(tally.Needed(PalColor.Pink, 5), Is.EqualTo(0));
        }
    }
}
