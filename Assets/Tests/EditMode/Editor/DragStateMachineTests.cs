using GhostPalsSort.Editor.LevelEditor;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Editor.Tests
{
    public sealed class DragStateMachineTests
    {
        private static readonly Vector2 s_Start = new Vector2(100f, 100f);

        private DragStateMachine m_Machine;

        [SetUp]
        public void SetUp()
        {
            m_Machine = new DragStateMachine();
        }

        [Test]
        public void New_IsIdle()
        {
            Assert.That(m_Machine.IsActive, Is.False);
            Assert.That(m_Machine.Kind, Is.EqualTo(DragKind.None));
        }

        [Test]
        public void BeginTube_SetsTubeKind()
        {
            m_Machine.BeginTube(s_Start, Vector2.zero, 2, 1, Vector2.one);

            Assert.That(m_Machine.Kind, Is.EqualTo(DragKind.Tube));
            Assert.That(m_Machine.TubeIndex, Is.EqualTo(2));
            Assert.That(m_Machine.Slot, Is.EqualTo(1));
        }

        [Test]
        public void Drag_WithinThreshold_DoesNotStartMove()
        {
            m_Machine.BeginTube(s_Start, Vector2.zero, 0, -1, Vector2.zero);

            bool started = m_Machine.Drag(s_Start + new Vector2(2f, 0f));

            Assert.That(started, Is.False);
            Assert.That(m_Machine.Moved, Is.False);
        }

        [Test]
        public void Drag_PastThreshold_StartsMoveOnce()
        {
            m_Machine.BeginTube(s_Start, Vector2.zero, 0, -1, Vector2.zero);

            bool first = m_Machine.Drag(s_Start + new Vector2(10f, 0f));
            bool second = m_Machine.Drag(s_Start + new Vector2(20f, 0f));

            Assert.That(first, Is.True);
            Assert.That(second, Is.False);
            Assert.That(m_Machine.Moved, Is.True);
        }

        [Test]
        public void Drag_OnPan_NeverStartsMove()
        {
            m_Machine.BeginPan(s_Start);

            Assert.That(m_Machine.Drag(s_Start + new Vector2(50f, 50f)), Is.False);
        }

        [Test]
        public void Drag_OnEmptyBoard_NeverStartsMove()
        {
            m_Machine.BeginNothing(s_Start);

            Assert.That(m_Machine.Drag(s_Start + new Vector2(50f, 50f)), Is.False);
        }

        [Test]
        public void Drag_OnShelf_StartsMove()
        {
            m_Machine.BeginShelf(s_Start, Vector2.zero, 3, Vector2.zero);

            Assert.That(m_Machine.Drag(s_Start + new Vector2(20f, 0f)), Is.True);
        }

        [Test]
        public void Drag_OnExtraSpot_StartsMove()
        {
            m_Machine.BeginExtraSpot(s_Start, Vector2.zero, Vector2.zero);

            Assert.That(m_Machine.Drag(s_Start + new Vector2(0f, 20f)), Is.True);
        }

        [Test]
        public void TargetPosition_AddsMouseDeltaToStartPosition()
        {
            m_Machine.BeginTube(s_Start, new Vector2(1f, 1f), 0, -1, new Vector2(5f, 6f));

            Assert.That(m_Machine.TargetPosition(new Vector2(3f, 0f)), Is.EqualTo(new Vector2(7f, 5f)));
        }

        [Test]
        public void End_TubePressWithoutMove_IsClick()
        {
            m_Machine.BeginTube(s_Start, Vector2.zero, 1, 0, Vector2.zero);

            Assert.That(m_Machine.End(), Is.True);
        }

        [Test]
        public void End_TubePressAfterMove_IsNotClick()
        {
            m_Machine.BeginTube(s_Start, Vector2.zero, 1, 0, Vector2.zero);
            m_Machine.Drag(s_Start + new Vector2(30f, 0f));

            Assert.That(m_Machine.End(), Is.False);
        }

        [Test]
        public void End_ShelfPress_IsNotClick()
        {
            m_Machine.BeginShelf(s_Start, Vector2.zero, 0, Vector2.zero);

            Assert.That(m_Machine.End(), Is.False);
        }

        [Test]
        public void End_ReturnsToIdle()
        {
            m_Machine.BeginPan(s_Start);

            m_Machine.End();

            Assert.That(m_Machine.IsActive, Is.False);
            Assert.That(m_Machine.Kind, Is.EqualTo(DragKind.None));
        }

        [Test]
        public void Begin_AfterMovedDrag_ClearsMoved()
        {
            m_Machine.BeginShelf(s_Start, Vector2.zero, 0, Vector2.zero);
            m_Machine.Drag(s_Start + new Vector2(30f, 0f));
            m_Machine.End();

            m_Machine.BeginTube(s_Start, Vector2.zero, 0, -1, Vector2.zero);

            Assert.That(m_Machine.Moved, Is.False);
        }
    }
}
