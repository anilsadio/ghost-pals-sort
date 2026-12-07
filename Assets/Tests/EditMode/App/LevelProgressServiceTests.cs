using GhostPalsSort.App.Flow;
using GhostPalsSort.App.Tests.Support;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.App.Tests
{
    [TestFixture]
    public sealed class LevelProgressServiceTests
    {
        private const int k_LevelCount = 3;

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
        public void Constructor_ClampsASavedIndexPastTheEnd()
        {
            m_Save.LevelIndex = 40;

            Assert.That(Create().Current, Is.EqualTo(k_LevelCount - 1));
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
        public void RecordWin_OnTheLastLevel_SavesTheFirst()
        {
            m_Service.Begin(k_LevelCount - 1);

            m_Service.RecordWin();

            Assert.That(m_Save.LevelIndex, Is.EqualTo(0));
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
        public void Begin_ClampsTheIndex()
        {
            m_Service.Begin(99);

            Assert.That(m_Service.Current, Is.EqualTo(k_LevelCount - 1));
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
            return new LevelProgressService(new FakeLevelCatalog(k_LevelCount, 0), m_Save);
        }
    }
}
