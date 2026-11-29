using System;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Session;
using MessagePipe;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace GhostPalsSort.Presentation.Ui
{
    public sealed class LevelCompletePopup : MonoBehaviour
    {
        [SerializeField] private PopupView m_Popup;
        [SerializeField] private Button m_NextButton;

        private ILevelFlow m_LevelFlow;
        private GameFeelConfig m_GameFeel;
        private IDisposable m_Subscriptions;

        [Inject]
        public void Construct(
            ILevelFlow levelFlow,
            GameFeelConfig gameFeel,
            ISubscriber<WinPresentationDoneMessage> winDone,
            ISubscriber<LevelStartedMessage> levelStarted)
        {
            m_LevelFlow = levelFlow;
            m_GameFeel = gameFeel;

            var bag = DisposableBag.CreateBuilder();
            winDone.Subscribe(OnWinPresentationDone).AddTo(bag);
            levelStarted.Subscribe(OnLevelStarted).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        private void OnEnable()
        {
            m_NextButton.onClick.AddListener(OnNextClicked);
        }

        private void OnDisable()
        {
            m_NextButton.onClick.RemoveListener(OnNextClicked);
        }

        private void OnDestroy()
        {
            m_Subscriptions?.Dispose();
        }

        private void OnWinPresentationDone(WinPresentationDoneMessage message)
        {
            m_Popup.Show(m_GameFeel.PopupDelay);
        }

        private void OnLevelStarted(LevelStartedMessage message)
        {
            m_Popup.HideImmediate();
        }

        private void OnNextClicked()
        {
            m_LevelFlow.Next();
        }
    }
}
