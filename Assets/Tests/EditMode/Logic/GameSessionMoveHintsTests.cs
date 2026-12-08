using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    public sealed class GameSessionMoveHintsTests : GameSessionFixture
    {
        [Test]
        public void CanDrop_ReportsSameColorAndEmptyTubesAsValid()
        {
            Start("T3:RR|T3:R|T3:G|T3:");

            Assert.That(m_Session.CanDrop(0, 1), Is.True);
            Assert.That(m_Session.CanDrop(0, 2), Is.False);
            Assert.That(m_Session.CanDrop(0, 3), Is.True);
        }

        [Test]
        public void CanDrop_RejectsItself_AndOutOfRangeTubes()
        {
            Start("T3:RR|T3:R");

            Assert.That(m_Session.CanDrop(0, 0), Is.False);
            Assert.That(m_Session.CanDrop(0, 9), Is.False);
            Assert.That(m_Session.CanDrop(-1, 0), Is.False);
        }

        [Test]
        public void CanDrop_IsFalseFromAnEmptyTube()
        {
            Start("T3:RR|T3:");

            Assert.That(m_Session.CanDrop(1, 0), Is.False);
        }
    }
}
