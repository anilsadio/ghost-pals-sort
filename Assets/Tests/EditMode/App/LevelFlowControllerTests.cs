using GhostPalsSort.App.Flow;
using GhostPalsSort.App.Tests.Support;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Flow;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.App.Tests
{
    [TestFixture]
    public sealed class LevelFlowControllerTests
    {
        private const int k_LevelCount = 5;
        private const int k_FirstBoosterIndex = 3;

        private MessageChannel<NoMovesMessage> m_NoMoves;
        private MessageChannel<MovesRestoredMessage> m_MovesRestored;
        private MessageChannel<LevelFailedMessage> m_LevelFailed;
        private MessageChannel<LevelWonMessage> m_LevelWon;
        private MessageChannel<WinPresentationDoneMessage> m_WinPresentationDone;
        private FakeGameSession m_Session;
        private FakeLevelCatalog m_Catalog;
        private FakeLevelStartOverride m_Override;
        private FakeSaveService m_Save;
        private LevelFlowController m_Controller;

        [SetUp]
        public void SetUp()
        {
            m_NoMoves = new MessageChannel<NoMovesMessage>();
            m_MovesRestored = new MessageChannel<MovesRestoredMessage>();
            m_LevelFailed = new MessageChannel<LevelFailedMessage>();
            m_LevelWon = new MessageChannel<LevelWonMessage>();
            m_WinPresentationDone = new MessageChannel<WinPresentationDoneMessage>();
            m_Session = new FakeGameSession();
            m_Catalog = new FakeLevelCatalog(k_LevelCount, k_FirstBoosterIndex);
            m_Override = new FakeLevelStartOverride();
            m_Save = new FakeSaveService();
        }

        [TearDown]
        public void TearDown()
        {
            m_Controller?.Dispose();
        }

        [Test]
        public void Start_WithoutOverride_StartsTheSavedLevel()
        {
            m_Save.LevelIndex = 2;

            StartFlow();

            Assert.That(m_Session.LastStart.Index, Is.EqualTo(2));
            Assert.That(m_Session.LastStart.Level, Is.SameAs(m_Catalog.Get(2)));
        }

        [Test]
        public void Start_WithRosterOverride_StartsTheOverrideIndex()
        {
            m_Save.LevelIndex = 1;
            m_Override.Set(LevelStartRequest.Roster(3));

            StartFlow();

            Assert.That(m_Session.LastStart.Index, Is.EqualTo(3));
        }

        [Test]
        public void Start_WithPinnedOverride_StartsThePinnedLevelOutsideTheRoster()
        {
            LevelData pinned = LevelDataFactory.Parse("cap=2 T2:RR|T2:");
            m_Override.Set(LevelStartRequest.Pinned(pinned));

            StartFlow();

            Assert.That(m_Session.LastStart.Level, Is.SameAs(pinned));
            Assert.That(m_Session.LastStart.Index, Is.EqualTo(-1));
            Assert.That(m_Session.LastStart.BoostersUnlocked, Is.True);
        }

        [Test]
        public void Start_BoostersFollowTheCatalog()
        {
            m_Save.LevelIndex = k_FirstBoosterIndex - 1;

            StartFlow();

            Assert.That(m_Session.LastStart.BoostersUnlocked, Is.False);
        }

        [Test]
        public void Start_WhenSessionReportsNoMovesWhileStarting_EndsInFailGrace()
        {
            m_Session.WhileStarting = () => m_NoMoves.Publish(new NoMovesMessage());

            StartFlow();

            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.FailGrace));
        }

        [Test]
        public void WinPresentationDone_SavesTheNextIndexOnce()
        {
            StartFlow();

            WinAndFinishPresentation();
            m_WinPresentationDone.Publish(new WinPresentationDoneMessage());

            Assert.That(m_Save.LevelIndex, Is.EqualTo(1));
            Assert.That(m_Save.WriteCount, Is.EqualTo(1));
        }

        [Test]
        public void Next_AfterWin_StartsTheFollowingLevelWithoutAdvancingTwice()
        {
            StartFlow();
            WinAndFinishPresentation();

            m_Controller.Next();

            Assert.That(m_Session.LastStart.Index, Is.EqualTo(1));
            Assert.That(m_Save.LevelIndex, Is.EqualTo(1));
            Assert.That(m_Save.WriteCount, Is.EqualTo(1));
        }

        [Test]
        public void Restart_AfterWin_ReplaysTheWonLevel()
        {
            StartFlow();
            WinAndFinishPresentation();

            m_Controller.Restart();

            Assert.That(m_Session.LastStart.Index, Is.EqualTo(0));
            Assert.That(m_Session.LastStart.Level, Is.SameAs(m_Catalog.Get(0)));
        }

        [Test]
        public void Next_AfterRestartedWin_StillAdvancesByOne()
        {
            StartFlow();
            WinAndFinishPresentation();
            m_Controller.Restart();
            WinAndFinishPresentation();

            m_Controller.Next();

            Assert.That(m_Session.LastStart.Index, Is.EqualTo(1));
        }

        [Test]
        public void Next_OnTheLastLevel_WrapsToTheFirst()
        {
            m_Save.LevelIndex = k_LevelCount - 1;
            StartFlow();
            WinAndFinishPresentation();

            m_Controller.Next();

            Assert.That(m_Session.LastStart.Index, Is.EqualTo(0));
        }

        [Test]
        public void WinPresentationDone_OnAPinnedLevel_DoesNotSave()
        {
            m_Override.Set(LevelStartRequest.Pinned(LevelDataFactory.Parse("cap=2 T2:RR|T2:")));
            StartFlow();

            WinAndFinishPresentation();

            Assert.That(m_Save.WriteCount, Is.EqualTo(0));
        }

        [Test]
        public void Next_FromAPinnedLevel_StartsTheFirstRosterLevel()
        {
            m_Save.LevelIndex = 3;
            m_Override.Set(LevelStartRequest.Pinned(LevelDataFactory.Parse("cap=2 T2:RR|T2:")));
            StartFlow();

            m_Controller.Next();

            Assert.That(m_Session.LastStart.Index, Is.EqualTo(0));
        }

        [Test]
        public void Load_StartsTheRequestedRosterLevel()
        {
            StartFlow();

            m_Controller.Load(4);

            Assert.That(m_Session.LastStart.Index, Is.EqualTo(4));
        }

        [Test]
        public void NoMoves_EntersFailGrace()
        {
            StartFlow();

            m_NoMoves.Publish(new NoMovesMessage());

            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.FailGrace));
        }

        [Test]
        public void MovesRestored_DuringFailGrace_ReturnsToPlaying()
        {
            StartFlow();
            m_NoMoves.Publish(new NoMovesMessage());

            m_MovesRestored.Publish(new MovesRestoredMessage());

            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.Playing));
        }

        [Test]
        public void LevelFailed_AfterGrace_EntersFailPopup()
        {
            StartFlow();
            m_NoMoves.Publish(new NoMovesMessage());

            m_LevelFailed.Publish(new LevelFailedMessage());

            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.FailPopup));
        }

        [Test]
        public void LevelWon_EntersWinPresenting()
        {
            StartFlow();

            m_LevelWon.Publish(new LevelWonMessage(0));

            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.WinPresenting));
        }

        [Test]
        public void WinPresentationDone_AfterAWin_EntersWinPopup()
        {
            StartFlow();
            m_LevelWon.Publish(new LevelWonMessage(0));

            m_WinPresentationDone.Publish(new WinPresentationDoneMessage());

            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.WinPopup));
        }

        [Test]
        public void Restart_DuringWinPresenting_ThenALateWinPresentationDone_DoesNotSave()
        {
            StartFlow();
            m_LevelWon.Publish(new LevelWonMessage(0));
            m_Controller.Restart();

            m_WinPresentationDone.Publish(new WinPresentationDoneMessage());

            Assert.That(m_Save.WriteCount, Is.EqualTo(0));
            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.Playing));
        }

        [Test]
        public void Load_DuringWinPresenting_ThenALateWinPresentationDone_DoesNotSave()
        {
            StartFlow();
            m_LevelWon.Publish(new LevelWonMessage(0));
            m_Controller.Load(2);

            m_WinPresentationDone.Publish(new WinPresentationDoneMessage());

            Assert.That(m_Save.WriteCount, Is.EqualTo(0));
        }

        [Test]
        public void Start_TakesTheOverrideOnceAndStartsExactlyOneLevel()
        {
            StartFlow();

            Assert.That(m_Override.TakeCount, Is.EqualTo(1));
            Assert.That(m_Session.Starts.Count, Is.EqualTo(1));
        }

        [Test]
        public void Restart_FromTheFailPopup_ReturnsToPlaying()
        {
            StartFlow();
            m_NoMoves.Publish(new NoMovesMessage());
            m_LevelFailed.Publish(new LevelFailedMessage());

            m_Controller.Restart();

            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.Playing));
        }

        [Test]
        public void IllegalEvents_AreIgnored()
        {
            StartFlow();

            m_LevelFailed.Publish(new LevelFailedMessage());
            m_WinPresentationDone.Publish(new WinPresentationDoneMessage());
            m_MovesRestored.Publish(new MovesRestoredMessage());

            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.Playing));
            Assert.That(m_Save.WriteCount, Is.EqualTo(0));
        }

        [Test]
        public void Dispose_StopsListening()
        {
            StartFlow();
            m_Controller.Dispose();

            m_NoMoves.Publish(new NoMovesMessage());

            Assert.That(m_NoMoves.SubscriberCount, Is.EqualTo(0));
            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.Playing));
        }

        [Test]
        public void ForceWin_WhilePlaying_GoesToWinPresenting()
        {
            StartFlow();

            m_Controller.ForceWin();

            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.WinPresenting));
            Assert.That(m_LevelWon.Published.Count, Is.EqualTo(1));
        }

        [Test]
        public void ForceWin_DuringFailGrace_RestoresMovesThenWins()
        {
            StartFlow();
            m_NoMoves.Publish(new NoMovesMessage());

            m_Controller.ForceWin();

            Assert.That(m_MovesRestored.Published.Count, Is.EqualTo(1));
            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.WinPresenting));
        }

        [Test]
        public void ForceFail_WhilePlaying_GoesToFailPopup()
        {
            StartFlow();

            m_Controller.ForceFail();

            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.FailPopup));
            Assert.That(m_LevelFailed.Published.Count, Is.EqualTo(1));
        }

        [Test]
        public void ForceShortcuts_OnceTheLevelIsOver_AreIgnored()
        {
            StartFlow();
            m_Controller.ForceFail();

            m_Controller.ForceWin();
            m_Controller.ForceFail();

            Assert.That(m_Controller.State, Is.EqualTo(LevelFlowState.FailPopup));
            Assert.That(m_LevelWon.Published, Is.Empty);
            Assert.That(m_LevelFailed.Published.Count, Is.EqualTo(1));
        }

        private void StartFlow()
        {
            m_Controller = new LevelFlowController(
                m_Session,
                m_Catalog,
                m_Override,
                new LevelProgressService(m_Catalog, m_Save),
                m_NoMoves,
                m_MovesRestored,
                m_LevelFailed,
                m_LevelWon,
                m_WinPresentationDone,
                m_MovesRestored,
                m_LevelWon,
                m_LevelFailed);
            m_Controller.Initialize();
            m_Controller.Start();
        }

        private void WinAndFinishPresentation()
        {
            m_LevelWon.Publish(new LevelWonMessage(0));
            m_WinPresentationDone.Publish(new WinPresentationDoneMessage());
        }
    }
}
