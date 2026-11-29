using System;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Flow;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace GhostPalsSort.App.Flow
{
    public sealed class FailTimerSystem : ITickable, IDisposable
    {
        private readonly FailTimer m_Timer = new FailTimer();
        private readonly GameFeelConfig m_GameFeel;
        private readonly IPublisher<LevelFailedMessage> m_FailedPublisher;
        private readonly IDisposable m_Subscriptions;

        private int m_LevelIndex;

        public FailTimerSystem(
            GameFeelConfig gameFeel,
            IPublisher<LevelFailedMessage> failedPublisher,
            ISubscriber<NoMovesMessage> noMoves,
            ISubscriber<MovesRestoredMessage> movesRestored,
            ISubscriber<LevelStartedMessage> levelStarted,
            ISubscriber<LevelWonMessage> levelWon)
        {
            m_GameFeel = gameFeel;
            m_FailedPublisher = failedPublisher;

            DisposableBagBuilder bag = DisposableBag.CreateBuilder();
            noMoves.Subscribe(OnNoMoves).AddTo(bag);
            movesRestored.Subscribe(OnMovesRestored).AddTo(bag);
            levelStarted.Subscribe(OnLevelStarted).AddTo(bag);
            levelWon.Subscribe(OnLevelWon).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        public void Tick()
        {
            if (m_Timer.Tick(Time.deltaTime))
            {
                m_FailedPublisher.Publish(new LevelFailedMessage(m_LevelIndex));
            }
        }

        public void Dispose()
        {
            m_Subscriptions.Dispose();
        }

        private void OnNoMoves(NoMovesMessage message)
        {
            m_Timer.Begin(m_GameFeel.FailGraceSeconds);
        }

        private void OnMovesRestored(MovesRestoredMessage message)
        {
            m_Timer.Cancel();
        }

        private void OnLevelStarted(LevelStartedMessage message)
        {
            m_LevelIndex = message.LevelIndex;
            m_Timer.Cancel();
        }

        private void OnLevelWon(LevelWonMessage message)
        {
            m_Timer.Cancel();
        }
    }
}
