using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Session;
using MessagePipe;
using VContainer.Unity;

namespace GhostPalsSort.App.Services
{
    // Re-reports the booster state when stock changes outside a move (editor window, debug menu), so the HUD follows.
    public sealed class BoosterStockRefresher : IStartable, IDisposable
    {
        private readonly IGameSession m_Session;
        private readonly ISubscriber<InventoryChangedMessage> m_Changed;
        private IDisposable m_Subscription;

        public BoosterStockRefresher(IGameSession session, ISubscriber<InventoryChangedMessage> changed)
        {
            m_Session = session;
            m_Changed = changed;
        }

        public void Start()
        {
            m_Subscription = m_Changed.Subscribe(OnChanged);
        }

        public void Dispose()
        {
            m_Subscription?.Dispose();
        }

        private void OnChanged(InventoryChangedMessage message)
        {
            m_Session.RefreshBoosters();
        }
    }
}
