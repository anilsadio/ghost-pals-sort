using GhostPalsSort.Presentation.Pal;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests
{
    [TestFixture]
    public sealed class RevealMaterialPoolTests
    {
        private Material m_Source;
        private RevealMaterialPool m_Pool;

        [SetUp]
        public void SetUp()
        {
            m_Source = new Material(Shader.Find("Hidden/InternalErrorShader"));
            m_Pool = new RevealMaterialPool();
        }

        [TearDown]
        public void TearDown()
        {
            m_Pool.Dispose();
            Object.DestroyImmediate(m_Source);
        }

        [Test]
        public void Warm_WithSize_CreatesThatManyFreeClones()
        {
            m_Pool.Warm(m_Source, 3);

            Assert.That((m_Pool.Capacity, m_Pool.FreeCount), Is.EqualTo((3, 3)));
        }

        [Test]
        public void Warm_NullSource_CreatesNothing()
        {
            m_Pool.Warm(null, 3);

            Assert.That(m_Pool.Capacity, Is.EqualTo(0));
        }

        [Test]
        public void Warm_Twice_DoesNotGrowPastSize()
        {
            m_Pool.Warm(m_Source, 3);
            m_Pool.Warm(m_Source, 3);

            Assert.That(m_Pool.Capacity, Is.EqualTo(3));
        }

        [Test]
        public void TryRent_UpToSize_Succeeds()
        {
            m_Pool.Warm(m_Source, 2);

            bool first = m_Pool.TryRent(out _);
            bool second = m_Pool.TryRent(out _);

            Assert.That((first, second), Is.EqualTo((true, true)));
        }

        [Test]
        public void TryRent_BeyondSize_ReturnsFalseAndNull()
        {
            m_Pool.Warm(m_Source, 1);
            m_Pool.TryRent(out _);

            bool rented = m_Pool.TryRent(out Material material);

            Assert.That((rented, material == null), Is.EqualTo((false, true)));
        }

        [Test]
        public void TryRent_EmptyPool_ReturnsFalse()
        {
            Assert.That(m_Pool.TryRent(out _), Is.False);
        }

        [Test]
        public void TryRent_TwoRentals_ReturnDistinctClonesNotTheSource()
        {
            m_Pool.Warm(m_Source, 2);

            m_Pool.TryRent(out Material first);
            m_Pool.TryRent(out Material second);

            Assert.That((first != second, first != m_Source), Is.EqualTo((true, true)));
        }

        [Test]
        public void Return_RentedClone_CanBeRentedAgain()
        {
            m_Pool.Warm(m_Source, 1);
            m_Pool.TryRent(out Material material);

            m_Pool.Return(material);

            Assert.That(m_Pool.TryRent(out Material again) && again == material, Is.True);
        }

        [Test]
        public void Return_SameCloneTwice_DoesNotDuplicateIt()
        {
            m_Pool.Warm(m_Source, 1);
            m_Pool.TryRent(out Material material);

            m_Pool.Return(material);
            m_Pool.Return(material);

            Assert.That(m_Pool.FreeCount, Is.EqualTo(1));
        }

        [Test]
        public void Return_ForeignMaterial_IsIgnored()
        {
            m_Pool.Warm(m_Source, 1);

            m_Pool.Return(m_Source);

            Assert.That(m_Pool.FreeCount, Is.EqualTo(1));
        }

        [Test]
        public void Dispose_ClearsPool()
        {
            m_Pool.Warm(m_Source, 2);

            m_Pool.Dispose();

            Assert.That((m_Pool.Capacity, m_Pool.FreeCount), Is.EqualTo((0, 0)));
        }
    }
}
