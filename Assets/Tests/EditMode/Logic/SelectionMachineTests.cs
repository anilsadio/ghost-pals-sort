using System;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class SelectionMachineTests
    {
        private SelectionMachine m_Machine;

        [SetUp]
        public void SetUp()
        {
            m_Machine = new SelectionMachine();
        }

        [Test]
        public void New_Machine_IsNotSelecting()
        {
            Assert.That((m_Machine.IsSelecting, m_Machine.SelectedTube), Is.EqualTo((false, -1)));
        }

        [Test]
        public void Tap_NullBoard_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => m_Machine.Tap(null, 0));
        }

        // Case 1: waiting, tube with a group -> lift

        [Test]
        public void Tap_WaitingOnTubeWithGroup_ReturnsLifted()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");

            TapResult result = m_Machine.Tap(board, 0);

            Assert.That((result.Kind, result.SourceTube), Is.EqualTo((TapResultKind.Lifted, 0)));
        }

        [Test]
        public void Tap_WaitingOnTubeWithGroup_StartsSelecting()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");

            m_Machine.Tap(board, 0);

            Assert.That((m_Machine.IsSelecting, m_Machine.SelectedTube), Is.EqualTo((true, 0)));
        }

        // Case 2: waiting, nothing to lift -> None

        [Test]
        public void Tap_WaitingOnEmptyTube_ReturnsNone()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");

            Assert.That(m_Machine.Tap(board, 1).Kind, Is.EqualTo(TapResultKind.None));
        }

        [Test]
        public void Tap_WaitingOnLockedTube_ReturnsNone()
        {
            BoardModel board = TestBoards.Build("T4:RRRR|T4:");
            board.GetTube(0).IsLocked = true;

            Assert.That(m_Machine.Tap(board, 0).Kind, Is.EqualTo(TapResultKind.None));
        }

        [Test]
        public void Tap_WaitingOutside_ReturnsNone()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");

            Assert.That(m_Machine.Tap(board, -1).Kind, Is.EqualTo(TapResultKind.None));
        }

        [Test]
        public void Tap_WaitingOnEmptyTube_StaysNotSelecting()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");

            m_Machine.Tap(board, 1);

            Assert.That(m_Machine.IsSelecting, Is.False);
        }

        // Case 3: selected, valid target -> MoveRequested

        [Test]
        public void Tap_SelectedThenEmptyTarget_ReturnsMoveRequested()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");
            m_Machine.Tap(board, 0);

            TapResult result = m_Machine.Tap(board, 1);

            Assert.That((result.Kind, result.SourceTube, result.TargetTube), Is.EqualTo((TapResultKind.MoveRequested, 0, 1)));
        }

        [Test]
        public void Tap_SelectedThenMatchingTarget_ReturnsMoveRequestedNotSwitch()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:BG");
            m_Machine.Tap(board, 0);

            Assert.That(m_Machine.Tap(board, 1).Kind, Is.EqualTo(TapResultKind.MoveRequested));
        }

        [Test]
        public void Tap_MoveRequested_ClearsSelection()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");
            m_Machine.Tap(board, 0);

            m_Machine.Tap(board, 1);

            Assert.That(m_Machine.IsSelecting, Is.False);
        }

        // Case 4: selected, other tube with a group that is not a valid target -> Switched

        [Test]
        public void Tap_SelectedThenNonTargetWithGroup_ReturnsSwitched()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:BR");
            m_Machine.Tap(board, 0);

            TapResult result = m_Machine.Tap(board, 1);

            Assert.That((result.Kind, result.SourceTube, result.TargetTube), Is.EqualTo((TapResultKind.Switched, 0, 1)));
        }

        [Test]
        public void Tap_Switched_SelectsNewTube()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:BR");
            m_Machine.Tap(board, 0);

            m_Machine.Tap(board, 1);

            Assert.That((m_Machine.IsSelecting, m_Machine.SelectedTube), Is.EqualTo((true, 1)));
        }

        [Test]
        public void Tap_SelectedThenFullTubeWithOtherColor_ReturnsSwitched()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:GBRR");
            m_Machine.Tap(board, 0);

            Assert.That(m_Machine.Tap(board, 1).Kind, Is.EqualTo(TapResultKind.Switched));
        }

        // Case 5: selected, tap outside -> Dropped

        [Test]
        public void Tap_SelectedThenOutside_ReturnsDroppedWithSource()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");
            m_Machine.Tap(board, 0);

            TapResult result = m_Machine.Tap(board, -1);

            Assert.That((result.Kind, result.SourceTube), Is.EqualTo((TapResultKind.Dropped, 0)));
        }

        [Test]
        public void Tap_SelectedThenOutside_ClearsSelection()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");
            m_Machine.Tap(board, 0);

            m_Machine.Tap(board, -1);

            Assert.That(m_Machine.IsSelecting, Is.False);
        }

        // Case 6: selected, same tube or locked tube -> Dropped

        [Test]
        public void Tap_SelectedThenSameTube_ReturnsDroppedWithSource()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");
            m_Machine.Tap(board, 0);

            TapResult result = m_Machine.Tap(board, 0);

            Assert.That((result.Kind, result.SourceTube), Is.EqualTo((TapResultKind.Dropped, 0)));
        }

        [Test]
        public void Tap_SelectedThenLockedTube_ReturnsDropped()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:BBBB");
            board.GetTube(1).IsLocked = true;
            m_Machine.Tap(board, 0);

            Assert.That(m_Machine.Tap(board, 1).Kind, Is.EqualTo(TapResultKind.Dropped));
        }

        [Test]
        public void Tap_SelectedThenLockedTube_ClearsSelection()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:BBBB");
            board.GetTube(1).IsLocked = true;
            m_Machine.Tap(board, 0);

            m_Machine.Tap(board, 1);

            Assert.That(m_Machine.IsSelecting, Is.False);
        }

        // Clear

        [Test]
        public void Clear_WhileSelecting_ReturnsPreviouslySelectedTube()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");
            m_Machine.Tap(board, 0);

            Assert.That(m_Machine.Clear(), Is.EqualTo(0));
        }

        [Test]
        public void Clear_WhileSelecting_StopsSelecting()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");
            m_Machine.Tap(board, 0);

            m_Machine.Clear();

            Assert.That((m_Machine.IsSelecting, m_Machine.SelectedTube), Is.EqualTo((false, -1)));
        }

        [Test]
        public void Clear_WhenNotSelecting_ReturnsNoTube()
        {
            Assert.That(m_Machine.Clear(), Is.EqualTo(-1));
        }

        [Test]
        public void Tap_SelectedThenCoveredTube_ReturnsDropped()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4C(B):G");
            m_Machine.Tap(board, 0);

            TapResult result = m_Machine.Tap(board, 1);

            Assert.That((result.Kind, result.SourceTube), Is.EqualTo((TapResultKind.Dropped, 0)));
        }

        [Test]
        public void Tap_SelectedThenCoveredTube_ClearsSelection()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4C(B):G");
            m_Machine.Tap(board, 0);

            m_Machine.Tap(board, 1);

            Assert.That(m_Machine.IsSelecting, Is.False);
        }

        [Test]
        public void Tap_SelectedThenCoveredEmptyTube_ReturnsDropped()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4C(B):");
            m_Machine.Tap(board, 0);

            Assert.That(m_Machine.Tap(board, 1).Kind, Is.EqualTo(TapResultKind.Dropped));
        }

        [Test]
        public void Tap_AfterDrop_CanLiftAgain()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4:");
            m_Machine.Tap(board, 0);
            m_Machine.Tap(board, -1);

            Assert.That(m_Machine.Tap(board, 0).Kind, Is.EqualTo(TapResultKind.Lifted));
        }
    }
}
