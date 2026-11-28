using GhostPalsSort.Logic.Session;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class BoosterStateTests
    {
        private BoosterState m_State;

        [SetUp]
        public void SetUp()
        {
            m_State = new BoosterState();
            m_State.Reset();
        }

        [Test]
        public void Reset_Always_CannotUndo()
        {
            Assert.That(m_State.CanUndo, Is.False);
        }

        [Test]
        public void Reset_Always_CanUseExtraTube()
        {
            Assert.That(m_State.CanExtraTube, Is.True);
        }

        [Test]
        public void Refresh_FirstCallAfterReset_ReportsChangedEvenWithoutDifference()
        {
            Assert.That(m_State.Refresh(0, false), Is.True);
        }

        [Test]
        public void Refresh_SecondIdenticalCall_ReportsUnchanged()
        {
            m_State.Refresh(0, false);

            Assert.That(m_State.Refresh(0, false), Is.False);
        }

        [Test]
        public void Refresh_HistoryBecomesNonEmpty_ReportsChanged()
        {
            m_State.Refresh(0, false);

            Assert.That(m_State.Refresh(1, false), Is.True);
        }

        [Test]
        public void Refresh_HistoryBecomesNonEmpty_SetsCanUndo()
        {
            m_State.Refresh(0, false);

            m_State.Refresh(2, false);

            Assert.That(m_State.CanUndo, Is.True);
        }

        [Test]
        public void Refresh_HistoryGrowsButStaysNonEmpty_ReportsUnchanged()
        {
            m_State.Refresh(1, false);

            Assert.That(m_State.Refresh(5, false), Is.False);
        }

        [Test]
        public void Refresh_HistoryEmptiesAgain_ReportsChanged()
        {
            m_State.Refresh(1, false);

            Assert.That(m_State.Refresh(0, false), Is.True);
        }

        [Test]
        public void Refresh_ExtraTubeUsed_ReportsChanged()
        {
            m_State.Refresh(0, false);

            Assert.That(m_State.Refresh(0, true), Is.True);
        }

        [Test]
        public void Refresh_ExtraTubeUsed_ClearsCanExtraTube()
        {
            m_State.Refresh(0, false);

            m_State.Refresh(0, true);

            Assert.That(m_State.CanExtraTube, Is.False);
        }

        [Test]
        public void Refresh_AfterReset_ReportsChangedAgain()
        {
            m_State.Refresh(0, false);
            m_State.Reset();

            Assert.That(m_State.Refresh(0, false), Is.True);
        }

        [Test]
        public void Reset_AfterExtraTubeUsed_RestoresCanExtraTube()
        {
            m_State.Refresh(0, true);

            m_State.Reset();

            Assert.That(m_State.CanExtraTube, Is.True);
        }
    }
}
