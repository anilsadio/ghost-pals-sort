using System.Collections.Generic;
using GhostPalsSort.Logic.Services;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Config.Tests
{
    [TestFixture]
    public sealed class LevelRewardConfigTests
    {
        private LevelRewardConfig m_Config;

        [TearDown]
        public void TearDown()
        {
            if (m_Config != null)
            {
                Object.DestroyImmediate(m_Config);
            }
        }

        private static LevelRewardConfig Create(params (int level, InventoryItemType item, int count)[] rows)
        {
            var config = ScriptableObject.CreateInstance<LevelRewardConfig>();
            var serialized = new SerializedObject(config);
            SerializedProperty list = serialized.FindProperty("m_Rows");
            list.arraySize = rows.Length;
            for (int rowIndex = 0; rowIndex < rows.Length; rowIndex++)
            {
                SerializedProperty row = list.GetArrayElementAtIndex(rowIndex);
                row.FindPropertyRelative("m_LevelNumber").intValue = rows[rowIndex].level;
                SerializedProperty lines = row.FindPropertyRelative("m_Lines");
                lines.arraySize = 1;
                lines.GetArrayElementAtIndex(0).FindPropertyRelative("m_Item").enumValueIndex = (int)rows[rowIndex].item;
                lines.GetArrayElementAtIndex(0).FindPropertyRelative("m_Count").intValue = rows[rowIndex].count;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return config;
        }

        [Test]
        public void TryGet_SlotOfAListedLevelNumber_ReturnsItsLines()
        {
            m_Config = Create((4, InventoryItemType.Undo, 2), (8, InventoryItemType.ExtraTube, 1));

            bool found = m_Config.TryGet(3, out IReadOnlyList<LevelRewardLine> lines);

            Assert.That(found, Is.True);
            Assert.That(lines.Count, Is.EqualTo(1));
            Assert.That(lines[0].Item, Is.EqualTo(InventoryItemType.Undo));
            Assert.That(lines[0].Count, Is.EqualTo(2));
        }

        [Test]
        public void TryGet_SlotWithoutARow_ReturnsFalseAndDoesNotFallBack()
        {
            m_Config = Create((4, InventoryItemType.Undo, 2));

            Assert.That(m_Config.TryGet(4, out _), Is.False);
            Assert.That(m_Config.TryGet(2, out _), Is.False);
        }
    }
}
