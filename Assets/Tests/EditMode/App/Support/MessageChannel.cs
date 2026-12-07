using System;
using System.Collections.Generic;
using MessagePipe;

namespace GhostPalsSort.App.Tests.Support
{
    /// <summary>
    /// A synchronous publisher and subscriber in one object, so a test can feed a system under test and look at
    /// what it published without building a MessagePipe container. Records every message published through it.
    /// </summary>
    public sealed class MessageChannel<TMessage> : IPublisher<TMessage>, ISubscriber<TMessage>
    {
        private readonly List<IMessageHandler<TMessage>> m_Handlers = new List<IMessageHandler<TMessage>>();
        private readonly List<TMessage> m_Published = new List<TMessage>();

        public IReadOnlyList<TMessage> Published => m_Published;

        public int SubscriberCount => m_Handlers.Count;

        public void Publish(TMessage message)
        {
            m_Published.Add(message);
            foreach (IMessageHandler<TMessage> handler in m_Handlers.ToArray())
            {
                handler.Handle(message);
            }
        }

        public IDisposable Subscribe(IMessageHandler<TMessage> handler, params MessageHandlerFilter<TMessage>[] filters)
        {
            m_Handlers.Add(handler);
            return new Subscription(this, handler);
        }

        private sealed class Subscription : IDisposable
        {
            private readonly MessageChannel<TMessage> m_Owner;
            private readonly IMessageHandler<TMessage> m_Handler;

            public Subscription(MessageChannel<TMessage> owner, IMessageHandler<TMessage> handler)
            {
                m_Owner = owner;
                m_Handler = handler;
            }

            public void Dispose()
            {
                m_Owner.m_Handlers.Remove(m_Handler);
            }
        }
    }
}
