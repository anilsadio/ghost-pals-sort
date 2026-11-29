using System;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Services;
using MessagePipe;
using VContainer.Unity;

namespace GhostPalsSort.App.Flow
{
    public sealed class SfxHapticsReactor : IInitializable, IDisposable
    {
        private readonly IAudioService m_Audio;
        private readonly IHapticsService m_Haptics;
        private readonly HapticsConfig m_HapticsConfig;
        private readonly IDisposable m_Subscriptions;

        public SfxHapticsReactor(
            IAudioService audio,
            IHapticsService haptics,
            HapticsConfig hapticsConfig,
            ISubscriber<GroupLiftedMessage> lifted,
            ISubscriber<GroupDroppedMessage> dropped,
            ISubscriber<TubeLockedMessage> locked,
            ISubscriber<PalRevealedMessage> revealed,
            ISubscriber<CoverOpenedMessage> coverOpened,
            ISubscriber<GiverRefilledMessage> giverRefilled,
            ISubscriber<LevelWonMessage> won,
            ISubscriber<LevelFailedMessage> failed)
        {
            m_Audio = audio;
            m_Haptics = haptics;
            m_HapticsConfig = hapticsConfig;

            var bag = DisposableBag.CreateBuilder();
            lifted.Subscribe(_ => m_Audio.Play(SfxId.Lift)).AddTo(bag);
            dropped.Subscribe(_ => m_Audio.Play(SfxId.Return)).AddTo(bag);
            locked.Subscribe(_ => OnLocked()).AddTo(bag);
            revealed.Subscribe(_ => m_Audio.Play(SfxId.Reveal)).AddTo(bag);
            coverOpened.Subscribe(_ => m_Audio.Play(SfxId.CoverOpen)).AddTo(bag);
            giverRefilled.Subscribe(_ => m_Audio.Play(SfxId.GiverRefill)).AddTo(bag);
            won.Subscribe(_ => OnWon()).AddTo(bag);
            failed.Subscribe(_ => OnFailed()).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        public void Initialize()
        {
        }

        public void Dispose()
        {
            m_Subscriptions.Dispose();
        }

        private void OnLocked()
        {
            m_Audio.Play(SfxId.Lock);
            m_Haptics.Impact(m_HapticsConfig.Lock);
        }

        private void OnWon()
        {
            m_Audio.Play(SfxId.Win);
            m_Haptics.Impact(m_HapticsConfig.Win);
        }

        private void OnFailed()
        {
            m_Audio.Play(SfxId.Fail);
            m_Haptics.Impact(m_HapticsConfig.Fail);
        }
    }
}
