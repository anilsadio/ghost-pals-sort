using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;

namespace GhostPalsSort.Logic.Tests
{
    // Hot logic paths must not touch the GC heap. Each test warms the path once (lazy init, JIT), then measures.
    [TestFixture]
    public sealed class ZeroAllocationTests
    {
        private const string k_Board = "T4:RG|T4:GR|T4:";

        private static GameSession StartSession()
        {
            var session = new GameSession(NullGameEventSink.Instance, new FakeInventoryService());
            session.Start(LevelDataFactory.Parse(k_Board), 0, true);
            return session;
        }

        [Test]
        public void Tap_LiftThenDeselect_DoesNotAllocate()
        {
            GameSession session = StartSession();
            session.Tap(0);
            session.Tap(0);

            Assert.That(() =>
            {
                session.Tap(0);
                session.Tap(0);
            }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Tap_LiftThenMove_DoesNotAllocate()
        {
            GameSession warm = StartSession();
            warm.Tap(0);
            warm.Tap(2);
            GameSession session = StartSession();

            Assert.That(() =>
            {
                session.Tap(0);
                session.Tap(2);
            }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void IsValidTarget_OnPreparedBoard_DoesNotAllocate()
        {
            BoardModel board = TestBoards.Build(k_Board);
            TubeModel src = board.GetTube(0);
            TubeModel dst = board.GetTube(2);
            MoveRules.IsValidTarget(src, dst, PalColor.Green);

            Assert.That(() => { _ = MoveRules.IsValidTarget(src, dst, PalColor.Green); }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void GetTopGroup_OnPreparedBoard_DoesNotAllocate()
        {
            BoardModel board = TestBoards.Build(k_Board);
            TubeModel tube = board.GetTube(0);
            MoveRules.GetTopGroup(tube);

            Assert.That(() => { _ = MoveRules.GetTopGroup(tube); }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void HasAnyMove_OnPreparedBoard_DoesNotAllocate()
        {
            BoardModel board = TestBoards.Build(k_Board);
            MoveFinder.HasAnyMove(board);

            Assert.That(() => { _ = MoveFinder.HasAnyMove(board); }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void CanLock_FullSingleColorTube_DoesNotAllocate()
        {
            BoardModel board = TestBoards.Build("T4:RRRR|T4:GG|T4:GG");
            TubeModel tube = board.GetTube(0);
            MoveRules.CanLock(tube, board);

            Assert.That(() => { _ = MoveRules.CanLock(tube, board); }, Is.Not.AllocatingGCMemory());
        }
    }
}
