#if !DISABLE_SRDEBUGGER && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.ComponentModel;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Flow;
using GhostPalsSort.Logic.Session;
using MessagePipe;
using SRDebugger;
using SRDebugger.Services;
using VContainer.Unity;

namespace GhostPalsSort.App.Flow
{
    /// <summary>
    /// SRDebugger's Options tab for the level in play (editor and development builds): open a target level, win or
    /// fail the current one. Every action goes through <see cref="ILevelDebugNavigation"/>, the same path as the
    /// keyboard shortcuts. Listed as an option container while the game scope lives.
    /// </summary>
    public sealed class LevelDebugOptions : IStartable, IDisposable, INotifyPropertyChanged
    {
        private const string k_Category = "Level";

        private readonly ILevelDebugNavigation m_Navigation;
        private readonly ILevelCatalog m_Catalog;
        private readonly IDisposable m_Subscription;

        private int m_TargetLevel = 1;
        private int m_CurrentLevel = 1;
        private bool m_Listed;

        public LevelDebugOptions(ILevelDebugNavigation navigation, ILevelCatalog catalog,
            ISubscriber<LevelStartedMessage> levelStarted)
        {
            m_Navigation = navigation;
            m_Catalog = catalog;
            m_Subscription = levelStarted.Subscribe(OnLevelStarted);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>1-based, as the level badge shows it, clamped to the roster length.</summary>
        [Category(k_Category)]
        [DisplayName("Target Level")]
        [Sort(0)]
        public int TargetLevel
        {
            get => m_TargetLevel;
            set
            {
                m_TargetLevel = ClampLevel(value);
                Announce(nameof(TargetLevel));
            }
        }

        [Category(k_Category)]
        [DisplayName("Current Level")]
        [Sort(1)]
        public string CurrentLevel => m_CurrentLevel + " (roster " + m_Catalog.Count + ")";

        // Lifecycle, not an option: Browsable(false) keeps SRDebugger from listing it as a button.
        [Browsable(false)]
        public void Start()
        {
            IDebugService panel = SRDebug.Instance;
            if (panel != null)
            {
                panel.AddOptionContainer(this);
                m_Listed = true;
            }
        }

        [Browsable(false)]
        public void Dispose()
        {
            m_Subscription.Dispose();
            if (!m_Listed)
            {
                return;
            }

            m_Listed = false;
            // Leaving play mode, SRDebugger shuts down before the game scope and Instance is null then.
            IDebugService panel = SRDebug.Instance;
            if (panel != null)
            {
                panel.RemoveOptionContainer(this);
            }
        }

        [Category(k_Category)]
        [DisplayName("Go To Target Level")]
        [Sort(2)]
        public void GoToTargetLevel()
        {
            m_Navigation.Load(m_TargetLevel - 1);
        }

        [Category(k_Category)]
        [DisplayName("Complete Level")]
        [Sort(3)]
        public void CompleteLevel()
        {
            m_Navigation.ForceWin();
        }

        [Category(k_Category)]
        [DisplayName("Fail Level")]
        [Sort(4)]
        public void FailLevel()
        {
            m_Navigation.ForceFail();
        }

        private void OnLevelStarted(LevelStartedMessage message)
        {
            m_CurrentLevel = message.LevelIndex + 1;
            m_TargetLevel = ClampLevel(m_CurrentLevel);
            Announce(nameof(CurrentLevel));
            Announce(nameof(TargetLevel));
        }

        private int ClampLevel(int level)
        {
            return Math.Clamp(level, 1, Math.Max(1, m_Catalog.Count));
        }

        private void Announce(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
#endif
