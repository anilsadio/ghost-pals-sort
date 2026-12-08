using GhostPalsSort.Logic.Services;
using UnityEngine;

namespace GhostPalsSort.Config.Inventory
{
    // Design data of one inventory item: how the editor window and debug menu name it, its icon and the amount a new
    // player starts with.
    [CreateAssetMenu(menuName = "GhostPalsSort/Inventory Item Info", fileName = "InventoryItemInfo")]
    public sealed class InventoryItemInfo : ScriptableObject
    {
        [SerializeField] private InventoryItemType m_Type;
        [SerializeField] private string m_DisplayName;
        [SerializeField] private Sprite m_Icon;
        [SerializeField, Min(0)] private int m_StartAmount;

        public InventoryItemType Type => m_Type;
        public string DisplayName => m_DisplayName;
        public Sprite Icon => m_Icon;
        public int StartAmount => m_StartAmount;
    }
}
