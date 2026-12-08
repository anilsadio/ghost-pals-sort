using GhostPalsSort.App.Flow;
using GhostPalsSort.App.Tests.Support;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.App.Tests
{
    [TestFixture]
    public sealed class SfxHapticsReactorTests
    {
        private HapticsConfig m_Config;
        private FakeAudioService m_Audio;
        private FakeHapticsService m_Haptics;
        private MessageChannel<GroupLiftedMessage> m_Lifted;
        private MessageChannel<GroupDroppedMessage> m_Dropped;
        private MessageChannel<TubeLockedMessage> m_Locked;
        private MessageChannel<PalRevealedMessage> m_Revealed;
        private MessageChannel<CoverOpenedMessage> m_CoverOpened;
        private MessageChannel<GiverRefilledMessage> m_GiverRefilled;
        private MessageChannel<LevelWonMessage> m_Won;
        private MessageChannel<LevelFailedMessage> m_Failed;
        private SfxHapticsReactor m_Reactor;

        [SetUp]
        public void SetUp()
        {
            m_Config = ScriptableObject.CreateInstance<HapticsConfig>();
            m_Audio = new FakeAudioService();
            m_Haptics = new FakeHapticsService();
            m_Lifted = new MessageChannel<GroupLiftedMessage>();
            m_Dropped = new MessageChannel<GroupDroppedMessage>();
            m_Locked = new MessageChannel<TubeLockedMessage>();
            m_Revealed = new MessageChannel<PalRevealedMessage>();
            m_CoverOpened = new MessageChannel<CoverOpenedMessage>();
            m_GiverRefilled = new MessageChannel<GiverRefilledMessage>();
            m_Won = new MessageChannel<LevelWonMessage>();
            m_Failed = new MessageChannel<LevelFailedMessage>();
            m_Reactor = new SfxHapticsReactor(
                m_Audio, m_Haptics, m_Config, m_Lifted, m_Dropped, m_Locked, m_Revealed, m_CoverOpened, m_GiverRefilled, m_Won, m_Failed);
            m_Reactor.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            m_Reactor.Dispose();
            Object.DestroyImmediate(m_Config);
        }

        [Test]
        public void GroupLifted_PlaysLiftWithoutHaptic()
        {
            m_Lifted.Publish(new GroupLiftedMessage(0, 1));

            Assert.That(m_Audio.PlayedSfx, Is.EqualTo(new[] { SfxId.Lift }));
            Assert.That(m_Haptics.Impacts, Is.Empty);
        }

        [Test]
        public void GroupDropped_PlaysReturn()
        {
            m_Dropped.Publish(new GroupDroppedMessage(0, 1));

            Assert.That(m_Audio.PlayedSfx, Is.EqualTo(new[] { SfxId.Return }));
        }

        [Test]
        public void TubeLocked_PlaysLockWithTheConfiguredHaptic()
        {
            m_Locked.Publish(new TubeLockedMessage(0, PalColor.Red));

            Assert.That(m_Audio.PlayedSfx, Is.EqualTo(new[] { SfxId.Lock }));
            Assert.That(m_Haptics.Impacts, Is.EqualTo(new[] { m_Config.Lock }));
        }

        [Test]
        public void PalRevealed_PlaysReveal()
        {
            m_Revealed.Publish(new PalRevealedMessage(0, 1, PalColor.Red));

            Assert.That(m_Audio.PlayedSfx, Is.EqualTo(new[] { SfxId.Reveal }));
        }

        [Test]
        public void CoverOpened_PlaysCoverOpen()
        {
            m_CoverOpened.Publish(new CoverOpenedMessage(0));

            Assert.That(m_Audio.PlayedSfx, Is.EqualTo(new[] { SfxId.CoverOpen }));
        }

        [Test]
        public void GiverRefilled_PlaysGiverRefill()
        {
            m_GiverRefilled.Publish(new GiverRefilledMessage(0, 1, 2));

            Assert.That(m_Audio.PlayedSfx, Is.EqualTo(new[] { SfxId.GiverRefill }));
        }

        [Test]
        public void LevelWon_PlaysWinWithTheConfiguredHaptic()
        {
            m_Won.Publish(new LevelWonMessage(0));

            Assert.That(m_Audio.PlayedSfx, Is.EqualTo(new[] { SfxId.Win }));
            Assert.That(m_Haptics.Impacts, Is.EqualTo(new[] { m_Config.Win }));
        }

        [Test]
        public void LevelFailed_PlaysFailWithTheConfiguredHaptic()
        {
            m_Failed.Publish(new LevelFailedMessage());

            Assert.That(m_Audio.PlayedSfx, Is.EqualTo(new[] { SfxId.Fail }));
            Assert.That(m_Haptics.Impacts, Is.EqualTo(new[] { m_Config.Fail }));
        }

        [Test]
        public void Dispose_StopsListening()
        {
            m_Reactor.Dispose();

            m_Won.Publish(new LevelWonMessage(0));

            Assert.That(m_Audio.PlayedSfx, Is.Empty);
        }
    }
}
