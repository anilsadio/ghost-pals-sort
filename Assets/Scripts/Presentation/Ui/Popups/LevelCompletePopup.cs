using GhostPalsSort.Logic.Session;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    public sealed class LevelCompletePopup : Popup
    {
        [SerializeField] private Button m_NextButton;

        private ILevelFlow m_LevelFlow;

        [Inject]
        public void Construct(ILevelFlow levelFlow)
        {
            m_LevelFlow = levelFlow;
        }

        private void OnEnable()
        {
            m_NextButton.onClick.AddListener(OnNextClicked);
        }

        protected override void OnDisable()
        {
            m_NextButton.onClick.RemoveListener(OnNextClicked);
            base.OnDisable();
        }

        private void OnNextClicked()
        {
            m_LevelFlow.Next();
        }
    }
}
