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
        private readonly ISubscriber<GroupLiftedMessage> m_Lifted;
        private readonly ISubscriber<GroupDroppedMessage> m_Dropped;
        private readonly ISubscriber<TubeLockedMessage> m_Locked;
        private readonly ISubscriber<PalRevealedMessage> m_Revealed;
        private readonly ISubscriber<CoverOpenedMessage> m_CoverOpened;
        private readonly ISubscriber<GiverRefilledMessage> m_GiverRefilled;
        private readonly ISubscriber<LevelWonMessage> m_Won;
        private readonly ISubscriber<LevelFailedMessage> m_Failed;
        private IDisposable m_Subscriptions;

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
            m_Lifted = lifted;
            m_Dropped = dropped;
            m_Locked = locked;
            m_Revealed = revealed;
            m_CoverOpened = coverOpened;
            m_GiverRefilled = giverRefilled;
            m_Won = won;
            m_Failed = failed;
        }

        public void Initialize()
        {
            DisposableBagBuilder bag = DisposableBag.CreateBuilder();
            m_Lifted.Subscribe(_ => m_Audio.Play(SfxId.Lift)).AddTo(bag);
            m_Dropped.Subscribe(_ => m_Audio.Play(SfxId.Return)).AddTo(bag);
            m_Locked.Subscribe(_ => Feedback(SfxId.Lock, m_HapticsConfig.Lock)).AddTo(bag);
            m_Revealed.Subscribe(_ => m_Audio.Play(SfxId.Reveal)).AddTo(bag);
            m_CoverOpened.Subscribe(_ => m_Audio.Play(SfxId.CoverOpen)).AddTo(bag);
            m_GiverRefilled.Subscribe(_ => m_Audio.Play(SfxId.GiverRefill)).AddTo(bag);
            m_Won.Subscribe(_ => Feedback(SfxId.Win, m_HapticsConfig.Win)).AddTo(bag);
            m_Failed.Subscribe(_ => Feedback(SfxId.Fail, m_HapticsConfig.Fail)).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        public void Dispose()
        {
            m_Subscriptions?.Dispose();
        }

        private void Feedback(SfxId sfx, HapticLevel haptic)
        {
            m_Audio.Play(sfx);
            m_Haptics.Impact(haptic);
        }
    }
}
