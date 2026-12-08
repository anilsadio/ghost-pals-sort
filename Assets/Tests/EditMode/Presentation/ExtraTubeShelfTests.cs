using GhostPalsSort.Presentation.Layout;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests
{
    [TestFixture]
    public sealed class ExtraTubeShelfTests
    {
        private const float k_Ratio = 1.5f;
        private static readonly LayoutMetrics s_Metrics = new LayoutMetrics(1f, 0.5f, 0.2f, 0.1f, 0.3f);

        [Test]
        public void NoShelves_PlansANaturalShelfUnderTheTube()
        {
            bool added = ExtraTubeShelf.TryPlan(default, default, new Vector2(2f, -3f), s_Metrics, k_Ratio, out Vector2 position);

            Assert.That(added, Is.True);
            Assert.That(position.x, Is.EqualTo(2f));
            Assert.That(position.y, Is.EqualTo(-3f + ExtraTubeShelf.k_TopAboveTubeBase).Within(0.0001f));
        }

        [Test]
        public void ShelfAtTheSameHeightUnderTheTube_NeedsNoExtraShelf()
        {
            var shelves = new[] { new Vector2(2.2f, -3f + ExtraTubeShelf.k_TopAboveTubeBase) };

            bool added = ExtraTubeShelf.TryPlan(shelves, default, new Vector2(2f, -3f), s_Metrics, k_Ratio, out _);

            Assert.That(added, Is.False);
        }

        [Test]
        public void WideShelfCarriesTheTubeFarFromItsCenter()
        {
            var shelves = new[] { new Vector2(0f, 0.25f) };
            var widths = new[] { 4f };

            bool added = ExtraTubeShelf.TryPlan(shelves, widths, new Vector2(2.5f, 0f), s_Metrics, k_Ratio, out _);

            Assert.That(added, Is.False);
        }

        [Test]
        public void ShelfAtAnotherHeight_DoesNotCarryTheTube()
        {
            var shelves = new[] { new Vector2(2f, 3f) };

            bool added = ExtraTubeShelf.TryPlan(shelves, default, new Vector2(2f, -3f), s_Metrics, k_Ratio, out _);

            Assert.That(added, Is.True);
        }

        [Test]
        public void ShelfBesideTheTube_DoesNotCarryIt()
        {
            var shelves = new[] { new Vector2(-2f, -3f + ExtraTubeShelf.k_TopAboveTubeBase) };

            bool added = ExtraTubeShelf.TryPlan(shelves, default, new Vector2(2f, -3f), s_Metrics, k_Ratio, out _);

            Assert.That(added, Is.True);
        }

        [Test]
        public void SlightlyOffHeightShelf_WithinToleranceCarriesTheTube()
        {
            var shelves = new[] { new Vector2(2f, -3f + ExtraTubeShelf.k_TopAboveTubeBase + 0.05f) };

            bool added = ExtraTubeShelf.TryPlan(shelves, default, new Vector2(2f, -3f), s_Metrics, k_Ratio, out _);

            Assert.That(added, Is.False);
        }
    }
}
