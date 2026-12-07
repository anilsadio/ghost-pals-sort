using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Session;
using MessagePipe;
using VContainer.Unity;

namespace GhostPalsSort.App.Flow
{
    /// <summary>Keeps input blocked while a win animation or a popup is up, and frees it when a level starts.</summary>
    public sealed class PopupInputBlocker : IInitializable, IDisposable
    {
        private const InputBlockReason k_AllFlowReasons = InputBlockReason.Popup | InputBlockReason.WinPresenting;

        private readonly IInputGate m_Gate;
        private readonly ISubscriber<LevelStartedMessage> m_LevelStarted;
        private readonly ISubscriber<LevelWonMessage> m_LevelWon;
        private readonly ISubscriber<WinPresentationDoneMessage> m_WinPresentationDone;
        private readonly ISubscriber<LevelFailedMessage> m_LevelFailed;
        private IDisposable m_Subscriptions;

        public PopupInputBlocker(
            IInputGate gate,
            ISubscriber<LevelStartedMessage> levelStarted,
            ISubscriber<LevelWonMessage> levelWon,
            ISubscriber<WinPresentationDoneMessage> winPresentationDone,
            ISubscriber<LevelFailedMessage> levelFailed)
        {
            m_Gate = gate;
            m_LevelStarted = levelStarted;
            m_LevelWon = levelWon;
            m_WinPresentationDone = winPresentationDone;
            m_LevelFailed = levelFailed;
        }

        public void Initialize()
        {
            DisposableBagBuilder bag = DisposableBag.CreateBuilder();
            m_LevelStarted.Subscribe(_ => m_Gate.Unblock(k_AllFlowReasons)).AddTo(bag);
            m_LevelWon.Subscribe(_ => m_Gate.Block(InputBlockReason.WinPresenting)).AddTo(bag);
            m_WinPresentationDone.Subscribe(_ => m_Gate.Block(InputBlockReason.Popup)).AddTo(bag);
            m_LevelFailed.Subscribe(_ => m_Gate.Block(InputBlockReason.Popup)).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        public void Dispose()
        {
            m_Subscriptions?.Dispose();
        }
    }
}
