using System.Collections.Generic;
using GhostPalsSort.Config.Inventory;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Logic.Session;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    public sealed class LevelCompletePopup : Popup
    {
        [SerializeField] private Button m_NextButton;
        [SerializeField] private GameObject m_RewardRow;
        [SerializeField] private RewardItemView[] m_RewardSlots = new RewardItemView[0];

        private ILevelFlow m_LevelFlow;
        private IRewardSummary m_Rewards;
        private InventoryItemCatalog m_ItemCatalog;

        [Inject]
        public void Construct(ILevelFlow levelFlow, IRewardSummary rewards, InventoryItemCatalog itemCatalog)
        {
            m_LevelFlow = levelFlow;
            m_Rewards = rewards;
            m_ItemCatalog = itemCatalog;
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

        protected override void OnOpening()
        {
            FillRewards();
            m_Rewards.ClearPending();
        }

        private void FillRewards()
        {
            IReadOnlyList<LevelRewardLine> pending = m_Rewards.Pending;
            int shown = 0;
            for (int lineIndex = 0; lineIndex < pending.Count && shown < m_RewardSlots.Length; lineIndex++)
            {
                if (!m_ItemCatalog.TryGetInfo(pending[lineIndex].Item, out InventoryItemInfo info))
                {
                    continue;
                }

                m_RewardSlots[shown].Show(info.Icon, pending[lineIndex].Count);
                shown++;
            }

            for (int slotIndex = shown; slotIndex < m_RewardSlots.Length; slotIndex++)
            {
                m_RewardSlots[slotIndex].Hide();
            }

            m_RewardRow.SetActive(shown > 0);
        }

        private void OnNextClicked()
        {
            m_LevelFlow.Next();
        }
    }
}
