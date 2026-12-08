using GhostPalsSort.Logic.Session;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    public sealed class NoMovesPopup : Popup
    {
        [SerializeField] private Button m_RestartButton;

        private ILevelFlow m_LevelFlow;

        [Inject]
        public void Construct(ILevelFlow levelFlow)
        {
            m_LevelFlow = levelFlow;
        }

        private void OnEnable()
        {
            m_RestartButton.onClick.AddListener(OnRestartClicked);
        }

        protected override void OnDisable()
        {
            m_RestartButton.onClick.RemoveListener(OnRestartClicked);
            base.OnDisable();
        }

        private void OnRestartClicked()
        {
            m_LevelFlow.Restart();
        }
    }
}
