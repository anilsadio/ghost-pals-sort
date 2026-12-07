using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Session;
using MessagePipe;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace GhostPalsSort.Presentation.Ui
{
    public sealed class DebugLevelNav : MonoBehaviour
    {
        [SerializeField] private Button m_PrevButton;
        [SerializeField] private Button m_NextButton;

        private ILevelFlow m_LevelFlow;
        private IDisposable m_Subscription;
        private int m_CurrentIndex;

        [Inject]
        public void Construct(ILevelFlow levelFlow, ISubscriber<LevelStartedMessage> levelStarted)
        {
            m_LevelFlow = levelFlow;
            m_Subscription = levelStarted.Subscribe(OnLevelStarted);
        }

        private void Awake()
        {
            if (!Application.isEditor && !Debug.isDebugBuild)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            m_PrevButton.onClick.AddListener(OnPrevClicked);
            m_NextButton.onClick.AddListener(OnNextClicked);
        }

        private void OnDisable()
        {
            m_PrevButton.onClick.RemoveListener(OnPrevClicked);
            m_NextButton.onClick.RemoveListener(OnNextClicked);
        }

        private void OnDestroy()
        {
            m_Subscription?.Dispose();
        }

        private void OnLevelStarted(LevelStartedMessage message)
        {
            m_CurrentIndex = message.LevelIndex;
        }

        private void OnPrevClicked()
        {
            if (m_CurrentIndex > 0)
            {
                m_LevelFlow.Load(m_CurrentIndex - 1);
            }
        }

        private void OnNextClicked()
        {
            m_LevelFlow.Load(m_CurrentIndex + 1);
        }
    }
}
