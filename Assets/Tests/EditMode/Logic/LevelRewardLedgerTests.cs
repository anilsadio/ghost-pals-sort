using GhostPalsSort.Logic.Services;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class LevelRewardLedgerTests
    {
        private FakeInventoryService m_Inventory;
        private FakeLevelRewardTable m_Table;
        private LevelRewardLedger m_Ledger;

        [SetUp]
        public void SetUp()
        {
            m_Inventory = new FakeInventoryService(0, 0);
            m_Table = new FakeLevelRewardTable()
                .With(3, new LevelRewardLine(InventoryItemType.Undo, 1), new LevelRewardLine(InventoryItemType.ExtraTube, 1))
                .With(7, new LevelRewardLine(InventoryItemType.Undo, 2), new LevelRewardLine(InventoryItemType.ExtraTube, 0));
            m_Ledger = new LevelRewardLedger(m_Table, m_Inventory);
        }

        [Test]
        public void Grant_PaysEveryLineIntoTheInventory()
        {
            m_Ledger.Grant(3);

            Assert.That(m_Inventory.GetAmount(InventoryItemType.Undo), Is.EqualTo(1));
            Assert.That(m_Inventory.GetAmount(InventoryItemType.ExtraTube), Is.EqualTo(1));
            Assert.That(m_Ledger.Pending.Count, Is.EqualTo(2));
        }

        [Test]
        public void Grant_SkipsLinesWithZeroCount()
        {
            m_Ledger.Grant(7);

            Assert.That(m_Inventory.GetAmount(InventoryItemType.ExtraTube), Is.EqualTo(0));
            Assert.That(m_Ledger.Pending.Count, Is.EqualTo(1));
            Assert.That(m_Ledger.Pending[0].Item, Is.EqualTo(InventoryItemType.Undo));
        }

        [Test]
        public void Grant_NoRow_PaysNothing()
        {
            m_Ledger.Grant(5);

            Assert.That(m_Inventory.GetAmount(InventoryItemType.Undo), Is.EqualTo(0));
            Assert.That(m_Ledger.Pending, Is.Empty);
        }

        [Test]
        public void Grant_TwiceBeforeAPopup_SumsPendingPerItemInFirstSeenOrder()
        {
            m_Ledger.Grant(3);
            m_Ledger.Grant(7);

            Assert.That(m_Ledger.Pending.Count, Is.EqualTo(2));
            Assert.That(m_Ledger.Pending[0].Item, Is.EqualTo(InventoryItemType.Undo));
            Assert.That(m_Ledger.Pending[0].Count, Is.EqualTo(3));
            Assert.That(m_Ledger.Pending[1].Item, Is.EqualTo(InventoryItemType.ExtraTube));
            Assert.That(m_Ledger.Pending[1].Count, Is.EqualTo(1));
            Assert.That(m_Inventory.GetAmount(InventoryItemType.Undo), Is.EqualTo(3));
        }

        [Test]
        public void ClearPending_EmptiesThePendingButKeepsTheStock()
        {
            m_Ledger.Grant(3);

            m_Ledger.ClearPending();

            Assert.That(m_Ledger.Pending, Is.Empty);
            Assert.That(m_Inventory.GetAmount(InventoryItemType.Undo), Is.EqualTo(1));
        }
    }
}
