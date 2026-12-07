using System;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Flow;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Logic.Session;
using MessagePipe;
using VContainer.Unity;

namespace GhostPalsSort.App.Flow
{
    public sealed class LevelFlowController : IStartable, ILevelFlow, ILevelDebugNavigation, IDisposable
    {
        private readonly IGameSession m_Session;
        private readonly IInputGate m_Gate;
        private readonly ISaveService m_Save;
        private readonly LevelSequence m_Sequence;
        private readonly IDisposable m_Subscriptions;

        private LevelProgression m_Progression;
        private bool m_AdvancedOnWin;
        private LevelDefinition m_PinnedLevel;

        private const int k_PinnedLevelIndex = -1;

        public LevelFlowController(
            IGameSession session,
            IInputGate gate,
            ISaveService save,
            LevelSequence sequence,
            ISubscriber<LevelWonMessage> levelWon,
            ISubscriber<WinPresentationDoneMessage> winPresentationDone,
            ISubscriber<LevelFailedMessage> levelFailed)
        {
            m_Session = session;
            m_Gate = gate;
            m_Save = save;
            m_Sequence = sequence;

            DisposableBagBuilder bag = DisposableBag.CreateBuilder();
            levelWon.Subscribe(OnLevelWon).AddTo(bag);
            winPresentationDone.Subscribe(OnWinPresentationDone).AddTo(bag);
            levelFailed.Subscribe(OnLevelFailed).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        public void Start()
        {
            if (LevelOverride.TryGetAsset(out LevelDefinition pinned))
            {
                m_PinnedLevel = pinned;
                m_Progression = new LevelProgression(m_Sequence.Count, 0);
                LoadCurrent();
                return;
            }

            int startIndex = LevelOverride.TryGet(out int overrideIndex) ? overrideIndex : m_Save.LevelIndex;
            m_Progression = new LevelProgression(m_Sequence.Count, startIndex);
            LoadCurrent();
        }

        public void Next()
        {
            if (m_PinnedLevel != null)
            {
                m_PinnedLevel = null;
                m_Progression.Set(0);
            }
            else if (!m_AdvancedOnWin)
            {
                m_Progression.Advance();
            }

            LoadCurrent();
        }

        public void Restart()
        {
            LoadCurrent();
        }

        public void Load(int index)
        {
            m_PinnedLevel = null;
            m_Progression.Set(index);
            LoadCurrent();
        }

        public void Dispose()
        {
            m_Subscriptions.Dispose();
        }

        private void LoadCurrent()
        {
            m_Gate.Unblock(InputBlockReason.Popup | InputBlockReason.WinPresenting);
            m_AdvancedOnWin = false;
            if (m_PinnedLevel != null)
            {
                m_Session.Start(LevelDataConverter.Convert(m_PinnedLevel), k_PinnedLevelIndex, true);
                return;
            }

            int index = m_Progression.Current;
            LevelData data = LevelDataConverter.Convert(m_Sequence.Get(index));
            m_Session.Start(data, index, m_Sequence.AreBoostersUnlocked(index));
        }

        private void OnLevelWon(LevelWonMessage message)
        {
            m_Gate.Block(InputBlockReason.WinPresenting);
        }

        private void OnWinPresentationDone(WinPresentationDoneMessage message)
        {
            if (m_PinnedLevel != null)
            {
                m_Gate.Block(InputBlockReason.Popup);
                return;
            }

            m_Progression.Advance();
            m_AdvancedOnWin = true;
            m_Save.LevelIndex = m_Progression.Current;
            m_Gate.Block(InputBlockReason.Popup);
        }

        private void OnLevelFailed(LevelFailedMessage message)
        {
            m_Gate.Block(InputBlockReason.Popup);
        }
    }
}
