using GhostPalsSort.Config;
using GhostPalsSort.Presentation.Ui.Popups;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests.Popups
{
    [TestFixture]
    public sealed class UnlockPopupGateTests
    {
        private UnlockMilestoneConfig m_Config;
        private FakeUnlockSeenStore m_Store;
        private UnlockPopupGate m_Gate;

        [SetUp]
        public void SetUp()
        {
            m_Config = CreateConfig(("MysteryPal", 5), ("ColorTube", 8));
            m_Store = new FakeUnlockSeenStore();
            m_Gate = new UnlockPopupGate(m_Config, m_Store);
        }

        private static UnlockMilestoneConfig CreateConfig(params (string id, int level)[] rows)
        {
            var config = ScriptableObject.CreateInstance<UnlockMilestoneConfig>();
            var serialized = new SerializedObject(config);
            SerializedProperty list = serialized.FindProperty("m_Milestones");
            list.arraySize = rows.Length;
            for (int rowIndex = 0; rowIndex < rows.Length; rowIndex++)
            {
                SerializedProperty row = list.GetArrayElementAtIndex(rowIndex);
                row.FindPropertyRelative("m_Id").stringValue = rows[rowIndex].id;
                row.FindPropertyRelative("m_LevelNumber").intValue = rows[rowIndex].level;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return config;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Config);
        }

        [Test]
        public void TryTake_LevelIndexFourIsLevelFive_ReturnsMilestoneAndMarksSeen()
        {
            bool taken = m_Gate.TryTake(4, out UnlockMilestone milestone);

            Assert.That(taken, Is.True);
            Assert.That(milestone.Id, Is.EqualTo("MysteryPal"));
            Assert.That(m_Store.IsSeen("MysteryPal"), Is.True);
        }

        [Test]
        public void TryTake_SameLevelAgain_DoesNotReshow()
        {
            m_Gate.TryTake(4, out _);

            Assert.That(m_Gate.TryTake(4, out _), Is.False);
        }

        [Test]
        public void TryTake_AlreadySeenInStore_ReturnsFalse()
        {
            m_Store.MarkSeen("ColorTube");

            Assert.That(m_Gate.TryTake(7, out _), Is.False);
        }

        [Test]
        public void TryTake_LevelWithoutRow_ReturnsFalse()
        {
            Assert.That(m_Gate.TryTake(0, out _), Is.False);
            Assert.That(m_Gate.TryTake(5, out _), Is.False);
        }

        [Test]
        public void TryTake_TestLevelIndex_ReturnsFalse()
        {
            Assert.That(m_Gate.TryTake(-1, out _), Is.False);
        }
    }
}
