using GhostPalsSort.App.Services;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.App.Tests
{
    [TestFixture]
    public sealed class ConfiguredHapticsServiceTests
    {
        private HapticsConfig m_Config;
        private FakeHapticsService m_Inner;
        private ConfiguredHapticsService m_Service;

        [SetUp]
        public void SetUp()
        {
            m_Config = ScriptableObject.CreateInstance<HapticsConfig>();
            m_Inner = new FakeHapticsService();
            m_Service = new ConfiguredHapticsService(m_Inner, m_Config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Config);
        }

        [Test]
        public void Impact_WhenEnabled_ForwardsTheLevel()
        {
            SetEnabled(true);

            m_Service.Impact(HapticLevel.Heavy);

            Assert.That(m_Inner.Impacts, Is.EqualTo(new[] { HapticLevel.Heavy }));
        }

        [Test]
        public void Impact_WhenDisabled_ForwardsNothing()
        {
            SetEnabled(false);

            m_Service.Impact(HapticLevel.Heavy);

            Assert.That(m_Inner.Impacts, Is.Empty);
        }

        private void SetEnabled(bool enabled)
        {
            var serialized = new SerializedObject(m_Config);
            serialized.FindProperty("m_HapticsEnabled").boolValue = enabled;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
