using GhostPalsSort.Presentation.Fx;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests
{
    [TestFixture]
    public sealed class PalTrailPoolTests
    {
        private GameObject m_Template;
        private Transform m_Root;
        private Transform m_Pal;
        private PalTrailPool m_Pool;

        [SetUp]
        public void SetUp()
        {
            m_Template = new GameObject("Trail", typeof(ParticleSystem));
            m_Template.AddComponent<PalTrailFx>();
            m_Root = new GameObject("TrailRoot").transform;
            m_Pal = new GameObject("Pal").transform;
            m_Pool = new PalTrailPool(m_Template.GetComponent<PalTrailFx>(), m_Root, 0f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Pool.Dispose();
            Object.DestroyImmediate(m_Template);
            Object.DestroyImmediate(m_Root.gameObject);
            Object.DestroyImmediate(m_Pal.gameObject);
        }

        [Test]
        public void Constructor_PrewarmsInactiveTrailsUnderTheRoot()
        {
            Assert.That((m_Root.childCount, m_Pool.CountActive), Is.EqualTo((PalTrailPool.k_PrewarmCount, 0)));
        }

        [Test]
        public void Attach_RidesTheTargetAtItsPivot()
        {
            m_Pal.position = new Vector3(1f, 2f, 3f);

            PalTrailFx trail = m_Pool.Attach(m_Pal);

            Assert.That((trail.transform.parent == m_Pal, trail.transform.localPosition, trail.gameObject.activeSelf, m_Pool.CountActive),
                Is.EqualTo((true, Vector3.zero, true, 1)));
        }

        [Test]
        public void Detach_WithoutLinger_ReturnsTheTrailToThePool()
        {
            PalTrailFx trail = m_Pool.Attach(m_Pal);

            m_Pool.Detach(trail);

            Assert.That((trail.transform.parent == m_Root, trail.gameObject.activeSelf, m_Pool.CountActive), Is.EqualTo((true, false, 0)));
        }

        [Test]
        public void ReleaseAll_ReturnsEveryAttachedTrail()
        {
            PalTrailFx first = m_Pool.Attach(m_Pal);
            PalTrailFx second = m_Pool.Attach(m_Pal);

            m_Pool.ReleaseAll();

            Assert.That((first.gameObject.activeSelf, second.gameObject.activeSelf, m_Pool.CountActive, m_Pal.childCount),
                Is.EqualTo((false, false, 0, 0)));
        }

        [Test]
        public void Release_Twice_IsIgnored()
        {
            PalTrailFx trail = m_Pool.Attach(m_Pal);

            m_Pool.Release(trail);
            m_Pool.Release(trail);

            Assert.That(m_Pool.CountActive, Is.Zero);
        }

        [Test]
        public void WithoutAPrefab_AttachReturnsNull()
        {
            using var pool = new PalTrailPool(null, m_Root, 0f);

            Assert.That(pool.Attach(m_Pal), Is.Null);
        }
    }
}
