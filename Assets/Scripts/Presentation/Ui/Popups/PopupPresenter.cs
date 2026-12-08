using System;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Events;
using MessagePipe;
using VContainer.Unity;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    // The one place that decides which popup opens when. Settings closes before an end screen opens.
    public sealed class PopupPresenter : IInitializable, IDisposable
    {
        private readonly IPopupService m_Popups;
        private readonly FlowConfig m_Flow;
        private readonly UnlockPopupGate m_UnlockGate;
        private readonly ISubscriber<LevelStartedMessage> m_LevelStarted;
        private readonly ISubscriber<LevelWonMessage> m_LevelWon;
        private readonly ISubscriber<WinPresentationDoneMessage> m_WinPresentationDone;
        private readonly ISubscriber<LevelFailedMessage> m_LevelFailed;
        private IDisposable m_Subscriptions;

        public PopupPresenter(
            IPopupService popups,
            FlowConfig flow,
            UnlockPopupGate unlockGate,
            ISubscriber<LevelStartedMessage> levelStarted,
            ISubscriber<LevelWonMessage> levelWon,
            ISubscriber<WinPresentationDoneMessage> winPresentationDone,
            ISubscriber<LevelFailedMessage> levelFailed)
        {
            m_Popups = popups;
            m_Flow = flow;
            m_UnlockGate = unlockGate;
            m_LevelStarted = levelStarted;
            m_LevelWon = levelWon;
            m_WinPresentationDone = winPresentationDone;
            m_LevelFailed = levelFailed;
        }

        public void Initialize()
        {
            DisposableBagBuilder bag = DisposableBag.CreateBuilder();
            m_LevelStarted.Subscribe(OnLevelStarted).AddTo(bag);
            m_LevelWon.Subscribe(OnLevelWon).AddTo(bag);
            m_WinPresentationDone.Subscribe(OnWinPresentationDone).AddTo(bag);
            m_LevelFailed.Subscribe(OnLevelFailed).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        public void Dispose()
        {
            m_Subscriptions?.Dispose();
        }

        private void OnLevelStarted(LevelStartedMessage message)
        {
            m_Popups.CloseAll();
            if (m_UnlockGate.TryTake(message.LevelIndex, out UnlockMilestone milestone))
            {
                NewItemUnlockedPopup popup = m_Popups.Show<NewItemUnlockedPopup>(m_Flow.PopupDelay);
                if (popup != null)
                {
                    popup.Setup(milestone);
                }
            }
        }

        private void OnLevelWon(LevelWonMessage message)
        {
            m_Popups.Close<SettingsPopup>();
        }

        private void OnWinPresentationDone(WinPresentationDoneMessage message)
        {
            m_Popups.Show<LevelCompletePopup>(m_Flow.PopupDelay);
        }

        private void OnLevelFailed(LevelFailedMessage message)
        {
            m_Popups.Close<SettingsPopup>();
            m_Popups.Show<NoMovesPopup>();
        }
    }
}
