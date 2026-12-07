using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class CoveredTubeTests
    {
        private RecordingEventSink m_Sink;

        [SetUp]
        public void SetUp()
        {
            m_Sink = new RecordingEventSink();
        }

        // Before opening

        [Test]
        public void GetTopGroup_CoveredTube_ReturnsNone()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4C(B):RG");

            Assert.That(MoveRules.GetTopGroup(board.GetTube(1)).IsValid, Is.False);
        }

        [Test]
        public void IsValidTarget_CoveredTubeWithMatchingTop_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4C(B):G");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Green), Is.False);
        }

        [Test]
        public void IsValidTarget_EmptyCoveredTube_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4C(B):");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(0), board.GetTube(1), PalColor.Green), Is.False);
        }

        [Test]
        public void HasAnyMove_OnlyEmptyCoveredTubeHasRoom_ReturnsFalse()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4C(B):");

            Assert.That(MoveFinder.HasAnyMove(board), Is.False);
        }

        [Test]
        public void Reader_CoveredTube_ReportsCoveredAndRequiredColor()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4C(B):RG");

            Assert.That((board.GetTube(1).IsCovered, board.GetTube(1).CoverColor), Is.EqualTo((true, PalColor.Blue)));
        }

        [Test]
        public void Reader_CoveredTube_MasksEveryPal()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4C(B):RG");

            Assert.That((TestBoards.Read(board).GetPal(1, 0).Color, TestBoards.Read(board).GetPal(1, 1).Color), Is.EqualTo((PalColor.Hidden, PalColor.Hidden)));
        }

        [Test]
        public void Build_CoveredTubeWithHiddenTop_KeepsTopHidden()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4C(B):R?G");

            Assert.That(board.GetTube(1).Top.IsHidden, Is.True);
        }

        [Test]
        public void Tap_CoveredTubeWhileWaiting_ReturnsNone()
        {
            BoardModel board = TestBoards.Build("T4:RG|T4C(B):G");
            var machine = new SelectionMachine();

            Assert.That(machine.Tap(board, 1).Kind, Is.EqualTo(TapResultKind.None));
        }

        // Opening

        [Test]
        public void Apply_RequiredColorLocks_OpensCoveredTube()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):RG");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(board.GetTube(2).IsCovered, Is.False);
        }

        [Test]
        public void Apply_RequiredColorLocks_EmitsCoverOpenedAfterTubeLocked()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):RG");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.TubeLocked, EventKind.CoverOpened);
        }

        [Test]
        public void Apply_RequiredColorLocks_CoverOpenedNamesTheTube()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):RG");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(m_Sink.Last<CoverOpenedMessage>().TubeId, Is.EqualTo(2));
        }

        [Test]
        public void Apply_RequiredColorLocks_ContentsBecomeVisibleInReader()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):RG");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That((TestBoards.Read(board).GetPal(2, 0).Color, TestBoards.Read(board).GetPal(2, 1).Color), Is.EqualTo((PalColor.Red, PalColor.Green)));
        }

        [Test]
        public void Apply_RequiredColorLocks_OpenedTubeBecomesSelectable()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):RG");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(MoveRules.GetTopGroup(board.GetTube(2)).IsValid, Is.True);
        }

        [Test]
        public void Apply_RequiredColorLocks_OpenedTubeBecomesValidTarget()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):RG|T4:G");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(MoveRules.IsValidTarget(board.GetTube(3), board.GetTube(2), PalColor.Green), Is.True);
        }

        [Test]
        public void Apply_RequiredColorLocks_OutcomeIsIrreversible()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):RG");

            MoveOutcome outcome = MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(outcome.Irreversible, Is.True);
        }

        [Test]
        public void Apply_OtherColorLocks_KeepsCoverClosed()
        {
            BoardModel board = TestBoards.Build("T4:RRR|T4:R|T4C(B):BG");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(board.GetTube(2).IsCovered, Is.True);
        }

        [Test]
        public void Apply_OtherColorLocks_EmitsNoCoverOpened()
        {
            BoardModel board = TestBoards.Build("T4:RRR|T4:R|T4C(B):BG");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(m_Sink.CountOf(EventKind.CoverOpened), Is.EqualTo(0));
        }

        [Test]
        public void Apply_NoLockHappens_KeepsCoverClosed()
        {
            BoardModel board = TestBoards.Build("T4:BB|T4:B|T4C(B):RG");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(board.GetTube(2).IsCovered, Is.True);
        }

        [Test]
        public void Apply_OpenedTubeHasHiddenTop_RevealsIt()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):R?G");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(board.GetTube(2).Top.IsHidden, Is.False);
        }

        [Test]
        public void Apply_OpenedTubeHasHiddenTop_EmitsPalRevealedAfterCoverOpened()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):R?G");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.TubeLocked, EventKind.CoverOpened, EventKind.PalRevealed);
        }

        [Test]
        public void Apply_OpenedTubeHasHiddenTop_PalRevealedCarriesTrueColor()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):R?G");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            PalRevealedMessage message = m_Sink.Last<PalRevealedMessage>();
            Assert.That((message.TubeId, message.PalId, message.Color), Is.EqualTo((2, 5, PalColor.Green)));
        }

        [Test]
        public void Apply_OpenedTubeHasHiddenBelowTop_KeepsLowerPalHidden()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):?RG");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(board.GetTube(2).PeekAt(0).IsHidden, Is.True);
        }

        [Test]
        public void Apply_TwoCoversOfSameColor_BothOpen()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):RG|T4C(B):GR");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That((board.GetTube(2).IsCovered, board.GetTube(3).IsCovered), Is.EqualTo((false, false)));
        }

        [Test]
        public void Apply_TwoCoversOfSameColor_EmitsTwoCoverOpenedAfterLock()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):RG|T4C(B):GR");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.TubeLocked, EventKind.CoverOpened, EventKind.CoverOpened);
        }

        [Test]
        public void Apply_TwoCoversOfDifferentColors_OnlyMatchingOpens()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4C(B):RG|T4C(R):GR");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That((board.GetTube(2).IsCovered, board.GetTube(3).IsCovered), Is.EqualTo((false, true)));
        }

        [Test]
        public void Apply_CoveredColorTube_OpensAndKeepsItsBinding()
        {
            BoardModel board = TestBoards.Build("T4:BBB|T4:B|T4@RC(B):RG");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That((board.GetTube(2).IsCovered, board.GetTube(2).BoundColor), Is.EqualTo((false, PalColor.Red)));
        }
    }
}
