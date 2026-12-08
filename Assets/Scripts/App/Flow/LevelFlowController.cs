using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Flow;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Logic.Session;
using MessagePipe;
using VContainer.Unity;

namespace GhostPalsSort.App.Flow
{
    /// <summary>
    /// Starts levels and follows their lifecycle through <see cref="LevelFlowStateMachine"/>. Where to start comes
    /// from <see cref="ILevelStartOverride"/> or the saved progress; what is current and what comes next is the
    /// <see cref="ICurrentLevel"/> strategy.
    /// </summary>
    public sealed class LevelFlowController : IInitializable, IStartable, ILevelFlow, ILevelDebugNavigation, IDisposable
    {
        private readonly IGameSession m_Session;
        private readonly ILevelCatalog m_Catalog;
        private readonly ILevelStartOverride m_StartOverride;
        private readonly LevelProgressService m_Progress;
        private readonly ISubscriber<NoMovesMessage> m_NoMoves;
        private readonly ISubscriber<MovesRestoredMessage> m_MovesRestored;
        private readonly ISubscriber<LevelFailedMessage> m_LevelFailed;
        private readonly ISubscriber<LevelWonMessage> m_LevelWon;
        private readonly ISubscriber<WinPresentationDoneMessage> m_WinPresentationDone;
        private readonly IPublisher<MovesRestoredMessage> m_MovesRestoredPublisher;
        private readonly IPublisher<LevelWonMessage> m_LevelWonPublisher;
        private readonly IPublisher<LevelFailedMessage> m_LevelFailedPublisher;
        private readonly IPublisher<LevelCompleteReadyMessage> m_LevelCompleteReadyPublisher;
        private readonly LevelLoop m_Loop;
        private readonly OnboardingChain m_Chain;
        private readonly LevelRewardLedger m_Ledger;
        private readonly LevelFlowStateMachine m_State = new LevelFlowStateMachine();
        private ICurrentLevel m_Current;
        private IDisposable m_Subscriptions;

        public LevelFlowController(
            IGameSession session,
            ILevelCatalog catalog,
            ILevelStartOverride startOverride,
            LevelProgressService progress,
            ISubscriber<NoMovesMessage> noMoves,
            ISubscriber<MovesRestoredMessage> movesRestored,
            ISubscriber<LevelFailedMessage> levelFailed,
            ISubscriber<LevelWonMessage> levelWon,
            ISubscriber<WinPresentationDoneMessage> winPresentationDone,
            IPublisher<MovesRestoredMessage> movesRestoredPublisher,
            IPublisher<LevelWonMessage> levelWonPublisher,
            IPublisher<LevelFailedMessage> levelFailedPublisher,
            IPublisher<LevelCompleteReadyMessage> levelCompleteReadyPublisher,
            LevelLoop loop,
            OnboardingChain chain,
            LevelRewardLedger ledger)
        {
            m_Session = session;
            m_Catalog = catalog;
            m_StartOverride = startOverride;
            m_Progress = progress;
            m_NoMoves = noMoves;
            m_MovesRestored = movesRestored;
            m_LevelFailed = levelFailed;
            m_LevelWon = levelWon;
            m_WinPresentationDone = winPresentationDone;
            m_MovesRestoredPublisher = movesRestoredPublisher;
            m_LevelWonPublisher = levelWonPublisher;
            m_LevelFailedPublisher = levelFailedPublisher;
            m_LevelCompleteReadyPublisher = levelCompleteReadyPublisher;
            m_Loop = loop;
            m_Chain = chain;
            m_Ledger = ledger;
        }

        public LevelFlowState State => m_State.State;

        public void Initialize()
        {
            DisposableBagBuilder bag = DisposableBag.CreateBuilder();
            m_NoMoves.Subscribe(_ => m_State.TryEnter(LevelFlowState.FailGrace)).AddTo(bag);
            m_MovesRestored.Subscribe(_ => m_State.TryEnter(LevelFlowState.Playing)).AddTo(bag);
            m_LevelFailed.Subscribe(_ => m_State.TryEnter(LevelFlowState.FailPopup)).AddTo(bag);
            m_LevelWon.Subscribe(_ => m_State.TryEnter(LevelFlowState.WinPresenting)).AddTo(bag);
            m_WinPresentationDone.Subscribe(_ => OnWinPresentationDone()).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        public void Start()
        {
            Begin(m_StartOverride.TryTake(out LevelStartRequest request)
                ? request
                : LevelStartRequest.Roster(m_Progress.Current));
        }

        public void Next()
        {
            Begin(m_Current.NextRequest(m_Progress));
        }

        public void Restart()
        {
            LoadCurrent();
        }

        // Raw level index: past the roster it plays the looped slot.
        public void Load(int index)
        {
            Begin(LevelStartRequest.Roster(index));
        }

        // The board is left as it is; the win runs the usual presentation and popup path (and saves progress).
        public void ForceWin()
        {
            if (m_State.State == LevelFlowState.FailGrace)
            {
                m_MovesRestoredPublisher.Publish(new MovesRestoredMessage());
            }

            if (m_State.State == LevelFlowState.Playing)
            {
                m_LevelWonPublisher.Publish(new LevelWonMessage(m_Current.Index));
            }
        }

        public void ForceFail()
        {
            if (m_State.TryEnter(LevelFlowState.FailGrace) || m_State.State == LevelFlowState.FailGrace)
            {
                m_LevelFailedPublisher.Publish(new LevelFailedMessage());
            }
        }

        public void Dispose()
        {
            m_Subscriptions?.Dispose();
        }

        private void Begin(LevelStartRequest request)
        {
            if (request.IsPinned)
            {
                m_Current = new PinnedLevel(request.PinnedLevel);
            }
            else
            {
                m_Progress.Begin(request.RosterIndex);
                m_Current = new RosterLevel(m_Catalog, m_Loop, m_Progress.Current);
            }

            LoadCurrent();
        }

        private void LoadCurrent()
        {
            m_State.TryEnter(LevelFlowState.Loading);

            // Playing before Start: Start may publish NoMoves at once, and Loading -> FailGrace is not allowed.
            m_State.TryEnter(LevelFlowState.Playing);
            m_Session.Start(m_Current.Data, m_Current.Index, m_Current.BoostersUnlocked);
        }

        private void OnWinPresentationDone()
        {
            if (!m_State.TryEnter(LevelFlowState.WinPopup))
            {
                return;
            }

            if (!m_Current.SavesProgress)
            {
                m_LevelCompleteReadyPublisher.Publish(new LevelCompleteReadyMessage());
                return;
            }

            m_Progress.RecordWin();
            m_Ledger.Grant(m_Current.Slot);
            if (m_Chain.SkipsWinPopup(m_Current.Index))
            {
                Next();
                return;
            }

            m_LevelCompleteReadyPublisher.Publish(new LevelCompleteReadyMessage());
        }
    }
}
