using GhostPalsSort.Config.Levels;
using GhostPalsSort.Editor.LevelEditor;
using GhostPalsSort.Logic.Model;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.Tests
{
    public sealed class LevelEditsKindChangeTests
    {
        private LevelDefinition m_Level;
        private SerializedObject m_Object;
        private SerializedProperty m_Tube;

        [SetUp]
        public void SetUp()
        {
            m_Level = ScriptableObject.CreateInstance<LevelDefinition>();
            m_Object = new SerializedObject(m_Level);
            SerializedProperty tubes = m_Object.FindProperty(LevelEditorState.k_TubesPath);
            tubes.arraySize = 1;
            m_Tube = tubes.GetArrayElementAtIndex(0);
            m_Object.ApplyModifiedProperties();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Level);
        }

        private static void Fill(SerializedProperty entries, params int[] colors)
        {
            entries.arraySize = colors.Length;
            for (int entryIndex = 0; entryIndex < colors.Length; entryIndex++)
            {
                entries.GetArrayElementAtIndex(entryIndex).FindPropertyRelative(LevelEdits.k_EntryColor).intValue = colors[entryIndex];
            }
        }

        private static int ColorAt(SerializedProperty entries, int index)
        {
            return entries.GetArrayElementAtIndex(index).FindPropertyRelative(LevelEdits.k_EntryColor).intValue;
        }

        [Test]
        public void GiverToReserve_QueueLongerThanCapacity_KeepsOverflowInQueue()
        {
            SerializedProperty queue = m_Tube.FindPropertyRelative(LevelEdits.k_GiverQueue);
            Fill(queue, 1, 2, 3, 4, 5);

            LevelEdits.MoveEntriesForKindChange(m_Tube, TubeKind.Giver, TubeKind.Reserve, 3);

            SerializedProperty contents = m_Tube.FindPropertyRelative(LevelEdits.k_Contents);
            Assert.That(contents.arraySize, Is.EqualTo(3));
            Assert.That(ColorAt(contents, 0), Is.EqualTo(1));
            Assert.That(queue.arraySize, Is.EqualTo(2));
            Assert.That(ColorAt(queue, 0), Is.EqualTo(4));
        }

        [Test]
        public void GiverToTarget_QueueFits_MovesAllAndEmptiesQueue()
        {
            SerializedProperty queue = m_Tube.FindPropertyRelative(LevelEdits.k_GiverQueue);
            Fill(queue, 1, 2);

            LevelEdits.MoveEntriesForKindChange(m_Tube, TubeKind.Giver, TubeKind.Target, 6);

            Assert.That(m_Tube.FindPropertyRelative(LevelEdits.k_Contents).arraySize, Is.EqualTo(2));
            Assert.That(queue.arraySize, Is.EqualTo(0));
        }

        [Test]
        public void ReserveToGiver_ContentsJoinFrontOfQueue()
        {
            SerializedProperty contents = m_Tube.FindPropertyRelative(LevelEdits.k_Contents);
            SerializedProperty queue = m_Tube.FindPropertyRelative(LevelEdits.k_GiverQueue);
            Fill(contents, 1, 2);
            Fill(queue, 9);

            LevelEdits.MoveEntriesForKindChange(m_Tube, TubeKind.Reserve, TubeKind.Giver, 1);

            Assert.That(contents.arraySize, Is.EqualTo(0));
            Assert.That(queue.arraySize, Is.EqualTo(3));
            Assert.That(ColorAt(queue, 0), Is.EqualTo(1));
            Assert.That(ColorAt(queue, 2), Is.EqualTo(9));
        }
    }
}
