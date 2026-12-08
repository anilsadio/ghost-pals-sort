using System;
using GhostPalsSort.Logic.Events;
using MessagePipe;
using VContainer.Unity;

namespace GhostPalsSort.Presentation.Tutorial
{
    // Forwards game messages to the director. It subscribes in its constructor, not in Start, so the first
    // LevelStartedMessage (published while the level flow starts) is not missed.
    public sealed class TutorialMessageBridge : IStartable, IDisposable
    {
        private readonly IDisposable m_Subscriptions;

        public TutorialMessageBridge(
            TutorialDirector director,
            ISubscriber<LevelStartedMessage> levelStarted,
            ISubscriber<GroupLiftedMessage> groupLifted,
            ISubscriber<GroupDroppedMessage> groupDropped,
            ISubscriber<PalsMovedMessage> palsMoved,
            ISubscriber<LevelWonMessage> levelWon)
        {
            var bag = DisposableBag.CreateBuilder();
            levelStarted.Subscribe(message => director.OnLevelStarted(message.LevelIndex)).AddTo(bag);
            groupLifted.Subscribe(message => director.OnGroupLifted(message.TubeId)).AddTo(bag);
            groupDropped.Subscribe(message => director.OnGroupDropped()).AddTo(bag);
            palsMoved.Subscribe(message => director.OnPalsMoved(message.ToTube, message.IsUndo)).AddTo(bag);
            levelWon.Subscribe(message => director.OnLevelWon()).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        public void Start()
        {
        }

        public void Dispose()
        {
            m_Subscriptions.Dispose();
        }
    }
}
