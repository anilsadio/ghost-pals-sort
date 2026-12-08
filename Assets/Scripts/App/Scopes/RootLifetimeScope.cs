using System;
using GhostPalsSort.App.Flow;
using GhostPalsSort.App.Services;
using GhostPalsSort.Config;
using GhostPalsSort.Config.Inventory;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Presentation.Fx;
using GhostPalsSort.Presentation.Ui;
using MessagePipe;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace GhostPalsSort.App.Scopes
{
    public sealed class RootLifetimeScope : LifetimeScope
    {
        [SerializeField] private MotionConfig m_MotionConfig;
        [SerializeField] private FlowConfig m_FlowConfig;
        [SerializeField] private InputConfig m_InputConfig;
        [SerializeField] private BoardLayoutConfig m_BoardLayoutConfig;
        [SerializeField] private PalCatalog m_PalCatalog;
        [SerializeField] private AudioConfig m_AudioConfig;
        [SerializeField] private HapticsConfig m_HapticsConfig;
        [SerializeField] private LevelSequence m_LevelSequence;
        [SerializeField] private UnlockMilestoneConfig m_UnlockMilestones;
        [SerializeField] private InventoryItemCatalog m_InventoryCatalog;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance(Require(m_MotionConfig, nameof(m_MotionConfig)));
            builder.RegisterInstance(Require(m_FlowConfig, nameof(m_FlowConfig)));
            builder.RegisterInstance(Require(m_InputConfig, nameof(m_InputConfig)));
            builder.RegisterInstance(Require(m_BoardLayoutConfig, nameof(m_BoardLayoutConfig)));
            builder.RegisterInstance(Require(m_PalCatalog, nameof(m_PalCatalog)));
            builder.RegisterInstance(Require(m_AudioConfig, nameof(m_AudioConfig)));
            builder.RegisterInstance(Require(m_HapticsConfig, nameof(m_HapticsConfig)));
            builder.RegisterInstance(Require(m_LevelSequence, nameof(m_LevelSequence)));
            builder.RegisterInstance(Require(m_UnlockMilestones, nameof(m_UnlockMilestones)));
            builder.RegisterInstance(Require(m_InventoryCatalog, nameof(m_InventoryCatalog)));

            MessagePipeOptions messagePipe = builder.RegisterMessagePipe();
            builder.RegisterMessageBroker<InventoryChangedMessage>(messagePipe);

            builder.Register<PlayerPrefsSaveService>(Lifetime.Singleton).As<ISaveService>();
            builder.Register<PlayerPrefsUnlockSeenStore>(Lifetime.Singleton).As<IUnlockSeenStore>();
            builder.Register<PlayerPrefsInventoryService>(Lifetime.Singleton).As<IInventoryService>();
            builder.Register<PlayerPrefsGameSettings>(Lifetime.Singleton).As<IGameSettings>();
            builder.Register<AudioService>(Lifetime.Singleton).As<IAudioService>();
            builder.Register<IHapticsService>(
                resolver => new ConfiguredHapticsService(CreatePlatformHaptics(), m_HapticsConfig, resolver.Resolve<IGameSettings>()),
                Lifetime.Singleton);

            builder.RegisterComponentInHierarchy<LoadingScreenView>();
            builder.RegisterEntryPoint<TweenBootstrap>();
            builder.RegisterEntryPoint<BootLoader>();
        }

        private static IHapticsService CreatePlatformHaptics()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return new IosHapticsService();
#else
            return new NullHapticsService();
#endif
        }

        private static T Require<T>(T reference, string fieldName) where T : UnityEngine.Object
        {
            if (reference == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(RootLifetimeScope)}: serialized field '{fieldName}' is not assigned. Assign it on the Boot scene's scope.");
            }

            return reference;
        }
    }
}
