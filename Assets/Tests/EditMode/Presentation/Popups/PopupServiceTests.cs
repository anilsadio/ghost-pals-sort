using System.Text.RegularExpressions;
using GhostPalsSort.Presentation.Ui.Popups;
using GhostPalsSort.Tests.Fixtures.Popups;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace GhostPalsSort.Presentation.Tests.Popups
{
    [TestFixture]
    public sealed class PopupServiceTests
    {
        private PopupTestRig m_Rig;
        private PopupRoot m_Root;
        private PopupService m_Service;

        [SetUp]
        public void SetUp()
        {
            m_Rig = new PopupTestRig();
            m_Root = m_Rig.CreateRoot();
            PopupCatalog catalog = m_Rig.CreateCatalog(
                m_Rig.CreateInfo(m_Rig.CreatePopupTemplate<FakeFirstPopup>()),
                m_Rig.CreateInfo(m_Rig.CreatePopupTemplate<FakeSecondPopup>()),
                m_Rig.CreateInfo(m_Rig.CreatePopupTemplate<FakeCoveringPopup>()));
            IObjectResolver resolver = new ContainerBuilder().Build();
            m_Service = new PopupService(catalog, m_Root, resolver);
        }

        [TearDown]
        public void TearDown()
        {
            m_Service.CloseAll();
            m_Service.Dispose();
            m_Rig.DestroyAll();
        }

        [Test]
        public void Show_FirstTime_CreatesPopupUnderRootAndOpensIt()
        {
            FakeFirstPopup popup = m_Service.Show<FakeFirstPopup>();

            Assert.That(popup, Is.Not.Null);
            Assert.That(popup.transform.parent, Is.SameAs(m_Root.Content));
            Assert.That(popup.IsOpen, Is.True);
            Assert.That(popup.gameObject.activeSelf, Is.True);
            Assert.That(m_Root.Canvas.enabled, Is.True);
        }

        [Test]
        public void Show_Again_ReusesTheSameInstance()
        {
            FakeFirstPopup first = m_Service.Show<FakeFirstPopup>();
            m_Service.Close(first);
            FakeFirstPopup second = m_Service.Show<FakeFirstPopup>();

            Assert.That(second, Is.SameAs(first));
            Assert.That(m_Root.Content.childCount, Is.EqualTo(1));
        }

        [Test]
        public void Show_PutsPopupOnTopAndLastSibling()
        {
            FakeFirstPopup first = m_Service.Show<FakeFirstPopup>();
            FakeSecondPopup second = m_Service.Show<FakeSecondPopup>();

            Assert.That(m_Service.Top, Is.SameAs(second));
            Assert.That(second.transform.GetSiblingIndex(), Is.EqualTo(m_Root.Content.childCount - 1));

            m_Service.Show<FakeFirstPopup>();

            Assert.That(m_Service.Top, Is.SameAs(first));
            Assert.That(first.transform.GetSiblingIndex(), Is.EqualTo(m_Root.Content.childCount - 1));
        }

        [Test]
        public void CloseTop_LeavesThePopupBelowOnTop()
        {
            FakeFirstPopup first = m_Service.Show<FakeFirstPopup>();
            m_Service.Show<FakeSecondPopup>();

            m_Service.CloseTop();

            Assert.That(m_Service.Top, Is.SameAs(first));
            Assert.That(m_Service.IsOpen<FakeSecondPopup>(), Is.False);
            Assert.That(m_Service.IsOpen<FakeFirstPopup>(), Is.True);
        }

        [Test]
        public void Show_OverPopup_KeepsItVisibleUnlessTheNewOneHidesPrevious()
        {
            FakeFirstPopup first = m_Service.Show<FakeFirstPopup>();
            m_Service.Show<FakeSecondPopup>();

            Assert.That(first.gameObject.activeSelf, Is.True);

            m_Service.Show<FakeCoveringPopup>();

            Assert.That(m_Service.Top, Is.TypeOf<FakeCoveringPopup>());
            Assert.That(m_Service.IsOpen<FakeSecondPopup>(), Is.True);
        }

        [Test]
        public void Close_PopupThatHidPrevious_RevealsThePreviousOne()
        {
            FakeFirstPopup first = m_Service.Show<FakeFirstPopup>();
            FakeCoveringPopup covering = m_Service.Show<FakeCoveringPopup>();

            Assert.That(first.gameObject.activeSelf, Is.False);
            Assert.That(first.IsOpen, Is.True);

            m_Service.Close(covering);

            Assert.That(m_Service.Top, Is.SameAs(first));
            Assert.That(first.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void PopupClosingItself_LeavesTheStack()
        {
            FakeFirstPopup popup = m_Service.Show<FakeFirstPopup>();

            popup.Close();

            Assert.That(m_Service.HasOpenPopup, Is.False);
            Assert.That(m_Service.Top, Is.Null);
            Assert.That(popup.IsOpen, Is.False);
        }

        [Test]
        public void CloseOfType_ClosesOnlyWhenCreated()
        {
            m_Service.Close<FakeSecondPopup>();
            m_Service.Show<FakeSecondPopup>();

            m_Service.Close<FakeSecondPopup>();

            Assert.That(m_Service.IsOpen<FakeSecondPopup>(), Is.False);
            Assert.That(m_Service.HasOpenPopup, Is.False);
        }

        [Test]
        public void CloseAll_EmptiesTheStackHidesPopupsAndDisablesTheCanvas()
        {
            FakeFirstPopup first = m_Service.Show<FakeFirstPopup>();
            FakeSecondPopup second = m_Service.Show<FakeSecondPopup>();

            m_Service.CloseAll();

            Assert.That(m_Service.HasOpenPopup, Is.False);
            Assert.That(first.IsOpen, Is.False);
            Assert.That(second.IsOpen, Is.False);
            Assert.That(first.gameObject.activeSelf, Is.False);
            Assert.That(second.gameObject.activeSelf, Is.False);
            Assert.That(first.GetComponent<CanvasGroup>().alpha, Is.EqualTo(0f));
            Assert.That(m_Root.Canvas.enabled, Is.False);
        }

        [Test]
        public void Show_UnregisteredType_LogsErrorAndReturnsNull()
        {
            LogAssert.Expect(LogType.Error, new Regex("No popup registered for FakeUnregisteredPopup"));

            FakeUnregisteredPopup popup = m_Service.Show<FakeUnregisteredPopup>();

            Assert.That(popup, Is.Null);
            Assert.That(m_Service.HasOpenPopup, Is.False);
            Assert.That(m_Root.Content.childCount, Is.EqualTo(0));
        }
    }
}
