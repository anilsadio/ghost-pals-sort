using GhostPalsSort.Config;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Presentation.Board;
using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests
{
    [TestFixture]
    public sealed class PalLandFeedbackTests
    {
        private FakeAudioService m_Audio;
        private FakeHapticsService m_Haptics;
        private HapticsConfig m_Config;
        private PalLandFeedback m_Feedback;

        [SetUp]
        public void SetUp()
        {
            m_Audio = new FakeAudioService();
            m_Haptics = new FakeHapticsService();
            m_Config = ScriptableObject.CreateInstance<HapticsConfig>();
            m_Feedback = new PalLandFeedback(m_Audio, m_Haptics, m_Config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Config);
        }

        [Test]
        public void OnLanded_First_PlaysLandSoundAndConfiguredHaptic()
        {
            m_Feedback.OnLanded(0, 0f);

            Assert.That(m_Audio.PlayedSfx, Is.EqualTo(new[] { SfxId.Land }));
            Assert.That(m_Haptics.Impacts, Is.EqualTo(new[] { m_Config.Land }));
        }

        [Test]
        public void OnLanded_SameTubeWithinInterval_PlaysOnce()
        {
            m_Feedback.OnLanded(0, 1f);
            m_Feedback.OnLanded(0, 1.02f);

            Assert.That(m_Audio.PlayedSfx.Count, Is.EqualTo(1));
        }

        [Test]
        public void OnLanded_SameTubeAfterInterval_PlaysAgain()
        {
            m_Feedback.OnLanded(0, 1f);
            m_Feedback.OnLanded(0, 1.1f);

            Assert.That(m_Audio.PlayedSfx.Count, Is.EqualTo(2));
        }

        [Test]
        public void OnLanded_OtherTubeWithinInterval_PlaysForEach()
        {
            m_Feedback.OnLanded(0, 1f);
            m_Feedback.OnLanded(1, 1f);

            Assert.That(m_Haptics.Impacts.Count, Is.EqualTo(2));
        }

        [TestCase(-1)]
        [TestCase(BoardLayout.k_MaxTubes)]
        public void OnLanded_TubeOutOfRange_IsIgnored(int tubeId)
        {
            m_Feedback.OnLanded(tubeId, 1f);

            Assert.That(m_Audio.PlayedSfx, Is.Empty);
        }

        [Test]
        public void Reset_ForgetsTheThrottle()
        {
            m_Feedback.OnLanded(0, 1f);

            m_Feedback.Reset();
            m_Feedback.OnLanded(0, 1.01f);

            Assert.That(m_Audio.PlayedSfx.Count, Is.EqualTo(2));
        }
    }
}
