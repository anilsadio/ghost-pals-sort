using System.Collections.Generic;
using System.Text.RegularExpressions;
using GhostPalsSort.Presentation.Ui.Popups;
using GhostPalsSort.Tests.Fixtures.Popups;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GhostPalsSort.Presentation.Tests.Popups
{
    [TestFixture]
    public sealed class PopupCatalogTests
    {
        private PopupTestRig m_Rig;

        [SetUp]
        public void SetUp()
        {
            m_Rig = new PopupTestRig();
        }

        [TearDown]
        public void TearDown()
        {
            m_Rig.DestroyAll();
        }

        [Test]
        public void TryGetPrefab_RegisteredType_ReturnsItsPrefab()
        {
            FakeSecondPopup prefab = m_Rig.CreatePopupTemplate<FakeSecondPopup>();
            PopupCatalog catalog = m_Rig.CreateCatalog(
                m_Rig.CreateInfo(m_Rig.CreatePopupTemplate<FakeFirstPopup>()),
                m_Rig.CreateInfo(prefab));

            bool found = catalog.TryGetPrefab(typeof(FakeSecondPopup), out Popup result);

            Assert.That(found, Is.True);
            Assert.That(result, Is.SameAs(prefab));
        }

        [Test]
        public void TryGetPrefab_UnregisteredType_LogsErrorAndFails()
        {
            PopupCatalog catalog = m_Rig.CreateCatalog(m_Rig.CreateInfo(m_Rig.CreatePopupTemplate<FakeFirstPopup>()));
            LogAssert.Expect(LogType.Error, new Regex("No popup registered for FakeSecondPopup"));

            bool found = catalog.TryGetPrefab(typeof(FakeSecondPopup), out Popup result);

            Assert.That(found, Is.False);
            Assert.That(result, Is.Null);
        }

        [Test]
        public void CollectProblems_DuplicateType_ReportsTheRepeat()
        {
            PopupCatalog catalog = m_Rig.CreateCatalog(
                m_Rig.CreateInfo(m_Rig.CreatePopupTemplate<FakeFirstPopup>()),
                m_Rig.CreateInfo(m_Rig.CreatePopupTemplate<FakeFirstPopup>()));
            var problems = new List<string>();

            catalog.CollectProblems(problems);

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("repeats FakeFirstPopup"));
        }

        [Test]
        public void CollectProblems_EmptyEntry_ReportsIt()
        {
            PopupCatalog catalog = m_Rig.CreateCatalog(
                m_Rig.CreateInfo(m_Rig.CreatePopupTemplate<FakeFirstPopup>()),
                m_Rig.CreateInfo(null));
            var problems = new List<string>();

            catalog.CollectProblems(problems);

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("no popup prefab"));
        }

        [Test]
        public void CollectProblems_DistinctTypes_ReportsNothing()
        {
            PopupCatalog catalog = m_Rig.CreateCatalog(
                m_Rig.CreateInfo(m_Rig.CreatePopupTemplate<FakeFirstPopup>()),
                m_Rig.CreateInfo(m_Rig.CreatePopupTemplate<FakeSecondPopup>()));
            var problems = new List<string>();

            catalog.CollectProblems(problems);

            Assert.That(problems, Is.Empty);
        }
    }
}
