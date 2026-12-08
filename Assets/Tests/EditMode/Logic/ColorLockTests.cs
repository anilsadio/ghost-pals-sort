using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Validation;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    // A full one-color tube locks at once only when the rest of its color can still fill other tubes that accept it.
    // The color counts as locked (LockedColorCount) when its last tube locks.
    [TestFixture]
    public sealed class ColorLockTests
    {
        // 6 yellows, targets 4 and 6: filling the 4-tube leaves 2 yellows, which no other tube takes exactly.
        private const string k_SixYellows = "T4:YYY|T6:YY|T4:Y";

        // 10 yellows over a 4-tube one short and a 6-tube one short, plus two blue pairs topped by the last yellows.
        private const string k_TenYellows = "T4:YYY|T6:YYYYY|T4:BBY|T4:BBY";

        private RecordingEventSink m_Sink;

        [SetUp]
        public void SetUp()
        {
            m_Sink = new RecordingEventSink();
        }

        private MoveOutcome Move(BoardModel board, int src, int dst)
        {
            return MoveExecutor.Apply(board, src, dst, m_Sink);
        }

        [Test]
        public void ColorTotal_CountsContentsMysteryAndGiverQueue()
        {
            BoardModel board = TestBoards.Build("T4:?YY|T4:Y|G1:queue=YR");

            Assert.That((board.ColorTotal(PalColor.Yellow), board.ColorTotal(PalColor.Red)), Is.EqualTo((4, 1)));
        }

        [Test]
        public void Apply_FourTubeFillsWithTwoYellowsLeft_DoesNotLock()
        {
            BoardModel board = TestBoards.Build(k_SixYellows);

            MoveOutcome outcome = Move(board, 2, 0);

            Assert.That((outcome.Locked, board.GetTube(0).IsLocked, m_Sink.CountOf(EventKind.TubeLocked)), Is.EqualTo((false, false, 0)));
        }

        [Test]
        public void CanLock_FullTubeWhoseRestFitsNoTube_IsFalse()
        {
            BoardModel board = TestBoards.Build("T4:YYYY|T6:YY");

            Assert.That(MoveRules.CanLock(board.GetTube(0), board), Is.False);
        }

        [Test]
        public void Apply_SixTubeFillsWithEveryYellow_LocksAndCountsTheColor()
        {
            BoardModel board = TestBoards.Build("T4:|T6:YYYYY|T4:Y");

            Move(board, 2, 1);

            Assert.That((board.GetTube(1).IsLocked, board.LockedColorCount, board.IsSolved), Is.EqualTo((true, 1, true)));
        }

        [Test]
        public void Apply_FourTubeFillsWithSixLeftForTheSixTube_LocksAtOnce()
        {
            BoardModel board = TestBoards.Build(k_TenYellows);

            MoveOutcome outcome = Move(board, 2, 0);

            Assert.That((outcome.Locked, board.GetTube(0).IsLocked, m_Sink.CountOf(EventKind.TubeLocked)), Is.EqualTo((true, true, 1)));
        }

        [Test]
        public void Apply_FirstTubeOfSplitColorLocks_LeavesLockedColorCountUnchanged()
        {
            BoardModel board = TestBoards.Build(k_TenYellows);

            Move(board, 2, 0);

            Assert.That((board.LockedColorCount, board.IsColorLocked(PalColor.Yellow)), Is.EqualTo((0, false)));
        }

        [Test]
        public void Apply_LastTubeOfSplitColorLocks_CountsTheColorOnce()
        {
            BoardModel board = TestBoards.Build(k_TenYellows);

            Move(board, 2, 0);
            Move(board, 3, 1);

            Assert.That((board.GetTube(1).IsLocked, board.LockedColorCount, board.IsSolved), Is.EqualTo((true, 1, false)));
        }

        [Test]
        public void Apply_SplitColorThenLastColor_SolvesTheBoard()
        {
            BoardModel board = TestBoards.Build(k_TenYellows);

            Move(board, 2, 0);
            Move(board, 3, 1);
            Move(board, 3, 2);

            Assert.That((board.LockedColorCount, board.IsSolved), Is.EqualTo((2, true)));
        }

        [Test]
        public void Apply_EachLockOfSplitColor_EmitsOneLockMessageForTheDestination()
        {
            BoardModel board = TestBoards.Build(k_TenYellows);

            Move(board, 2, 0);
            Move(board, 3, 1);

            var locks = m_Sink.OfType<Events.TubeLockedMessage>();
            Assert.That((locks.Count, locks[0].TubeId, locks[1].TubeId), Is.EqualTo((2, 0, 1)));
        }

        [Test]
        public void Apply_FirstLockOfSplitColor_IsIrreversible()
        {
            BoardModel board = TestBoards.Build(k_TenYellows);

            MoveOutcome outcome = Move(board, 2, 0);

            Assert.That(outcome.Irreversible, Is.True);
        }

        [Test]
        public void Apply_SplitColor_OpensItsCoverOnTheFirstLockOnly()
        {
            BoardModel board = TestBoards.Build("T4:YYY|T6:YYYYY|T4:Y|T4:Y|T4C(Y):BBBB");

            Move(board, 2, 0);
            bool openAfterFirst = !board.GetTube(4).IsCovered;
            Move(board, 3, 1);

            Assert.That((openAfterFirst, m_Sink.CountOf(EventKind.CoverOpened)), Is.EqualTo((true, 1)));
        }

        [Test]
        public void Apply_YellowInReserveWithSixLeftForTheSixTube_StillLocks()
        {
            BoardModel board = TestBoards.Build("cap=4 T4:YYY|T6:YYYYY|T4:BBY|R1:Y|T4:BB");

            Move(board, 2, 0);

            Assert.That((board.GetTube(0).IsLocked, board.LockedColorCount), Is.EqualTo((true, 0)));
        }

        [Test]
        public void Apply_YellowInReserveWithTwoLeft_DoesNotLock()
        {
            BoardModel board = TestBoards.Build("cap=4 T4:YYY|T6:Y|T4:Y|R1:Y");

            Move(board, 2, 0);

            Assert.That(board.GetTube(0).IsLocked, Is.False);
        }

        [Test]
        public void Apply_RestFitsOnlyAReserve_DoesNotLock()
        {
            BoardModel board = TestBoards.Build("cap=4 T4:YYY|R3:YYY|T4:Y");

            Move(board, 2, 0);

            Assert.That(board.GetTube(0).IsLocked, Is.False);
        }

        [Test]
        public void Apply_BoundColorWithRestInANormalTarget_DoesNotLock()
        {
            BoardModel board = TestBoards.Build("T4@R:RRR|T4:RRRR|T4:R");

            Move(board, 2, 0);

            Assert.That((board.GetTube(0).IsLocked, board.GetTube(1).IsLocked), Is.EqualTo((false, false)));
        }

        [Test]
        public void Apply_BoundColorFillingItsColorTube_Locks()
        {
            BoardModel board = TestBoards.Build("T4@R:RRR|T4:BBBR|T4:B");

            Move(board, 1, 0);

            Assert.That((board.GetTube(0).IsLocked, board.LockedColorCount), Is.EqualTo((true, 1)));
        }

        [Test]
        public void Apply_HiddenPalOfColorElsewhere_DoesNotLock()
        {
            BoardModel board = TestBoards.Build("T4:YYY|T4:?YRRR|T4:Y");

            Move(board, 2, 0);

            Assert.That(board.GetTube(0).IsLocked, Is.False);
        }

        [Test]
        public void Apply_MysteryPalAtBottomOfFilledTube_CountsByTrueColorAndReveals()
        {
            BoardModel board = TestBoards.Build("T4:?YY|T4:YY");

            Move(board, 1, 0);

            Assert.That((board.GetTube(0).IsLocked, board.GetTube(0).PeekAt(0).IsHidden), Is.EqualTo((true, false)));
        }

        // The rest check looks at one color only (intended): 10 yellows and 6 blues over targets 4/6/10 validate
        // (yellow 10, blue 6), but once yellow locks the 4-tube its last 6 need the 6-tube, which blue needs too.
        [Test]
        public void Session_YellowLocksTheFourTubeOfA4And6And10Level_LocksAndClearsHistory()
        {
            const string trap = "cap=4 T4:YYY|T6:BBBBBY|T10:YYYYYYB|R2:";
            LevelData level = LevelDataFactory.Parse(trap);
            var session = new GameSession(m_Sink, new FakeInventoryService());
            session.Start(level, 0, true);

            session.Tap(2);
            session.Tap(3);
            bool canUndoBefore = m_Sink.Last<BoosterStateChangedMessage>().CanUndo;
            session.Tap(1);
            session.Tap(0);

            Assert.That(
                (LevelValidator.Validate(level).IsValid, canUndoBefore, session.Board.IsLocked(0), m_Sink.Last<BoosterStateChangedMessage>().CanUndo, session.IsFinished),
                Is.EqualTo((true, true, true, false, false)));
        }

        [Test]
        public void Apply_TubeRefusedAtFill_StaysUnlockedWhenAnotherTubeOfTheColorLocksLater()
        {
            // 12 yellows, targets 6/4/4/4: a full 6-tube leaves 6, which the 4-tubes cannot take exactly; a full 4-tube
            // leaves 8 = 4 + 4 and locks. The refused 6-tube is not checked again.
            BoardModel board = TestBoards.Build("T6:YYYYY|T4:YYY|T4:YYY|T4:Y");

            Move(board, 3, 0);
            bool refused = !board.GetTube(0).IsLocked;
            Move(board, 2, 1);

            Assert.That((refused, board.GetTube(1).IsLocked, board.GetTube(0).IsLocked), Is.EqualTo((true, true, false)));
        }

        [Test]
        public void CanPlaceRest_WithHypotheticalPals_JudgesTheBoardAfterTheMove()
        {
            BoardModel board = TestBoards.Build(k_SixYellows);

            bool fourTube = board.CanPlaceRest(PalColor.Yellow, board.GetTube(0), 1);
            bool sixTubeShort = board.CanPlaceRest(PalColor.Yellow, board.GetTube(1), 1);
            bool sixTubeFull = board.CanPlaceRest(PalColor.Yellow, board.GetTube(1), 4);

            Assert.That((fourTube, sixTubeShort, sixTubeFull), Is.EqualTo((false, false, true)));
        }

        [Test]
        public void CanPlaceRest_RestOverTheBitsetLimit_IsFalse()
        {
            BoardModel board = TestBoards.Build("T4:" + new string('Y', 4) + "|R3:" + "|T4:" + "|G1:queue=" + new string('Y', 64));

            Assert.That(board.CanPlaceRest(PalColor.Yellow, board.GetTube(0), 0), Is.False);
        }

        [Test]
        public void Clone_KeepsColorTotalsAndLockedPals()
        {
            BoardModel source = TestBoards.Build(k_TenYellows);
            Move(source, 2, 0);

            BoardModel copy = source.Clone();

            Assert.That((copy.ColorTotal(PalColor.Yellow), copy.LockedPalsOf(PalColor.Yellow), copy.LockedColorCount), Is.EqualTo((10, 4, 0)));
        }

        [Test]
        public void Clone_LastLockOnClone_CountsTheColorOnlyOnTheClone()
        {
            BoardModel source = TestBoards.Build(k_TenYellows);
            Move(source, 2, 0);
            BoardModel copy = source.Clone();

            Move(copy, 3, 1);

            Assert.That((copy.LockedColorCount, source.LockedColorCount, source.GetTube(1).IsLocked), Is.EqualTo((1, 0, false)));
        }

        [Test]
        public void CopyStateFrom_KeepsColorTotalsAndLocks()
        {
            BoardModel source = TestBoards.Build(k_TenYellows);
            BoardModel copy = source.Clone();
            Move(source, 2, 0);
            Move(source, 3, 1);

            copy.CopyStateFrom(source);

            Assert.That((copy.ColorTotal(PalColor.Yellow), copy.LockedColorCount, copy.GetTube(1).IsLocked), Is.EqualTo((10, 1, true)));
        }
    }
}
