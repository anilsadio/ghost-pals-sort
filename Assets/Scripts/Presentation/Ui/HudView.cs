using System;
using DG.Tweening;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Presentation.Ui.Popups;
using MessagePipe;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace GhostPalsSort.Presentation.Ui
{
    public sealed class HudView : MonoBehaviour
    {
        private const int k_MaxShownCount = 99;

        [SerializeField] private LevelBadgeView m_LevelBadge;
        [SerializeField] private Button m_RestartButton;
        [SerializeField] private Button m_UndoButton;
        [SerializeField] private TMP_Text m_UndoCountLabel;
        [SerializeField] private Button m_ExtraButton;
        [SerializeField] private TMP_Text m_ExtraCountLabel;
        [SerializeField] private Sprite m_ExtraUsedSprite;
        [SerializeField] private Button m_SettingsButton;
        [SerializeField, Min(0f)] private float m_PunchStrength = 0.15f;
        [SerializeField, Min(0f)] private float m_PunchDuration = 0.2f;

        private IGameSession m_Session;
        private ILevelFlow m_LevelFlow;
        private IPopupService m_Popups;
        private IDisposable m_Subscriptions;
        private Transform m_RestartTransform;
        private Transform m_UndoTransform;
        private Transform m_ExtraTransform;
        private Transform m_SettingsTransform;
        private Sprite m_ExtraPassiveSprite;

        [Inject]
        public void Construct(
            IGameSession session,
            ILevelFlow levelFlow,
            IPopupService popups,
            ISubscriber<LevelStartedMessage> levelStarted,
            ISubscriber<LevelWonMessage> levelWon,
            ISubscriber<BoosterStateChangedMessage> boosterState)
        {
            m_Session = session;
            m_LevelFlow = levelFlow;
            m_Popups = popups;

            var bag = DisposableBag.CreateBuilder();
            levelStarted.Subscribe(OnLevelStarted).AddTo(bag);
            levelWon.Subscribe(OnLevelWon).AddTo(bag);
            boosterState.Subscribe(OnBoosterStateChanged).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        private void Awake()
        {
            m_RestartTransform = m_RestartButton.transform;
            m_UndoTransform = m_UndoButton.transform;
            m_ExtraTransform = m_ExtraButton.transform;
            m_SettingsTransform = m_SettingsButton.transform;
            m_ExtraPassiveSprite = m_ExtraButton.spriteState.disabledSprite;
        }

        private void OnEnable()
        {
            m_RestartButton.onClick.AddListener(OnRestartClicked);
            m_UndoButton.onClick.AddListener(OnUndoClicked);
            m_ExtraButton.onClick.AddListener(OnExtraClicked);
            m_SettingsButton.onClick.AddListener(OnSettingsClicked);
        }

        private void OnDisable()
        {
            m_RestartButton.onClick.RemoveListener(OnRestartClicked);
            m_UndoButton.onClick.RemoveListener(OnUndoClicked);
            m_ExtraButton.onClick.RemoveListener(OnExtraClicked);
            m_SettingsButton.onClick.RemoveListener(OnSettingsClicked);
        }

        private void OnDestroy()
        {
            m_Subscriptions?.Dispose();
            DOTween.Kill(m_RestartTransform);
            DOTween.Kill(m_UndoTransform);
            DOTween.Kill(m_ExtraTransform);
            DOTween.Kill(m_SettingsTransform);
        }

        private void OnLevelStarted(LevelStartedMessage message)
        {
            m_LevelBadge.Show(message.LevelIndex, message.Difficulty);
            m_SettingsButton.interactable = true;
        }

        // Settings stays shut from the win until the next level so it cannot cover the win presentation or popup.
        private void OnLevelWon(LevelWonMessage message)
        {
            m_SettingsButton.interactable = false;
        }

        private void OnBoosterStateChanged(BoosterStateChangedMessage message)
        {
            m_UndoButton.gameObject.SetActive(message.Unlocked);
            m_ExtraButton.gameObject.SetActive(message.Unlocked);
            m_UndoButton.interactable = message.CanUndo;
            m_ExtraButton.interactable = message.CanExtraTube;
            ShowCount(m_UndoCountLabel, message.UndoCount);
            ShowCount(m_ExtraCountLabel, message.ExtraTubesLeft);
            ShowExtraUsed(message.Unlocked && !message.CanExtraTube);
        }

        // Once the Extra tube is used this level its badge goes: the count label hides and the passive sprite swaps to
        // one without the badge circle. Both come back with the next level.
        private void ShowExtraUsed(bool used)
        {
            m_ExtraCountLabel.gameObject.SetActive(!used);
            SpriteState state = m_ExtraButton.spriteState;
            state.disabledSprite = used && m_ExtraUsedSprite != null ? m_ExtraUsedSprite : m_ExtraPassiveSprite;
            m_ExtraButton.spriteState = state;
        }

        // The label shows the player's stock; it stays on the button while passive, and reads 0 when the stock is out.
        private static void ShowCount(TMP_Text label, int count)
        {
            label.gameObject.SetActive(true);
            if (count > k_MaxShownCount)
            {
                label.SetText("99+");
            }
            else
            {
                label.SetText("{0}", count);
            }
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

        private void OnSettingsClicked()
        {
            Punch(m_SettingsTransform);
            m_Popups.Show<SettingsPopup>();
        }

        private void Punch(Transform target)
        {
            DOTween.Kill(target, true);
            target.DOPunchScale(Vector3.one * m_PunchStrength, m_PunchDuration).SetUpdate(true);
        }
    }
}
