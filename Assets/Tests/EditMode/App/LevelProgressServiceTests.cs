using GhostPalsSort.App.Flow;
using GhostPalsSort.Logic.Flow;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.App.Tests
{
    [TestFixture]
    public sealed class LevelProgressServiceTests
    {
        private const int k_LevelCount = 3;
        private const int k_LoopStart = 1;

        private FakeSaveService m_Save;
        private LevelProgressService m_Service;

        [SetUp]
        public void SetUp()
        {
            m_Save = new FakeSaveService();
            m_Service = Create();
        }

        [Test]
        public void Constructor_StartsAtTheSavedIndex()
        {
            m_Save.LevelIndex = 2;

            Assert.That(Create().Current, Is.EqualTo(2));
        }

        [Test]
        public void Constructor_KeepsASavedIndexPastTheRosterRaw()
        {
            m_Save.LevelIndex = 40;

            Assert.That(Create().Current, Is.EqualTo(40));
        }

        [Test]
        public void CurrentSlot_PastTheRoster_FollowsTheLoop()
        {
            m_Save.LevelIndex = k_LevelCount;

            Assert.That(Create().CurrentSlot, Is.EqualTo(k_LoopStart));
        }

        [Test]
        public void RecordWin_SavesTheNextIndex()
        {
            m_Service.RecordWin();

            Assert.That(m_Save.LevelIndex, Is.EqualTo(1));
            Assert.That(m_Save.WriteCount, Is.EqualTo(1));
        }

        [Test]
        public void RecordWin_KeepsTheWonLevelCurrent()
        {
            m_Service.RecordWin();

            Assert.That(m_Service.Current, Is.EqualTo(0));
        }

        [Test]
        public void RecordWin_OnTheLastRosterLevel_SavesTheRawNextIndex()
        {
            m_Service.Begin(k_LevelCount - 1);

            m_Service.RecordWin();

            Assert.That(m_Save.LevelIndex, Is.EqualTo(k_LevelCount));
        }

        [Test]
        public void NextIndex_AfterAWin_IsTheRecordedLevel()
        {
            m_Service.RecordWin();

            Assert.That(m_Service.NextIndex, Is.EqualTo(1));
        }

        [Test]
        public void NextIndex_WithoutAWin_IsTheLevelAfterCurrentAndNothingIsSaved()
        {
            Assert.That(m_Service.NextIndex, Is.EqualTo(1));
            Assert.That(m_Save.WriteCount, Is.EqualTo(0));
        }

        [Test]
        public void NextIndex_IsPure_CurrentDoesNotMove()
        {
            m_Service.RecordWin();

            Assert.That(m_Service.NextIndex, Is.EqualTo(m_Service.NextIndex));
            Assert.That(m_Service.Current, Is.EqualTo(0));
        }

        [Test]
        public void Begin_KeepsARawIndexPastTheRoster()
        {
            m_Service.Begin(99);

            Assert.That(m_Service.Current, Is.EqualTo(99));
        }

        [Test]
        public void Begin_DropsThePendingNextIndex()
        {
            m_Service.RecordWin();

            m_Service.Begin(0);

            Assert.That(m_Service.NextIndex, Is.EqualTo(1));
            m_Service.Begin(1);
            Assert.That(m_Service.NextIndex, Is.EqualTo(2));
        }

        private LevelProgressService Create()
        {
            return new LevelProgressService(new LevelLoop(k_LevelCount, k_LoopStart), m_Save);
        }
    }
}
