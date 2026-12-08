using System.Collections.Generic;
using GhostPalsSort.App.Services;
using GhostPalsSort.Config.Inventory;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Services;
using MessagePipe;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.App.Tests
{
    [TestFixture]
    public sealed class PlayerPrefsInventoryServiceTests
    {
        private const string k_TestKey = "gps.test.inventory";

        private InventoryItemCatalog m_Catalog;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(k_TestKey);
            m_Catalog = ScriptableObject.CreateInstance<InventoryItemCatalog>();
            SetItems(Info(InventoryItemType.Undo, 5), Info(InventoryItemType.ExtraTube, 3));
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(k_TestKey);
            for (int itemIndex = 0; itemIndex < m_Catalog.Items.Count; itemIndex++)
            {
                Object.DestroyImmediate(m_Catalog.Items[itemIndex]);
            }

            Object.DestroyImmediate(m_Catalog);
        }

        [Test]
        public void FirstLaunch_GrantsCatalogStartAmounts()
        {
            var service = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);

            Assert.That(
                (service.GetAmount(InventoryItemType.Undo), service.GetAmount(InventoryItemType.ExtraTube)),
                Is.EqualTo((5, 3)));
        }

        [Test]
        public void SecondLaunch_DoesNotGrantAgain()
        {
            var first = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);
            first.TrySpend(InventoryItemType.Undo, 5);

            var second = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);

            Assert.That(second.GetAmount(InventoryItemType.Undo), Is.EqualTo(0));
        }

        [Test]
        public void SaveRoundTrip_KeepsEveryAmount()
        {
            var first = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);
            first.Set(InventoryItemType.Undo, 12);
            first.Add(InventoryItemType.ExtraTube, 4);

            var second = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);

            Assert.That(
                (second.GetAmount(InventoryItemType.Undo), second.GetAmount(InventoryItemType.ExtraTube)),
                Is.EqualTo((12, 7)));
        }

        [Test]
        public void TrySpend_EnoughStock_RemovesItAndReturnsTrue()
        {
            var service = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);

            bool spent = service.TrySpend(InventoryItemType.Undo, 2);

            Assert.That((spent, service.GetAmount(InventoryItemType.Undo)), Is.EqualTo((true, 3)));
        }

        [Test]
        public void TrySpend_NotEnoughStock_ChangesNothing()
        {
            var service = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);

            bool spent = service.TrySpend(InventoryItemType.ExtraTube, 4);

            Assert.That((spent, service.GetAmount(InventoryItemType.ExtraTube)), Is.EqualTo((false, 3)));
        }

        [Test]
        public void Set_Negative_ClampsToZero()
        {
            var service = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);

            service.Set(InventoryItemType.Undo, -3);

            Assert.That(service.GetAmount(InventoryItemType.Undo), Is.EqualTo(0));
        }

        [Test]
        public void Add_Negative_NeverGoesBelowZero()
        {
            var service = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);

            service.Add(InventoryItemType.Undo, -50);

            Assert.That(service.GetAmount(InventoryItemType.Undo), Is.EqualTo(0));
        }

        [Test]
        public void Set_Changed_PublishesTheNewAmount_NotWhenUnchanged()
        {
            var publisher = new RecordingPublisher();
            var service = new PlayerPrefsInventoryService(m_Catalog, publisher, k_TestKey);

            service.Set(InventoryItemType.Undo, 5);
            service.TrySpend(InventoryItemType.Undo, 1);

            Assert.That(
                (publisher.Messages.Count, publisher.Messages[0].Type, publisher.Messages[0].Amount),
                Is.EqualTo((1, InventoryItemType.Undo, 4)));
        }

        [Test]
        public void CorruptSave_GrantsStartAmountsAndOverwritesIt()
        {
            PlayerPrefs.SetString(k_TestKey, "{not json");

            var service = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);
            var reloaded = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);

            Assert.That(
                (service.GetAmount(InventoryItemType.Undo), reloaded.GetAmount(InventoryItemType.ExtraTube)),
                Is.EqualTo((5, 3)));
        }

        [Test]
        public void ItemAddedToTheCatalogLater_IsGrantedWithoutTouchingTheOthers()
        {
            SetItems(Info(InventoryItemType.Undo, 5));
            var first = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);
            first.Set(InventoryItemType.Undo, 1);
            SetItems(Info(InventoryItemType.Undo, 5), Info(InventoryItemType.ExtraTube, 3));

            var second = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);

            Assert.That(
                (second.GetAmount(InventoryItemType.Undo), second.GetAmount(InventoryItemType.ExtraTube)),
                Is.EqualTo((1, 3)));
        }

        [Test]
        public void ClearedSave_GrantsStartAmountsAgain()
        {
            var first = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);
            first.Set(InventoryItemType.Undo, 0);
            PlayerPrefs.DeleteKey(k_TestKey);

            var second = new PlayerPrefsInventoryService(m_Catalog, null, k_TestKey);

            Assert.That(second.GetAmount(InventoryItemType.Undo), Is.EqualTo(5));
        }

        private sealed class RecordingPublisher : IPublisher<InventoryChangedMessage>
        {
            public readonly List<InventoryChangedMessage> Messages = new();

            public void Publish(InventoryChangedMessage message)
            {
                Messages.Add(message);
            }
        }

        private static InventoryItemInfo Info(InventoryItemType type, int startAmount)
        {
            var info = ScriptableObject.CreateInstance<InventoryItemInfo>();
            var serialized = new UnityEditor.SerializedObject(info);
            serialized.FindProperty("m_Type").intValue = (int)type;
            serialized.FindProperty("m_StartAmount").intValue = startAmount;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return info;
        }

        private void SetItems(params InventoryItemInfo[] items)
        {
            var serialized = new UnityEditor.SerializedObject(m_Catalog);
            UnityEditor.SerializedProperty list = serialized.FindProperty("m_Items");
            list.arraySize = items.Length;
            for (int itemIndex = 0; itemIndex < items.Length; itemIndex++)
            {
                list.GetArrayElementAtIndex(itemIndex).objectReferenceValue = items[itemIndex];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
