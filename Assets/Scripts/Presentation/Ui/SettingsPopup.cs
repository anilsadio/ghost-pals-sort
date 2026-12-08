using System;
using DG.Tweening;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Logic.Session;
using MessagePipe;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace GhostPalsSort.Presentation.Ui
{
    // Sound and haptics switches. Blocks board input while open; any level start, win or fail closes it.
    public sealed class SettingsPopup : MonoBehaviour
    {
        [SerializeField] private PopupView m_Popup;
        [SerializeField] private Button m_BackdropButton;
        [SerializeField] private Button m_CloseButton;
        [SerializeField] private Button m_SoundButton;
        [SerializeField] private Button m_HapticsButton;
        [SerializeField] private Sprite m_SoundOnSprite;
        [SerializeField] private Sprite m_SoundOffSprite;
        [SerializeField] private Sprite m_HapticsOnSprite;
        [SerializeField] private Sprite m_HapticsOffSprite;
        [SerializeField, Min(0f)] private float m_PunchStrength = 0.12f;
        [SerializeField, Min(0f)] private float m_PunchDuration = 0.2f;

        private IGameSettings m_Settings;
        private IInputGate m_Gate;
        private IAudioService m_Audio;
        private IHapticsService m_Haptics;
        private IDisposable m_Subscriptions;
        private Image m_SoundImage;
        private Image m_HapticsImage;

        public bool IsOpen { get; private set; }

        [Inject]
        public void Construct(
            IGameSettings settings,
            IInputGate gate,
            IAudioService audio,
            IHapticsService haptics,
            ISubscriber<LevelStartedMessage> levelStarted,
            ISubscriber<LevelWonMessage> levelWon,
            ISubscriber<LevelFailedMessage> levelFailed)
        {
            m_Settings = settings;
            m_Gate = gate;
            m_Audio = audio;
            m_Haptics = haptics;

            var bag = DisposableBag.CreateBuilder();
            levelStarted.Subscribe(OnLevelStarted).AddTo(bag);
            levelWon.Subscribe(OnLevelWon).AddTo(bag);
            levelFailed.Subscribe(OnLevelFailed).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        private void Awake()
        {
            m_SoundImage = (Image)m_SoundButton.targetGraphic;
            m_HapticsImage = (Image)m_HapticsButton.targetGraphic;
        }

        private void OnEnable()
        {
            m_BackdropButton.onClick.AddListener(Close);
            m_CloseButton.onClick.AddListener(Close);
            m_SoundButton.onClick.AddListener(OnSoundClicked);
            m_HapticsButton.onClick.AddListener(OnHapticsClicked);
        }

        private void OnDisable()
        {
            m_BackdropButton.onClick.RemoveListener(Close);
            m_CloseButton.onClick.RemoveListener(Close);
            m_SoundButton.onClick.RemoveListener(OnSoundClicked);
            m_HapticsButton.onClick.RemoveListener(OnHapticsClicked);
        }

        private void OnDestroy()
        {
            m_Subscriptions?.Dispose();
            DOTween.Kill(m_SoundImage.transform);
            DOTween.Kill(m_HapticsImage.transform);
        }

        public void Open()
        {
            if (IsOpen)
            {
                return;
            }

            IsOpen = true;
            RefreshIcons();
            m_Gate.Block(InputBlockReason.Settings);
            m_Popup.Show(0f);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            m_Gate.Unblock(InputBlockReason.Settings);
            m_Popup.Hide();
        }

        private void OnLevelStarted(LevelStartedMessage message)
        {
            if (IsOpen)
            {
                IsOpen = false;
                m_Gate.Unblock(InputBlockReason.Settings);
            }

            m_Popup.HideImmediate();
        }

        private void OnLevelWon(LevelWonMessage message)
        {
            Close();
        }

        private void OnLevelFailed(LevelFailedMessage message)
        {
            Close();
        }

        private void OnSoundClicked()
        {
            m_Settings.SetSoundOn(!m_Settings.SoundOn);
            m_Audio.Play(SfxId.Button);
            RefreshIcons();
            Punch(m_SoundImage.transform);
        }

        private void OnHapticsClicked()
        {
            bool hapticsOn = !m_Settings.HapticsOn;
            m_Settings.SetHapticsOn(hapticsOn);
            if (hapticsOn)
            {
                m_Haptics.Impact(HapticLevel.Light);
            }

            RefreshIcons();
            Punch(m_HapticsImage.transform);
        }

        private void RefreshIcons()
        {
            m_SoundImage.sprite = m_Settings.SoundOn ? m_SoundOnSprite : m_SoundOffSprite;
            m_HapticsImage.sprite = m_Settings.HapticsOn ? m_HapticsOnSprite : m_HapticsOffSprite;
        }

        private void Punch(Transform target)
        {
            DOTween.Kill(target, true);
            target.DOPunchScale(Vector3.one * m_PunchStrength, m_PunchDuration).SetUpdate(true);
        }
    }
}
