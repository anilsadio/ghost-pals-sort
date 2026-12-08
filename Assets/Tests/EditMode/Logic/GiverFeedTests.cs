using System;
using GhostPalsSort.Logic.Model;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class GiverFeedTests
    {
        private static GiverFeed FeedOf(params PalColor[] colors)
        {
            var feed = new GiverFeed(colors.Length);
            for (int slot = 0; slot < colors.Length; slot++)
            {
                feed.SetAt(slot, new Pal(slot, colors[slot], false));
            }

            return feed;
        }

        [Test]
        public void Constructor_NegativeLength_Throws()
        {
            Assert.Throws<ArgumentException>(() => new GiverFeed(-1));
        }

        [Test]
        public void Dequeue_HandsOutPalsInQueueOrder()
        {
            GiverFeed feed = FeedOf(PalColor.Red, PalColor.Blue);

            Assert.That(feed.Dequeue().Color, Is.EqualTo(PalColor.Red));
            Assert.That(feed.Dequeue().Color, Is.EqualTo(PalColor.Blue));
            Assert.That(feed.Remaining, Is.EqualTo(0));
        }

        [Test]
        public void Dequeue_Empty_Throws()
        {
            GiverFeed feed = FeedOf(PalColor.Red);
            feed.Dequeue();

            Assert.Throws<InvalidOperationException>(() => feed.Dequeue());
        }

        [Test]
        public void SetAt_OutOfRange_Throws()
        {
            GiverFeed feed = FeedOf(PalColor.Red);

            Assert.Throws<ArgumentOutOfRangeException>(() => feed.SetAt(1, new Pal(9, PalColor.Blue, false)));
            Assert.Throws<ArgumentOutOfRangeException>(() => feed.At(-1));
        }

        [Test]
        public void Clone_CopiesProgress_AndAdvancesIndependently()
        {
            GiverFeed feed = FeedOf(PalColor.Red, PalColor.Blue, PalColor.Green);
            feed.Dequeue();
            feed.Close();

            GiverFeed clone = feed.Clone();
            clone.Dequeue();

            Assert.That(clone.IsClosed, Is.True);
            Assert.That(clone.Head, Is.EqualTo(2));
            Assert.That(feed.Head, Is.EqualTo(1), "Advancing the clone must not move the original");
            Assert.That(clone.At(2).Color, Is.EqualTo(PalColor.Green));
        }

        [Test]
        public void CopyStateFrom_RestoresHeadAndClosed()
        {
            GiverFeed feed = FeedOf(PalColor.Red, PalColor.Blue);
            GiverFeed snapshot = feed.Clone();
            feed.Dequeue();
            feed.Close();

            feed.CopyStateFrom(snapshot);

            Assert.That(feed.Head, Is.EqualTo(0));
            Assert.That(feed.IsClosed, Is.False);
        }
    }
}
