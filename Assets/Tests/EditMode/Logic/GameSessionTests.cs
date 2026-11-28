using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class GameSessionTests
    {
        // Solvable two-color level: taps 0,2 | 1,0 locks Red | 2,1 locks Green and wins.
        private const string k_WinLevel = "T2:RG|T2:GR|T2:";

        // Start has moves (tube 1 -> tube 0); after that move nothing is possible.
        private const string k_StuckAfterMoveLevel = "T3:R|T3:GBR|T3:BGG";

        // Full and mixed: no move at start.
        private const string k_StuckAtStartLevel = "T2:RG|T2:GR";

        private RecordingEventSink m_Sink;
        private GameSession m_Session;

        [SetUp]
        public void SetUp()
        {
            m_Sink = new RecordingEventSink();
            m_Session = new GameSession(m_Sink);
        }

        private void Start(string dsl)
        {
            m_Session.Start(LevelDataFactory.Parse(dsl), 0);
        }

        private void Taps(params int[] tubes)
        {
            for (int index = 0; index < tubes.Length; index++)
            {
                m_Session.Tap(tubes[index]);
            }
        }

        private BoardModel GetBoard()
        {
            return m_Session.CurrentBoard;
        }

        // Construction / Start

        [Test]
        public void Constructor_NullSink_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => new GameSession(null));
        }

        [Test]
        public void Start_NullLevel_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => m_Session.Start(null, 0));
        }

        [Test]
        public void Start_BoardWithMoves_EmitsLevelStartedThenBoosterState()
        {
            Start(k_WinLevel);

            m_Sink.AssertSequence(EventKind.LevelStarted, EventKind.BoosterStateChanged);
        }

        [Test]
        public void Start_LevelIndex_IsReportedInLevelStarted()
        {
            m_Session.Start(LevelDataFactory.Parse(k_WinLevel), 7);

            Assert.That(m_Sink.Last<LevelStartedMessage>().LevelIndex, Is.EqualTo(7));
        }

        [Test]
        public void Start_Booster_ReportsCannotUndoAndCanExtra()
        {
            Start(k_WinLevel);

            BoosterStateChangedMessage message = m_Sink.Last<BoosterStateChangedMessage>();
            Assert.That((message.CanUndo, message.CanExtraTube), Is.EqualTo((false, true)));
        }

        [Test]
        public void Start_BoardWithoutMoves_EmitsNoMovesLast()
        {
            Start(k_StuckAtStartLevel);

            m_Sink.AssertSequence(EventKind.LevelStarted, EventKind.BoosterStateChanged, EventKind.NoMoves);
        }

        [Test]
        public void Start_Level_ExposesBoard()
        {
            Start(k_WinLevel);

            Assert.That(m_Session.Board.TubeCount, Is.EqualTo(3));
        }

        [Test]
        public void Start_AfterWin_ResetsIsFinished()
        {
            Start(k_WinLevel);
            Taps(0, 2, 1, 0, 2, 1);

            Start(k_WinLevel);

            Assert.That(m_Session.IsFinished, Is.False);
        }

        // Calls before Start

        [Test]
        public void Tap_BeforeStart_EmitsNothing()
        {
            m_Session.Tap(0);

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Undo_BeforeStart_EmitsNothing()
        {
            m_Session.Undo();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void UseExtraTube_BeforeStart_EmitsNothing()
        {
            m_Session.UseExtraTube();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Board_BeforeStart_HasNoTubes()
        {
            Assert.That(m_Session.Board.TubeCount, Is.EqualTo(0));
        }

        // Session as IBoardReader

        [Test]
        public void Reader_BeforeStart_TubeCountIsZero()
        {
            IBoardReader reader = m_Session;

            Assert.That(reader.TubeCount, Is.EqualTo(0));
        }

        [Test]
        public void Reader_BeforeStart_TubeGetterThrowsInvalidOperation()
        {
            IBoardReader reader = m_Session;

            Assert.Throws<InvalidOperationException>(() => reader.GetCount(0));
        }

        [Test]
        public void Reader_BeforeStart_KindGetterThrowsInvalidOperation()
        {
            IBoardReader reader = m_Session;

            Assert.Throws<InvalidOperationException>(() => reader.GetKind(0));
        }

        [Test]
        public void Reader_BeforeStart_PalGetterThrowsInvalidOperation()
        {
            IBoardReader reader = m_Session;

            Assert.Throws<InvalidOperationException>(() => reader.GetPal(0, 0));
        }

        [Test]
        public void Reader_AfterStart_ReportsTubeCountAndTargetCapacity()
        {
            Start("cap=4 T4:RG|R2:");

            Assert.That((m_Session.Board.TubeCount, m_Session.Board.TargetCapacity), Is.EqualTo((2, 4)));
        }

        [Test]
        public void Reader_AfterStart_ReportsKindAndCapacityPerTube()
        {
            Start("cap=4 T4:RG|R2:");

            Assert.That((m_Session.Board.GetKind(1), m_Session.Board.GetCapacity(1)), Is.EqualTo((TubeKind.Reserve, 2)));
        }

        [Test]
        public void Reader_AfterStart_ReportsCounts()
        {
            Start("cap=4 T4:RG|R2:");

            Assert.That((m_Session.Board.GetCount(0), m_Session.Board.GetCount(1)), Is.EqualTo((2, 0)));
        }

        [Test]
        public void Reader_AfterStart_ReportsBoundAndCoverColors()
        {
            Start("T4@RC(B):RG");

            Assert.That((m_Session.Board.GetBoundColor(0), m_Session.Board.GetCoverColor(0)), Is.EqualTo((PalColor.Red, PalColor.Blue)));
        }

        [Test]
        public void Reader_AfterStart_ReportsGiverRemainingAndVisibleSlots()
        {
            Start("cap=4 G2:queue=RGB?Y");

            Assert.That((m_Session.Board.GetGiverRemaining(0), m_Session.Board.GetVisibleSlots(0)), Is.EqualTo((2, 2)));
        }

        [Test]
        public void Reader_AfterStart_MasksHiddenPal()
        {
            Start("T4:?RG|T4:");

            Assert.That(m_Session.Board.GetPal(0, 0).Color, Is.EqualTo(PalColor.Hidden));
        }

        [Test]
        public void Reader_AfterStart_ShowsVisiblePalColor()
        {
            Start("T4:?RG|T4:");

            Assert.That(m_Session.Board.GetPal(0, 1).Color, Is.EqualTo(PalColor.Green));
        }

        [Test]
        public void Reader_AfterLock_ReportsLockedTube()
        {
            Start(k_WinLevel);

            Taps(0, 2, 1, 0);

            Assert.That(m_Session.Board.IsLocked(0), Is.True);
        }

        [Test]
        public void Reader_AfterRestart_ReflectsNewLevelOnSameReference()
        {
            IBoardReader reader = m_Session.Board;
            Start("T4:RG|T4:");

            Start("T4:R|T4:|T4:");

            Assert.That(reader.TubeCount, Is.EqualTo(3));
        }

        [Test]
        public void Reader_AfterRestart_ReturnsSameReaderInstance()
        {
            Start("T4:RG|T4:");
            IBoardReader first = m_Session.Board;

            Start("T4:R|T4:|T4:");

            Assert.That(m_Session.Board, Is.SameAs(first));
        }

        // Tap events

        [Test]
        public void Tap_TubeWithGroup_EmitsGroupLiftedWithCount()
        {
            Start("T4:RGG|T4:BR");
            m_Sink.Clear();

            m_Session.Tap(0);

            GroupLiftedMessage message = m_Sink.Last<GroupLiftedMessage>();
            Assert.That((message.TubeId, message.Count), Is.EqualTo((0, 2)));
        }

        [Test]
        public void Tap_EmptyTubeWhileWaiting_EmitsNothing()
        {
            Start("T4:RG|T4:");
            m_Sink.Clear();

            m_Session.Tap(1);

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Tap_SameTubeAgain_EmitsGroupDroppedWithCount()
        {
            Start("T4:RGG|T4:BR");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.Tap(0);

            GroupDroppedMessage message = m_Sink.Last<GroupDroppedMessage>();
            Assert.That((message.TubeId, message.Count), Is.EqualTo((0, 2)));
        }

        [Test]
        public void Tap_SwitchToOtherGroup_EmitsDroppedThenLifted()
        {
            Start("T4:RGG|T4:BR");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.Tap(1);

            m_Sink.AssertSequence(EventKind.GroupDropped, EventKind.GroupLifted);
        }

        [Test]
        public void Tap_SwitchToOtherGroup_LiftsTargetTube()
        {
            Start("T4:RGG|T4:BR");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.Tap(1);

            Assert.That(m_Sink.Last<GroupLiftedMessage>().TubeId, Is.EqualTo(1));
        }

        [Test]
        public void Tap_OutOfRangeIdWhileWaiting_EmitsNothing()
        {
            Start("T4:RG|T4:");
            m_Sink.Clear();

            m_Session.Tap(99);

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Tap_OutOfRangeIdWhileSelected_DropsGroup()
        {
            Start("T4:RG|T4:");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.Tap(99);

            m_Sink.AssertSequence(EventKind.GroupDropped);
        }

        [Test]
        public void Tap_NegativeIdWhileSelected_DropsGroup()
        {
            Start("T4:RG|T4:");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.Tap(-1);

            m_Sink.AssertSequence(EventKind.GroupDropped);
        }

        [Test]
        public void Tap_LiftThenValidTarget_EmitsPalsMovedAndBoosterState()
        {
            Start("T4:RG|T4:|T4:");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.Tap(1);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.BoosterStateChanged);
        }

        [Test]
        public void Tap_FirstMove_EnablesUndo()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanUndo, Is.True);
        }

        [Test]
        public void Tap_SecondMove_DoesNotRepeatBoosterState()
        {
            Start("T4:RGB|T4:|T4:|T4:");
            Taps(0, 1);
            m_Sink.Clear();

            Taps(0, 2);

            m_Sink.AssertSequence(EventKind.GroupLifted, EventKind.PalsMoved);
        }

        // Win

        [Test]
        public void Tap_SolvingLevel_EmitsLevelWonExactlyOnce()
        {
            Start(k_WinLevel);

            Taps(0, 2, 1, 0, 2, 1);

            Assert.That(m_Sink.CountOf(EventKind.LevelWon), Is.EqualTo(1));
        }

        [Test]
        public void Tap_SolvingLevel_ReportsLevelIndexInWin()
        {
            m_Session.Start(LevelDataFactory.Parse(k_WinLevel), 3);

            Taps(0, 2, 1, 0, 2, 1);

            Assert.That(m_Sink.Last<LevelWonMessage>().LevelIndex, Is.EqualTo(3));
        }

        [Test]
        public void Tap_SolvingLevel_SetsIsFinished()
        {
            Start(k_WinLevel);

            Taps(0, 2, 1, 0, 2, 1);

            Assert.That(m_Session.IsFinished, Is.True);
        }

        [Test]
        public void Tap_FirstLockOfTwoColors_DoesNotWin()
        {
            Start(k_WinLevel);

            Taps(0, 2, 1, 0);

            Assert.That(m_Session.IsFinished, Is.False);
        }

        [Test]
        public void Tap_WinningMove_EmitsLevelWonLast()
        {
            Start(k_WinLevel);

            Taps(0, 2, 1, 0, 2, 1);

            Assert.That(m_Sink.Kinds[m_Sink.Count - 1], Is.EqualTo(EventKind.LevelWon));
        }

        [Test]
        public void Tap_WinningMoveLeavesNoMoves_DoesNotEmitNoMoves()
        {
            Start(k_WinLevel);

            Taps(0, 2, 1, 0, 2, 1);

            Assert.That(m_Sink.CountOf(EventKind.NoMoves), Is.EqualTo(0));
        }

        [Test]
        public void Tap_AfterWin_EmitsNothing()
        {
            Start(k_WinLevel);
            Taps(0, 2, 1, 0, 2, 1);
            m_Sink.Clear();

            Taps(0, 1, 2, -1);

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Undo_AfterWin_EmitsNothing()
        {
            Start(k_WinLevel);
            Taps(0, 2, 1, 0, 2, 1);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void UseExtraTube_AfterWin_EmitsNothing()
        {
            Start(k_WinLevel);
            Taps(0, 2, 1, 0, 2, 1);
            m_Sink.Clear();

            m_Session.UseExtraTube();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        // NoMoves / MovesRestored

        [Test]
        public void Tap_MoveThatLeavesNoMoves_EmitsNoMovesAfterMove()
        {
            Start(k_StuckAfterMoveLevel);
            m_Sink.Clear();

            Taps(1, 0);

            m_Sink.AssertSequence(EventKind.GroupLifted, EventKind.PalsMoved, EventKind.BoosterStateChanged, EventKind.NoMoves);
        }

        [Test]
        public void Tap_WhileStillStuck_DoesNotEmitNoMovesAgain()
        {
            Start(k_StuckAfterMoveLevel);
            Taps(1, 0);
            m_Sink.Clear();

            Taps(0, -1);

            Assert.That(m_Sink.CountOf(EventKind.NoMoves), Is.EqualTo(0));
        }

        [Test]
        public void Start_BoardWithMoves_DoesNotEmitMovesRestored()
        {
            Start(k_StuckAfterMoveLevel);

            Assert.That(m_Sink.CountOf(EventKind.MovesRestored), Is.EqualTo(0));
        }

        [Test]
        public void Undo_AfterMoveThatLeftNoMoves_EmitsMovesRestored()
        {
            Start(k_StuckAfterMoveLevel);
            Taps(1, 0);
            m_Sink.Clear();

            m_Session.Undo();

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.BoosterStateChanged, EventKind.MovesRestored);
        }

        // Undo

        [Test]
        public void Undo_AfterMove_EmitsUndoPalsMoved()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Last<PalsMovedMessage>().IsUndo, Is.True);
        }

        [Test]
        public void Undo_AfterMove_RestoresBoard()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);

            m_Session.Undo();

            Assert.That((m_Session.Board.GetCount(0), m_Session.Board.GetCount(1)), Is.EqualTo((2, 0)));
        }

        [Test]
        public void Undo_LastRecord_DisablesUndoInBoosterState()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanUndo, Is.False);
        }

        [Test]
        public void Undo_EmptyHistory_EmitsNothing()
        {
            Start("T4:RG|T4:");
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Undo_WithSelection_DropsSelectionBeforeUndoMove()
        {
            Start(k_StuckAfterMoveLevel);
            Taps(1, 0, 1);
            m_Sink.Clear();

            m_Session.Undo();

            m_Sink.AssertSequence(EventKind.GroupDropped, EventKind.PalsMoved, EventKind.BoosterStateChanged, EventKind.MovesRestored);
        }

        [Test]
        public void Undo_WithSelection_ClearsSelection()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);
            m_Session.Tap(1);

            m_Session.Undo();
            m_Sink.Clear();
            m_Session.Tap(1);

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Undo_AfterLockingMove_IsNoOp()
        {
            Start(k_WinLevel);
            Taps(0, 2, 1, 0);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Tap_LockingMove_DisablesUndoInBoosterState()
        {
            Start(k_WinLevel);
            Taps(0, 2);

            Taps(1, 0);

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanUndo, Is.False);
        }

        [Test]
        public void Undo_AfterLockingMove_LeavesLockedTubeLocked()
        {
            Start(k_WinLevel);
            Taps(0, 2, 1, 0);

            m_Session.Undo();

            Assert.That(m_Session.Board.IsLocked(0), Is.True);
        }

        // Extra tube

        [Test]
        public void UseExtraTube_Once_AddsOneTube()
        {
            Start("T4:RG|T4:");

            m_Session.UseExtraTube();

            Assert.That(m_Session.Board.TubeCount, Is.EqualTo(3));
        }

        [Test]
        public void UseExtraTube_Once_AddsReserveWithTargetCapacity()
        {
            Start("cap=5 T4:RG|T4:");

            m_Session.UseExtraTube();

            Assert.That((m_Session.Board.GetKind(2), m_Session.Board.GetCapacity(2)), Is.EqualTo((TubeKind.Reserve, 5)));
        }

        [Test]
        public void UseExtraTube_Once_PlacesTubeAtExtraSpot()
        {
            Start("extra=7,2 T4:RG|T4:");

            m_Session.UseExtraTube();

            TubeModel tube = GetBoard().GetTube(2);
            Assert.That((tube.X, tube.Y), Is.EqualTo((7f, 2f)));
        }

        [Test]
        public void UseExtraTube_Once_EmitsExtraTubeAddedThenBoosterState()
        {
            Start("T4:RG|T4:");
            m_Sink.Clear();

            m_Session.UseExtraTube();

            m_Sink.AssertSequence(EventKind.ExtraTubeAdded, EventKind.BoosterStateChanged);
        }

        [Test]
        public void UseExtraTube_Once_ReportsNewTubeId()
        {
            Start("T4:RG|T4:");

            m_Session.UseExtraTube();

            Assert.That(m_Sink.Last<ExtraTubeAddedMessage>().TubeId, Is.EqualTo(2));
        }

        [Test]
        public void UseExtraTube_Once_DisablesExtraInBoosterState()
        {
            Start("T4:RG|T4:");

            m_Session.UseExtraTube();

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanExtraTube, Is.False);
        }

        [Test]
        public void UseExtraTube_Twice_AddsOnlyOneTube()
        {
            Start("T4:RG|T4:");

            m_Session.UseExtraTube();
            m_Session.UseExtraTube();

            Assert.That(m_Session.Board.TubeCount, Is.EqualTo(3));
        }

        [Test]
        public void UseExtraTube_SecondCall_EmitsNothing()
        {
            Start("T4:RG|T4:");
            m_Session.UseExtraTube();
            m_Sink.Clear();

            m_Session.UseExtraTube();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void UseExtraTube_WithSelection_KeepsSelection()
        {
            Start("T4:RG|T4:");
            m_Session.Tap(0);
            m_Session.UseExtraTube();
            m_Sink.Clear();

            m_Session.Tap(2);

            Assert.That(m_Sink.Kinds[0], Is.EqualTo(EventKind.PalsMoved));
        }

        [Test]
        public void UseExtraTube_WithSelection_DoesNotDropGroup()
        {
            Start("T4:RG|T4:");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.UseExtraTube();

            Assert.That(m_Sink.CountOf(EventKind.GroupDropped), Is.EqualTo(0));
        }

        [Test]
        public void UseExtraTube_WithHistory_KeepsUndoAvailable()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);

            m_Session.UseExtraTube();

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanUndo, Is.True);
        }

        [Test]
        public void UseExtraTube_WithHistory_StillAllowsUndo()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);
            m_Session.UseExtraTube();
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Last<PalsMovedMessage>().IsUndo, Is.True);
        }

        [Test]
        public void UseExtraTube_WhenStuck_EmitsMovesRestored()
        {
            Start(k_StuckAtStartLevel);
            m_Sink.Clear();

            m_Session.UseExtraTube();

            m_Sink.AssertSequence(EventKind.ExtraTubeAdded, EventKind.BoosterStateChanged, EventKind.MovesRestored);
        }

        [Test]
        public void UseExtraTube_WhenNotStuck_DoesNotEmitMovesRestored()
        {
            Start("T4:RG|T4:");
            m_Sink.Clear();

            m_Session.UseExtraTube();

            Assert.That(m_Sink.CountOf(EventKind.MovesRestored), Is.EqualTo(0));
        }

        [Test]
        public void UseExtraTube_NewTube_AcceptsPals()
        {
            Start(k_StuckAtStartLevel);
            m_Session.UseExtraTube();

            Taps(0, 2);

            Assert.That(m_Session.Board.GetCount(2), Is.EqualTo(1));
        }
    }
}
