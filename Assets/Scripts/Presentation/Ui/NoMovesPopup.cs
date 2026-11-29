using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Session;
using MessagePipe;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace GhostPalsSort.Presentation.Ui
{
    public sealed class NoMovesPopup : MonoBehaviour
    {
        [SerializeField] private PopupView m_Popup;
        [SerializeField] private Button m_RestartButton;

        private ILevelFlow m_LevelFlow;
        private IDisposable m_Subscriptions;

        [Inject]
        public void Construct(
            ILevelFlow levelFlow,
            ISubscriber<LevelFailedMessage> levelFailed,
            ISubscriber<LevelStartedMessage> levelStarted)
        {
            m_LevelFlow = levelFlow;

            var bag = DisposableBag.CreateBuilder();
            levelFailed.Subscribe(OnLevelFailed).AddTo(bag);
            levelStarted.Subscribe(OnLevelStarted).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        private void OnEnable()
        {
            m_RestartButton.onClick.AddListener(OnRestartClicked);
        }

        private void OnDisable()
        {
            m_RestartButton.onClick.RemoveListener(OnRestartClicked);
        }

        private void OnDestroy()
        {
            m_Subscriptions?.Dispose();
        }

        private void OnLevelFailed(LevelFailedMessage message)
        {
            m_Popup.Show(0f);
        }

        private void OnLevelStarted(LevelStartedMessage message)
        {
            m_Popup.HideImmediate();
        }

        private void OnRestartClicked()
        {
            m_LevelFlow.Restart();
        }
    }
}
