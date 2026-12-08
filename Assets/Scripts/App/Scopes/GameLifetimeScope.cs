using GhostPalsSort.App.Flow;
using GhostPalsSort.App.Messages;
using GhostPalsSort.App.Services;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Flow;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Presentation.Board;
using GhostPalsSort.Presentation.Input;
using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Presentation.Tube;
using GhostPalsSort.Presentation.Tutorial;
using GhostPalsSort.Presentation.Ui;
using GhostPalsSort.Presentation.Ui.Popups;
using MessagePipe;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace GhostPalsSort.App.Scopes
{
    public sealed class GameLifetimeScope : LifetimeScope
    {
        [SerializeField] private PopupCatalog m_PopupCatalog;
        [SerializeField] private TutorialConfig m_TutorialConfig;
        [SerializeField] private OnboardingConfig m_OnboardingConfig;
        [SerializeField] private LevelRewardConfig m_LevelRewardConfig;

        protected override void Configure(IContainerBuilder builder)
        {
            MessagePipeOptions options = builder.RegisterMessagePipe();
            RegisterBrokers(builder, options);
            // Root owns this broker; the Game scope's own MessagePipe registration would otherwise resolve a separate one.
            builder.Register(
                _ => Parent.Container.Resolve<ISubscriber<InventoryChangedMessage>>(),
                Lifetime.Singleton).As<ISubscriber<InventoryChangedMessage>>();

            builder.Register<MessagePipeGameEventSink>(Lifetime.Singleton).As<IGameEventSink>();
            builder.Register<GameSession>(Lifetime.Singleton).As<IGameSession>().As<IMoveHints>();
            builder.Register(resolver => resolver.Resolve<IGameSession>().Board, Lifetime.Singleton)
                .As<IBoardReader>()
                .As<IBoardLayout>()
                .As<IBoardState>();
            builder.Register<InputGate>(Lifetime.Singleton).As<IInputGate>();

            builder.Register<LevelSequenceCatalog>(Lifetime.Singleton).As<ILevelCatalog>();
            // Concrete on purpose: LevelFlowController is its only consumer and it stays App-internal.
            builder.RegisterInstance(m_OnboardingConfig);
            builder.RegisterInstance(m_LevelRewardConfig).As<ILevelRewardTable>();
            builder.Register(resolver => CreateLoop(resolver), Lifetime.Singleton);
            builder.Register(_ => new OnboardingChain(m_OnboardingConfig.ChainLength), Lifetime.Singleton);
            builder.Register<LevelRewardLedger>(Lifetime.Singleton).AsSelf().As<IRewardSummary>();
            builder.Register<LevelProgressService>(Lifetime.Singleton);
#if UNITY_EDITOR
            builder.Register<EditorPrefsLevelStartOverride>(Lifetime.Singleton).As<ILevelStartOverride>();
#else
            builder.Register<NoLevelStartOverride>(Lifetime.Singleton).As<ILevelStartOverride>();
#endif
            RegistrationBuilder levelFlow = builder.RegisterEntryPoint<LevelFlowController>().As<ILevelFlow>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            levelFlow.As<ILevelDebugNavigation>();
#endif
#if !DISABLE_SRDEBUGGER && (UNITY_EDITOR || DEVELOPMENT_BUILD)
            // SRDebugger's Options tab: target level, complete, fail.
            builder.RegisterEntryPoint<LevelDebugOptions>();
#endif
            builder.RegisterEntryPoint<BoosterStockRefresher>();
#if !DISABLE_SRDEBUGGER && (UNITY_EDITOR || DEVELOPMENT_BUILD)
            builder.RegisterEntryPoint<InventoryDebugOptions>();
#endif
            builder.RegisterEntryPoint<PopupInputBlocker>();
            builder.RegisterEntryPoint<FailTimerSystem>();
            builder.RegisterEntryPoint<SfxHapticsReactor>();

            builder.Register<PalLandFeedback>(Lifetime.Singleton);
            builder.RegisterComponentInHierarchy<BoardView>().AsSelf().As<ITubeHitTarget>();
            builder.RegisterComponentInHierarchy<BoardFitter>().AsSelf().As<IFlightCeiling>();
            builder.RegisterComponentInHierarchy<ScreenWatcher>();
            builder.RegisterInstance(m_TutorialConfig);
            builder.RegisterComponentInHierarchy<TutorialOverlayView>().As<ITutorialView>();
            builder.Register<TutorialDirector>(Lifetime.Singleton).AsSelf().As<ITapFilter>();
            builder.RegisterEntryPoint<TutorialMessageBridge>();
            builder.RegisterComponentInHierarchy<InputView>();
            builder.RegisterComponentInHierarchy<HudView>();
            builder.RegisterInstance(m_PopupCatalog);
            builder.RegisterComponentInHierarchy<PopupRoot>();
            builder.Register<PopupService>(Lifetime.Singleton).As<IPopupService>();
            builder.Register<UnlockPopupGate>(Lifetime.Singleton);
            builder.RegisterEntryPoint<PopupPresenter>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            builder.RegisterComponentInHierarchy<DebugLevelNav>();
#endif
        }

        private LevelLoop CreateLoop(IObjectResolver resolver)
        {
            int rosterCount = resolver.Resolve<ILevelCatalog>().Count;
            m_OnboardingConfig.WarnIfLoopStartPastRoster(rosterCount);
            return new LevelLoop(rosterCount, System.Math.Min(m_OnboardingConfig.LoopStartIndex, rosterCount - 1));
        }

        private static void RegisterBrokers(IContainerBuilder builder, MessagePipeOptions options)
        {
            builder.RegisterMessageBroker<LevelStartedMessage>(options);
            builder.RegisterMessageBroker<GroupLiftedMessage>(options);
            builder.RegisterMessageBroker<GroupDroppedMessage>(options);
            builder.RegisterMessageBroker<PalsMovedMessage>(options);
            builder.RegisterMessageBroker<PalRevealedMessage>(options);
            builder.RegisterMessageBroker<TubeLockedMessage>(options);
            builder.RegisterMessageBroker<CoverOpenedMessage>(options);
            builder.RegisterMessageBroker<GiverRefilledMessage>(options);
            builder.RegisterMessageBroker<GiverClosedMessage>(options);
            builder.RegisterMessageBroker<ExtraTubeAddedMessage>(options);
            builder.RegisterMessageBroker<BoosterStateChangedMessage>(options);
            builder.RegisterMessageBroker<NoMovesMessage>(options);
            builder.RegisterMessageBroker<MovesRestoredMessage>(options);
            builder.RegisterMessageBroker<LevelWonMessage>(options);
            builder.RegisterMessageBroker<WinPresentationDoneMessage>(options);
            builder.RegisterMessageBroker<LevelCompleteReadyMessage>(options);
            builder.RegisterMessageBroker<LevelFailedMessage>(options);
            builder.RegisterMessageBroker<ScreenChangedMessage>(options);
        }
    }
}
