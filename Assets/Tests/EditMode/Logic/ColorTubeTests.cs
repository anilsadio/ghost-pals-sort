using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class ColorTubeTests
    {
        // Two colors, cap 2. Tubes: 0 = color tube (Red), 1 = [R,G], 2 = [G,R], 3 = empty.
        private const string k_Level = "T2@R:|T2:RG|T2:GR|T2:";

        private RecordingEventSink m_Sink;

        [SetUp]
        public void SetUp()
        {
            m_Sink = new RecordingEventSink();
        }

        [Test]
        public void Apply_FillingColorTubeWithItsColor_Locks()
        {
            BoardModel board = TestBoards.Build("T4@R:RRR|T4:R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(board.GetTube(0).IsLocked, Is.True);
        }

        [Test]
        public void Apply_LockingColorTube_EmitsTubeLockedWithBoundColor()
        {
            BoardModel board = TestBoards.Build("T4@R:RRR|T4:R");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(m_Sink.Last<TubeLockedMessage>().Color, Is.EqualTo(PalColor.Red));
        }

        [Test]
        public void IsValidTarget_ColorTubeWithOtherColor_ReturnsTrue()
        {
            BoardModel board = TestBoards.Build("T4@R:|T4:GG");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(1), board.GetTube(0), PalColor.Green), Is.True);
        }

        [Test]
        public void IsValidTarget_ColorTubeHoldingOtherColorOnTop_AcceptsThatColor()
        {
            BoardModel board = TestBoards.Build("T4@R:G|T4:GG");

            Assert.That(MoveRules.IsValidTarget(board.GetTube(1), board.GetTube(0), PalColor.Green), Is.True);
        }

        [Test]
        public void Apply_FillingColorTubeWithOtherColor_DoesNotLock()
        {
            BoardModel board = TestBoards.Build("T4@R:GGG|T4:G");

            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(board.GetTube(0).IsLocked, Is.False);
        }

        [Test]
        public void Apply_ColorTubeFilledWithOtherColor_StaysSelectable()
        {
            BoardModel board = TestBoards.Build("T4@R:GGG|T4:G");
            MoveExecutor.Apply(board, 1, 0, m_Sink);

            Assert.That(MoveRules.GetTopGroup(board.GetTube(0)).Count, Is.EqualTo(4));
        }

        [Test]
        public void Apply_NormalTargetFilledWithColorThatOwnsColorTube_DoesNotLock()
        {
            BoardModel board = TestBoards.Build("T4:GR|T4:RRR|T4@R:");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(outcome.Locked, Is.False);
        }

        [Test]
        public void Apply_NormalTargetFilledWithColorThatOwnsColorTube_StaysSelectable()
        {
            BoardModel board = TestBoards.Build("T4:GR|T4:RRR|T4@R:");
            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(MoveRules.GetTopGroup(board.GetTube(1)).IsValid, Is.True);
        }

        [Test]
        public void Apply_NormalTargetFilledWithColorOfOtherColorTube_StillLocks()
        {
            BoardModel board = TestBoards.Build("T4:GR|T4:RRR|T4@B:");

            MoveOutcome outcome = MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(outcome.Locked, Is.True);
        }

        // Level flow

        [Test]
        public void Tap_ColorFilledInNormalTarget_DoesNotLockOrWin()
        {
            var session = new GameSession(m_Sink, new FakeInventoryService());
            session.Start(LevelDataFactory.Parse(k_Level), 0, true);

            for (int tap = 0; tap < 6; tap++)
            {
                session.Tap(new[] { 2, 3, 1, 0, 1, 3 }[tap]);
            }

            Assert.That((session.Board.IsLocked(3), session.IsFinished), Is.EqualTo((false, false)));
        }

        [Test]
        public void Tap_RedLockedInColorTubeOnly_DoesNotWinYet()
        {
            var session = new GameSession(m_Sink, new FakeInventoryService());
            session.Start(LevelDataFactory.Parse(k_Level), 0, true);

            Tap(session, 2, 0, 1, 3, 1, 0);

            Assert.That((session.Board.IsLocked(0), session.IsFinished), Is.EqualTo((true, false)));
        }

        [Test]
        public void Tap_LockingColorTubeAndRemainingColor_WinsLevel()
        {
            var session = new GameSession(m_Sink, new FakeInventoryService());
            session.Start(LevelDataFactory.Parse(k_Level), 0, true);

            Tap(session, 2, 0, 1, 3, 1, 0, 2, 3);

            Assert.That(session.IsFinished, Is.True);
        }

        private static void Tap(GameSession session, params int[] tubes)
        {
            for (int index = 0; index < tubes.Length; index++)
            {
                session.Tap(tubes[index]);
            }
        }
    }
}
