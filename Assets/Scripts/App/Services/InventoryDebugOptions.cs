#if !DISABLE_SRDEBUGGER && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.ComponentModel;
using GhostPalsSort.Config.Inventory;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Services;
using MessagePipe;
using SRDebugger;
using SRDebugger.Services;
using VContainer.Unity;

namespace GhostPalsSort.App.Services
{
    /// <summary>
    /// SRDebugger's Options tab for the booster inventory (editor and development builds): set an amount, add five,
    /// or return every item to its catalog start amount. Listed as an option container while the game scope lives.
    /// </summary>
    public sealed class InventoryDebugOptions : IStartable, IDisposable, INotifyPropertyChanged
    {
        private const string k_Category = "Inventory";
        private const int k_Step = 5;

        private readonly IInventoryService m_Inventory;
        private readonly InventoryItemCatalog m_Catalog;
        private readonly IDisposable m_Subscription;
        private bool m_Listed;

        public InventoryDebugOptions(
            IInventoryService inventory, InventoryItemCatalog catalog, ISubscriber<InventoryChangedMessage> changed)
        {
            m_Inventory = inventory;
            m_Catalog = catalog;
            m_Subscription = changed.Subscribe(OnChanged);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        [Category(k_Category)]
        [DisplayName("Undo Amount")]
        [Sort(0)]
        public int UndoAmount
        {
            get => m_Inventory.GetAmount(InventoryItemType.Undo);
            set => m_Inventory.Set(InventoryItemType.Undo, value);
        }

        [Category(k_Category)]
        [DisplayName("Extra Tube Amount")]
        [Sort(1)]
        public int ExtraTubeAmount
        {
            get => m_Inventory.GetAmount(InventoryItemType.ExtraTube);
            set => m_Inventory.Set(InventoryItemType.ExtraTube, value);
        }

        [Browsable(false)]
        public void Start()
        {
            IDebugService panel = SRDebug.Instance;
            if (panel != null)
            {
                panel.AddOptionContainer(this);
                m_Listed = true;
            }
        }

        [Browsable(false)]
        public void Dispose()
        {
            m_Subscription.Dispose();
            if (!m_Listed)
            {
                return;
            }

            m_Listed = false;
            IDebugService panel = SRDebug.Instance;
            if (panel != null)
            {
                panel.RemoveOptionContainer(this);
            }
        }

        [Category(k_Category)]
        [DisplayName("+5 Undo")]
        [Sort(2)]
        public void AddUndo()
        {
            m_Inventory.Add(InventoryItemType.Undo, k_Step);
        }

        [Category(k_Category)]
        [DisplayName("+5 Extra Tube")]
        [Sort(3)]
        public void AddExtraTube()
        {
            m_Inventory.Add(InventoryItemType.ExtraTube, k_Step);
        }

        [Category(k_Category)]
        [DisplayName("Reset To Start Amounts")]
        [Sort(4)]
        public void ResetToStart()
        {
            m_Inventory.Set(InventoryItemType.Undo, m_Catalog.GetStartAmount(InventoryItemType.Undo));
            m_Inventory.Set(InventoryItemType.ExtraTube, m_Catalog.GetStartAmount(InventoryItemType.ExtraTube));
        }

        private void OnChanged(InventoryChangedMessage message)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(
                message.Type == InventoryItemType.Undo ? nameof(UndoAmount) : nameof(ExtraTubeAmount)));
        }
    }
}
#endif
