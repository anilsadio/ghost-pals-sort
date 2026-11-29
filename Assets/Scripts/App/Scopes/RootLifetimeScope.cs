using GhostPalsSort.App.Flow;
using GhostPalsSort.App.Services;
using GhostPalsSort.Config;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Services;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace GhostPalsSort.App.Scopes
{
    public sealed class RootLifetimeScope : LifetimeScope
    {
        [SerializeField] private GameFeelConfig m_GameFeelConfig;
        [SerializeField] private BoardLayoutConfig m_BoardLayoutConfig;
        [SerializeField] private PalCatalog m_PalCatalog;
        [SerializeField] private AudioConfig m_AudioConfig;
        [SerializeField] private HapticsConfig m_HapticsConfig;
        [SerializeField] private LevelSequence m_LevelSequence;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance(m_GameFeelConfig);
            builder.RegisterInstance(m_BoardLayoutConfig);
            builder.RegisterInstance(m_PalCatalog);
            builder.RegisterInstance(m_AudioConfig);
            builder.RegisterInstance(m_HapticsConfig);
            builder.RegisterInstance(m_LevelSequence);

            builder.Register<PlayerPrefsSaveService>(Lifetime.Singleton).As<ISaveService>();
            builder.Register<AudioService>(Lifetime.Singleton).As<IAudioService>();
#if UNITY_IOS && !UNITY_EDITOR
            builder.Register<IosHapticsService>(Lifetime.Singleton).As<IHapticsService>();
#else
            builder.Register<NullHapticsService>(Lifetime.Singleton).As<IHapticsService>();
#endif

            builder.RegisterEntryPoint<BootLoader>();
        }
    }
}
