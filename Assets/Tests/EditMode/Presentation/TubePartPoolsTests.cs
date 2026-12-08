using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Presentation.Tube;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests
{
    [TestFixture]
    public sealed class TubePartPoolsTests
    {
        private const int k_PrewarmTotal = 4 + 4 + 6 + BoardLayout.k_MaxTubes + 4;

        private GameObject m_Templates;
        private Transform m_PoolRoot;
        private Transform m_Tube;
        private TubePartPools m_Pools;

        [SetUp]
        public void SetUp()
        {
            m_Templates = new GameObject("Templates");
            m_PoolRoot = new GameObject("PoolRoot").transform;
            m_Tube = new GameObject("Tube").transform;
            m_Pools = new TubePartPools(
                CreateTemplate<CoverVisual>(),
                CreateTemplate<GiverVisual>(),
                CreateTemplate<ColorLabelVisual>(),
                CreateTemplate<TubeCapVisual>(),
                CreateTemplate<ReserveBadgeVisual>(),
                m_PoolRoot);
        }

        [TearDown]
        public void TearDown()
        {
            m_Pools.Dispose();
            Object.DestroyImmediate(m_Templates);
            Object.DestroyImmediate(m_PoolRoot.gameObject);
            Object.DestroyImmediate(m_Tube.gameObject);
        }

        [Test]
        public void Constructor_PrewarmsInactivePartsUnderTheParent()
        {
            Assert.That(m_PoolRoot.childCount, Is.EqualTo(k_PrewarmTotal));
            Assert.That(ActiveTotal(), Is.Zero);
            for (int childIndex = 0; childIndex < m_PoolRoot.childCount; childIndex++)
            {
                Assert.That(m_PoolRoot.GetChild(childIndex).gameObject.activeSelf, Is.False);
            }
        }

        [Test]
        public void Get_ReturnsAnActivePartOfEachKind()
        {
            CoverVisual cover = m_Pools.GetCover();
            GiverVisual giver = m_Pools.GetGiver();
            ColorLabelVisual label = m_Pools.GetLabel();
            TubeCapVisual cap = m_Pools.GetCap();
            ReserveBadgeVisual badge = m_Pools.GetBadge();

            Assert.That(cover.gameObject.activeSelf && giver.gameObject.activeSelf && label.gameObject.activeSelf
                && cap.gameObject.activeSelf && badge.gameObject.activeSelf, Is.True);
            Assert.That(m_Pools.ActiveCovers, Is.EqualTo(1));
            Assert.That(m_Pools.ActiveGivers, Is.EqualTo(1));
            Assert.That(m_Pools.ActiveLabels, Is.EqualTo(1));
            Assert.That(m_Pools.ActiveCaps, Is.EqualTo(1));
            Assert.That(m_Pools.ActiveBadges, Is.EqualTo(1));
        }

        [Test]
        public void Release_ReturnsThePartInactiveUnderThePoolRoot()
        {
            ColorLabelVisual label = m_Pools.GetLabel();
            label.transform.SetParent(m_Tube, false);

            m_Pools.Release(label);

            Assert.That(label.transform.parent, Is.EqualTo(m_PoolRoot));
            Assert.That(label.gameObject.activeSelf, Is.False);
            Assert.That(m_Pools.ActiveLabels, Is.Zero);
        }

        [Test]
        public void ReleaseAll_LeavesNoActiveParts()
        {
            CoverVisual cover = m_Pools.GetCover();
            GiverVisual giver = m_Pools.GetGiver();
            TubeCapVisual cap = m_Pools.GetCap();
            ReserveBadgeVisual badge = m_Pools.GetBadge();

            m_Pools.Release(cover);
            m_Pools.Release(giver);
            m_Pools.Release(cap);
            m_Pools.Release(badge);

            Assert.That(ActiveTotal(), Is.Zero);
            Assert.That(m_PoolRoot.childCount, Is.EqualTo(k_PrewarmTotal));
        }

        [Test]
        public void ReleasedCap_IsUnplaced_SoShowDoesNothingUntilPlacedAgain()
        {
            TubeCapVisual cap = m_Pools.GetCap();
            cap.Place(1f, 1f, 0.5f, 0.2f, 0.25f, 0f);
            m_Pools.Release(cap);

            TubeCapVisual reused = m_Pools.GetCap();
            reused.gameObject.SetActive(false);
            reused.Show();
            bool shownUnplaced = reused.gameObject.activeSelf;
            reused.Place(2f, 1f, 0.5f, 0.2f, 0.25f, 0f);
            reused.Show();

            Assert.That(shownUnplaced, Is.False);
            Assert.That(reused.gameObject.activeSelf, Is.True);
            Assert.That(reused.transform.localPosition.y, Is.EqualTo(2f));
        }

        [Test]
        public void Dispose_DestroysEveryPart()
        {
            m_Pools.GetCover();
            m_Pools.Dispose();

            Assert.That(m_PoolRoot.childCount, Is.Zero);
        }

        private int ActiveTotal()
        {
            return m_Pools.ActiveCovers + m_Pools.ActiveGivers + m_Pools.ActiveLabels + m_Pools.ActiveCaps + m_Pools.ActiveBadges;
        }

        private T CreateTemplate<T>() where T : Component
        {
            var template = new GameObject(typeof(T).Name);
            template.transform.SetParent(m_Templates.transform, false);
            return template.AddComponent<T>();
        }
    }
}
