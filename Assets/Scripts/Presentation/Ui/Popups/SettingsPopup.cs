using DG.Tweening;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Logic.Session;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    // Sound and haptics switches. Blocks board input while open; PopupPresenter closes it on a level start, win or fail.
    public sealed class SettingsPopup : Popup
    {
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
        private IPopupService m_Popups;
        private Image m_SoundImage;
        private Image m_HapticsImage;

        [Inject]
        public void Construct(
            IGameSettings settings,
            IInputGate gate,
            IAudioService audio,
            IHapticsService haptics,
            IPopupService popups)
        {
            m_Settings = settings;
            m_Gate = gate;
            m_Audio = audio;
            m_Haptics = haptics;
            m_Popups = popups;
        }

        protected override void Awake()
        {
            base.Awake();
            m_SoundImage = (Image)m_SoundButton.targetGraphic;
            m_HapticsImage = (Image)m_HapticsButton.targetGraphic;
        }

        private void OnEnable()
        {
            m_BackdropButton.onClick.AddListener(OnCloseClicked);
            m_CloseButton.onClick.AddListener(OnCloseClicked);
            m_SoundButton.onClick.AddListener(OnSoundClicked);
            m_HapticsButton.onClick.AddListener(OnHapticsClicked);
        }

        protected override void OnDisable()
        {
            m_BackdropButton.onClick.RemoveListener(OnCloseClicked);
            m_CloseButton.onClick.RemoveListener(OnCloseClicked);
            m_SoundButton.onClick.RemoveListener(OnSoundClicked);
            m_HapticsButton.onClick.RemoveListener(OnHapticsClicked);
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            DOTween.Kill(m_SoundImage.transform);
            DOTween.Kill(m_HapticsImage.transform);
        }

        protected override void OnOpening()
        {
            RefreshIcons();
            m_Gate.Block(InputBlockReason.Settings);
        }

        protected override void OnClosed()
        {
            m_Gate.Unblock(InputBlockReason.Settings);
        }

        private void OnCloseClicked()
        {
            m_Popups.Close(this);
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
