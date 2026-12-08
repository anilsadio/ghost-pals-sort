using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Config.Tests
{
    [TestFixture]
    public sealed class UnlockMilestoneConfigTests
    {
        private UnlockMilestoneConfig m_Config;

        [TearDown]
        public void TearDown()
        {
            if (m_Config != null)
            {
                Object.DestroyImmediate(m_Config);
            }
        }

        public static UnlockMilestoneConfig Create(params (string id, int level)[] rows)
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
                row.FindPropertyRelative("m_DisplayName").stringValue = rows[rowIndex].id + " name";
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return config;
        }

        [Test]
        public void TryGetByLevelNumber_RowExists_ReturnsIt()
        {
            m_Config = Create(("A", 5), ("B", 8));

            bool found = m_Config.TryGetByLevelNumber(8, out UnlockMilestone milestone);

            Assert.That(found, Is.True);
            Assert.That(milestone.Id, Is.EqualTo("B"));
            Assert.That(milestone.DisplayName, Is.EqualTo("B name"));
        }

        [Test]
        public void TryGetByLevelNumber_NoRow_ReturnsFalse()
        {
            m_Config = Create(("A", 5));

            Assert.That(m_Config.TryGetByLevelNumber(6, out _), Is.False);
        }

        [Test]
        public void CollectProblems_DuplicateIdAndLevel_ReportsBoth()
        {
            m_Config = Create(("A", 5), ("A", 5));
            var problems = new List<string>();

            m_Config.CollectProblems(problems);

            Assert.That(problems, Has.Count.EqualTo(2));
        }

        [Test]
        public void CollectProblems_ValidRows_ReportsNothing()
        {
            m_Config = Create(("A", 5), ("B", 8));
            var problems = new List<string>();

            m_Config.CollectProblems(problems);

            Assert.That(problems, Is.Empty);
        }
    }
}
