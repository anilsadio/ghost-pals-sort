using System;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Flow;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace GhostPalsSort.App.Flow
{
    /// <summary>Runs the no-move grace period: publishes <see cref="LevelFailedMessage"/> when it elapses uncancelled.</summary>
    public sealed class FailTimerSystem : IInitializable, ITickable, IDisposable
    {
        private readonly FailTimer m_Timer = new FailTimer();
        private readonly FlowConfig m_Flow;
        private readonly IPublisher<LevelFailedMessage> m_FailedPublisher;
        private readonly ISubscriber<NoMovesMessage> m_NoMoves;
        private readonly ISubscriber<MovesRestoredMessage> m_MovesRestored;
        private readonly ISubscriber<LevelStartedMessage> m_LevelStarted;
        private readonly ISubscriber<LevelWonMessage> m_LevelWon;
        private readonly ISubscriber<LevelFailedMessage> m_LevelFailed;
        private IDisposable m_Subscriptions;

        public FailTimerSystem(
            FlowConfig flow,
            IPublisher<LevelFailedMessage> failedPublisher,
            ISubscriber<NoMovesMessage> noMoves,
            ISubscriber<MovesRestoredMessage> movesRestored,
            ISubscriber<LevelStartedMessage> levelStarted,
            ISubscriber<LevelWonMessage> levelWon,
            ISubscriber<LevelFailedMessage> levelFailed)
        {
            m_Flow = flow;
            m_FailedPublisher = failedPublisher;
            m_NoMoves = noMoves;
            m_MovesRestored = movesRestored;
            m_LevelStarted = levelStarted;
            m_LevelWon = levelWon;
            m_LevelFailed = levelFailed;
        }

        public void Initialize()
        {
            DisposableBagBuilder bag = DisposableBag.CreateBuilder();
            m_NoMoves.Subscribe(_ => m_Timer.Begin(m_Flow.FailGraceSeconds)).AddTo(bag);
            m_MovesRestored.Subscribe(_ => m_Timer.Cancel()).AddTo(bag);
            m_LevelStarted.Subscribe(_ => m_Timer.Cancel()).AddTo(bag);
            m_LevelWon.Subscribe(_ => m_Timer.Cancel()).AddTo(bag);
            // A fail from elsewhere (the debug shortcut) ends the grace too, so it does not fail twice.
            m_LevelFailed.Subscribe(_ => m_Timer.Cancel()).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        void ITickable.Tick()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (m_Timer.Tick(deltaTime))
            {
                m_FailedPublisher.Publish(new LevelFailedMessage());
            }
        }

        public void Dispose()
        {
            m_Subscriptions?.Dispose();
        }
    }
}
