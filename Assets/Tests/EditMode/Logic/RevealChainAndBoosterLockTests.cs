using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class RevealChainAndBoosterLockTests
    {
        private const string k_Level = "T4:RRGG|T4:GGRR|T4:";

        private RecordingEventSink m_Sink;

        [SetUp]
        public void SetUp()
        {
            m_Sink = new RecordingEventSink();
        }

        // Reveal chain (GDD 5.7.1 v1.2)

        [Test]
        public void Build_HiddenSameColorBelowTopMystery_RevealsBothAtStart()
        {
            BoardModel board = TestBoards.Build("T4:G?R?R");

            Assert.That((board.GetTube(0).PeekAt(1).IsHidden, board.GetTube(0).PeekAt(2).IsHidden), Is.EqualTo((false, false)));
        }

        [Test]
        public void Apply_RevealedPalHasSameColorHiddenBelow_RevealsBoth()
        {
            BoardModel board = TestBoards.Build("T4:?G?R?RB|T4:");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            TubeModel source = board.GetTube(0);
            Assert.That((source.PeekAt(2).IsHidden, source.PeekAt(1).IsHidden, source.PeekAt(0).IsHidden), Is.EqualTo((false, false, true)));
        }

        [Test]
        public void Apply_RevealChain_EmitsOneRevealPerPal()
        {
            BoardModel board = TestBoards.Build("T4:?G?R?RB|T4:");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(m_Sink.CountOf(EventKind.PalRevealed), Is.EqualTo(2));
        }

        [Test]
        public void Apply_HiddenBelowHasOtherColor_StaysHidden()
        {
            BoardModel board = TestBoards.Build("T4:?G?RB|T4:");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(board.GetTube(0).PeekAt(0).IsHidden, Is.True);
        }

        [Test]
        public void Apply_RevealChain_MakesWholeChainOneGroup()
        {
            BoardModel board = TestBoards.Build("T4:?G?R?RB|T4:");

            MoveExecutor.Apply(board, 0, 1, m_Sink);

            Assert.That(MoveRules.GetTopGroup(board.GetTube(0)).Count, Is.EqualTo(2));
        }

        // Booster lock (GDD 5.6 v1.2)

        [Test]
        public void Reset_Locked_CannotUseExtraTube()
        {
            var state = new BoosterState();

            state.Reset(false);

            Assert.That((state.Unlocked, state.CanExtraTube), Is.EqualTo((false, false)));
        }

        [Test]
        public void Start_BoostersLocked_EmitsLockedState()
        {
            var session = new GameSession(m_Sink, new FakeInventoryService());

            session.Start(LevelDataFactory.Parse(k_Level), 0, false);

            BoosterStateChangedMessage message = m_Sink.Last<BoosterStateChangedMessage>();
            Assert.That((message.Unlocked, message.CanUndo, message.CanExtraTube), Is.EqualTo((false, false, false)));
        }

        [Test]
        public void UseExtraTube_BoostersLocked_DoesNothing()
        {
            var session = new GameSession(m_Sink, new FakeInventoryService());
            session.Start(LevelDataFactory.Parse(k_Level), 0, false);

            session.UseExtraTube();

            Assert.That(session.Board.TubeCount, Is.EqualTo(3));
        }

        [Test]
        public void Undo_BoostersLocked_DoesNothing()
        {
            var session = new GameSession(m_Sink, new FakeInventoryService());
            session.Start(LevelDataFactory.Parse(k_Level), 0, false);
            session.Tap(0);
            session.Tap(2);

            session.Undo();

            Assert.That(session.Board.GetCount(2), Is.EqualTo(2));
        }

        [Test]
        public void Start_DefaultUnlocked_KeepsBoostersAvailable()
        {
            var session = new GameSession(m_Sink, new FakeInventoryService());

            session.Start(LevelDataFactory.Parse(k_Level), 0, true);

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().Unlocked, Is.True);
        }
    }
}
