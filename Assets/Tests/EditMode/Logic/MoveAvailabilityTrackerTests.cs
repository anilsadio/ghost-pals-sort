using GhostPalsSort.Logic.Session;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class MoveAvailabilityTrackerTests
    {
        private MoveAvailabilityTracker m_Tracker;

        [SetUp]
        public void SetUp()
        {
            m_Tracker = new MoveAvailabilityTracker();
        }

        [Test]
        public void HasMoves_New_IsTrue()
        {
            Assert.That(m_Tracker.HasMoves, Is.True);
        }

        [Test]
        public void Update_SameAsCurrent_ReportsUnchanged()
        {
            Assert.That(m_Tracker.Update(true), Is.False);
        }

        [Test]
        public void Update_NoMoves_ReportsChanged()
        {
            Assert.That(m_Tracker.Update(false), Is.True);
        }

        [Test]
        public void Update_NoMoves_ClearsHasMoves()
        {
            m_Tracker.Update(false);

            Assert.That(m_Tracker.HasMoves, Is.False);
        }

        [Test]
        public void Update_NoMovesTwice_ReportsSecondUnchanged()
        {
            m_Tracker.Update(false);

            Assert.That(m_Tracker.Update(false), Is.False);
        }

        [Test]
        public void Update_MovesRestored_ReportsChanged()
        {
            m_Tracker.Update(false);

            Assert.That(m_Tracker.Update(true), Is.True);
        }

        [Test]
        public void Reset_AfterNoMoves_RestoresHasMovesSilently()
        {
            m_Tracker.Update(false);

            m_Tracker.Reset();

            Assert.That(m_Tracker.Update(true), Is.False);
        }
    }
}
