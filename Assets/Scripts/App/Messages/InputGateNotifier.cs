using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Session;
using MessagePipe;
using VContainer.Unity;

namespace GhostPalsSort.App.Messages
{
    public sealed class InputGateNotifier : IInitializable, IDisposable
    {
        private readonly InputGate m_Gate;
        private readonly IPublisher<InputBlockChangedMessage> m_Publisher;

        public InputGateNotifier(InputGate gate, IPublisher<InputBlockChangedMessage> publisher)
        {
            m_Gate = gate;
            m_Publisher = publisher;
            m_Gate.BlockedChanged += OnBlockedChanged;
        }

        public void Initialize()
        {
        }

        public void Dispose()
        {
            m_Gate.BlockedChanged -= OnBlockedChanged;
        }

        private void OnBlockedChanged(bool blocked)
        {
            m_Publisher.Publish(new InputBlockChangedMessage(blocked));
        }
    }
}
