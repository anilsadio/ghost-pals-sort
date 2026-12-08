using GhostPalsSort.Config;
using GhostPalsSort.Logic.Session;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    // Introduces an obstacle: its picture, name and description, "Tap to continue" instead of a button. Blocks board input while open.
    public sealed class NewItemUnlockedPopup : Popup
    {
        [SerializeField] private Button m_BackdropButton;
        [SerializeField] private Image m_ItemImage;
        [SerializeField] private TMP_Text m_NameLabel;
        [SerializeField] private TMP_Text m_DescriptionLabel;

        private IInputGate m_Gate;
        private IPopupService m_Popups;

        [Inject]
        public void Construct(IInputGate gate, IPopupService popups)
        {
            m_Gate = gate;
            m_Popups = popups;
        }

        private void OnEnable()
        {
            m_BackdropButton.onClick.AddListener(OnTapped);
        }

        protected override void OnDisable()
        {
            m_BackdropButton.onClick.RemoveListener(OnTapped);
            base.OnDisable();
        }

        public void Setup(UnlockMilestone milestone)
        {
            m_ItemImage.sprite = milestone.Image;
            m_ItemImage.color = milestone.ImageTint;
            m_NameLabel.SetText(milestone.DisplayName);
            m_DescriptionLabel.SetText(milestone.Description);
        }

        protected override void OnOpening()
        {
            m_Gate.Block(InputBlockReason.Unlock);
        }

        protected override void OnClosed()
        {
            m_Gate.Unblock(InputBlockReason.Unlock);
        }

        private void OnTapped()
        {
            m_Popups.Close(this);
        }
    }
}
