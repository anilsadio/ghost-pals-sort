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
            m_State.Reset(true);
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
        public void Reset_Locked_CannotUseExtraTube()
        {
            m_State.Reset(false);

            Assert.That(m_State.CanExtraTube, Is.False);
        }

        [Test]
        public void Reset_Always_ClearsExtraTubeUsed()
        {
            m_State.MarkExtraTubeUsed();

            m_State.Reset(true);

            Assert.That(m_State.ExtraTubeUsed, Is.False);
        }

        [Test]
        public void MarkExtraTubeUsed_Always_SetsExtraTubeUsed()
        {
            m_State.MarkExtraTubeUsed();

            Assert.That(m_State.ExtraTubeUsed, Is.True);
        }

        [Test]
        public void Refresh_FirstCallAfterReset_ReportsChangedEvenWithoutDifference()
        {
            Assert.That(m_State.Refresh(0), Is.True);
        }

        [Test]
        public void Refresh_SecondIdenticalCall_ReportsUnchanged()
        {
            m_State.Refresh(0);

            Assert.That(m_State.Refresh(0), Is.False);
        }

        [Test]
        public void Refresh_HistoryBecomesNonEmpty_ReportsChanged()
        {
            m_State.Refresh(0);

            Assert.That(m_State.Refresh(1), Is.True);
        }

        [Test]
        public void Refresh_HistoryBecomesNonEmpty_SetsCanUndo()
        {
            m_State.Refresh(0);

            m_State.Refresh(2);

            Assert.That(m_State.CanUndo, Is.True);
        }

        [Test]
        public void Refresh_HistoryGrowsButStaysNonEmpty_ReportsChangedForTheCount()
        {
            m_State.Refresh(1);

            Assert.That((m_State.Refresh(5), m_State.UndoCount), Is.EqualTo((true, 5)));
        }

        [Test]
        public void Refresh_SameHistoryCount_ReportsUnchanged()
        {
            m_State.Refresh(1);

            Assert.That(m_State.Refresh(1), Is.False);
        }

        [Test]
        public void Refresh_HistoryEmptiesAgain_ReportsChanged()
        {
            m_State.Refresh(1);

            Assert.That(m_State.Refresh(0), Is.True);
        }

        [Test]
        public void Refresh_LockedWithHistory_CannotUndo()
        {
            m_State.Reset(false);

            m_State.Refresh(3);

            Assert.That(m_State.CanUndo, Is.False);
        }

        [Test]
        public void Refresh_ExtraTubeUsed_ReportsChanged()
        {
            m_State.Refresh(0);
            m_State.MarkExtraTubeUsed();

            Assert.That(m_State.Refresh(0), Is.True);
        }

        [Test]
        public void Refresh_ExtraTubeUsed_ClearsCanExtraTube()
        {
            m_State.Refresh(0);
            m_State.MarkExtraTubeUsed();

            m_State.Refresh(0);

            Assert.That(m_State.CanExtraTube, Is.False);
        }

        [Test]
        public void Refresh_AfterReset_ReportsChangedAgain()
        {
            m_State.Refresh(0);
            m_State.Reset(true);

            Assert.That(m_State.Refresh(0), Is.True);
        }

        [Test]
        public void Reset_AfterExtraTubeUsed_RestoresCanExtraTube()
        {
            m_State.MarkExtraTubeUsed();
            m_State.Refresh(0);

            m_State.Reset(true);

            Assert.That(m_State.CanExtraTube, Is.True);
        }
    }
}
