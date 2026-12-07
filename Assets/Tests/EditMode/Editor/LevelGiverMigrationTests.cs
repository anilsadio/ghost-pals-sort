using System.Collections.Generic;
using GhostPalsSort.Editor.Tools;
using NUnit.Framework;

namespace GhostPalsSort.Editor.Tests
{
    [TestFixture]
    public sealed class LevelGiverMigrationTests
    {
        [Test]
        public void BuildArchQueue_VisibleBottomFirst_PutsTopFirstThenOldQueue()
        {
            // Bottom-first [1,2,3] means 3 is on top and is taken first.
            List<int> result = LevelGiverMigration.BuildArchQueue(new[] { 1, 2, 3 }, new[] { 4, 5 });

            Assert.That(result, Is.EqualTo(new[] { 3, 2, 1, 4, 5 }));
        }

        [Test]
        public void BuildArchQueue_EmptyVisible_ReturnsOldQueue()
        {
            List<int> result = LevelGiverMigration.BuildArchQueue(new int[0], new[] { 4, 5 });

            Assert.That(result, Is.EqualTo(new[] { 4, 5 }));
        }

        [Test]
        public void BuildArchQueue_EmptyQueue_ReturnsReversedVisible()
        {
            List<int> result = LevelGiverMigration.BuildArchQueue(new[] { 1, 2 }, new int[0]);

            Assert.That(result, Is.EqualTo(new[] { 2, 1 }));
        }

        [Test]
        public void BuildArchQueue_SingleVisible_PutsItBeforeQueue()
        {
            List<int> result = LevelGiverMigration.BuildArchQueue(new[] { 9 }, new[] { 4, 5 });

            Assert.That(result, Is.EqualTo(new[] { 9, 4, 5 }));
        }

        [Test]
        public void BuildArchQueue_BothEmpty_ReturnsEmpty()
        {
            List<int> result = LevelGiverMigration.BuildArchQueue(new int[0], new int[0]);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void BuildArchQueue_DoesNotMutateInputs()
        {
            var visible = new List<int> { 1, 2 };
            var queue = new List<int> { 3 };

            LevelGiverMigration.BuildArchQueue(visible, queue);

            Assert.That(visible, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(queue, Is.EqualTo(new[] { 3 }));
        }
    }
}
