using System;
using DG.Tweening;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Session;
using MessagePipe;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace GhostPalsSort.Presentation.Ui
{
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private TMP_Text m_LevelLabel;
        [SerializeField] private Button m_RestartButton;
        [SerializeField] private Button m_UndoButton;
        [SerializeField] private Button m_ExtraButton;
        [SerializeField, Min(0f)] private float m_PunchStrength = 0.15f;
        [SerializeField, Min(0f)] private float m_PunchDuration = 0.2f;

        private IGameSession m_Session;
        private ILevelFlow m_LevelFlow;
        private IDisposable m_Subscriptions;
        private Transform m_RestartTransform;
        private Transform m_UndoTransform;
        private Transform m_ExtraTransform;

        [Inject]
        public void Construct(
            IGameSession session,
            ILevelFlow levelFlow,
            ISubscriber<LevelStartedMessage> levelStarted,
            ISubscriber<BoosterStateChangedMessage> boosterState)
        {
            m_Session = session;
            m_LevelFlow = levelFlow;

            var bag = DisposableBag.CreateBuilder();
            levelStarted.Subscribe(OnLevelStarted).AddTo(bag);
            boosterState.Subscribe(OnBoosterStateChanged).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        private void Awake()
        {
            m_RestartTransform = m_RestartButton.transform;
            m_UndoTransform = m_UndoButton.transform;
            m_ExtraTransform = m_ExtraButton.transform;
        }

        private void OnEnable()
        {
            m_RestartButton.onClick.AddListener(OnRestartClicked);
            m_UndoButton.onClick.AddListener(OnUndoClicked);
            m_ExtraButton.onClick.AddListener(OnExtraClicked);
        }

        private void OnDisable()
        {
            m_RestartButton.onClick.RemoveListener(OnRestartClicked);
            m_UndoButton.onClick.RemoveListener(OnUndoClicked);
            m_ExtraButton.onClick.RemoveListener(OnExtraClicked);
        }

        private void OnDestroy()
        {
            m_Subscriptions?.Dispose();
            DOTween.Kill(m_RestartTransform);
            DOTween.Kill(m_UndoTransform);
            DOTween.Kill(m_ExtraTransform);
        }

        private void OnLevelStarted(LevelStartedMessage message)
        {
            if (message.LevelIndex < 0)
            {
                m_LevelLabel.SetText("Test");
                return;
            }

            m_LevelLabel.SetText("Level {0}", message.LevelIndex + 1);
        }

        private void OnBoosterStateChanged(BoosterStateChangedMessage message)
        {
            m_UndoButton.gameObject.SetActive(message.Unlocked);
            m_ExtraButton.gameObject.SetActive(message.Unlocked);
            m_UndoButton.interactable = message.CanUndo;
            m_ExtraButton.interactable = message.CanExtraTube;
        }

        private void OnRestartClicked()
        {
            Punch(m_RestartTransform);
            m_LevelFlow.Restart();
        }

        private void OnUndoClicked()
        {
            Punch(m_UndoTransform);
            m_Session.Undo();
        }

        private void OnExtraClicked()
        {
            Punch(m_ExtraTransform);
            m_Session.UseExtraTube();
        }

        private void Punch(Transform target)
        {
            DOTween.Kill(target, true);
            target.DOPunchScale(Vector3.one * m_PunchStrength, m_PunchDuration).SetUpdate(true);
        }
    }
}
