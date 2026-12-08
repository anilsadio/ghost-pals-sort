using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Layout;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests
{
    [TestFixture]
    public sealed class TubeShapeTests
    {
        private const float k_Eps = 0.0001f;

        // Tube width 1, slot 0.5, base 0.2, rim 0.1, headroom 0.3; giver ratio 1.15, slot y 0.5, spawn z 0.3 (defaults).
        private static readonly LayoutMetrics s_Metrics = new LayoutMetrics(1f, 0.5f, 0.2f, 0.1f, 0.3f);

        // TubeShapes

        [TestCase(TubeKind.Target)]
        [TestCase(TubeKind.Reserve)]
        public void For_GlassKinds_ReturnsStandardShape(TubeKind kind)
        {
            Assert.That(TubeShapes.For(kind), Is.SameAs(StandardTubeShape.Instance));
        }

        [Test]
        public void For_Giver_ReturnsArchShape()
        {
            Assert.That(TubeShapes.For(TubeKind.Giver), Is.SameAs(GiverArchShape.Instance));
        }

        // StandardTubeShape

        [TestCase(0, 0.45f)]
        [TestCase(2, 1.45f)]
        public void Standard_SlotLocalPosition_SitsMidSlotAboveTheBase(int slot, float expectedY)
        {
            Vector3 position = StandardTubeShape.Instance.SlotLocalPosition(slot, s_Metrics);

            Assert.That(Vector3.Distance(position, new Vector3(0f, expectedY, 0f)), Is.LessThan(k_Eps));
        }

        [Test]
        public void Standard_SpawnLocalPosition_EqualsSlot()
        {
            Assert.That(StandardTubeShape.Instance.SpawnLocalPosition(3, s_Metrics),
                Is.EqualTo(StandardTubeShape.Instance.SlotLocalPosition(3, s_Metrics)));
        }

        [Test]
        public void Standard_RimTopLocalY_IsBasePlusSlotsPlusRim()
        {
            Assert.That(StandardTubeShape.Instance.RimTopLocalY(4, s_Metrics), Is.EqualTo(2.3f).Within(k_Eps));
        }

        [Test]
        public void Standard_BoundsRect_IsBottomCenteredTubeRect()
        {
            Rect bounds = StandardTubeShape.Instance.BoundsRect(new Vector2(3f, 1f), 4, s_Metrics);

            Assert.That(Vector4.Distance(new Vector4(bounds.x, bounds.y, bounds.width, bounds.height), new Vector4(2.5f, 1f, 1f, 2.3f)),
                Is.LessThan(k_Eps));
        }

        [Test]
        public void Standard_Body_IsGlass()
        {
            Assert.That(StandardTubeShape.Instance.Body, Is.EqualTo(TubeBody.Glass));
        }

        // GiverArchShape

        [TestCase(0, 0.5f)]
        [TestCase(1, 1f)]
        public void Giver_SlotLocalPosition_StandsOnTheArchPlate(int slot, float expectedY)
        {
            Vector3 position = GiverArchShape.Instance.SlotLocalPosition(slot, s_Metrics);

            Assert.That(Vector3.Distance(position, new Vector3(0f, expectedY, 0f)), Is.LessThan(k_Eps));
        }

        [Test]
        public void Giver_SpawnLocalPosition_IsSlotBehindTheArch()
        {
            Vector3 position = GiverArchShape.Instance.SpawnLocalPosition(0, s_Metrics);

            Assert.That(Vector3.Distance(position, new Vector3(0f, 0.5f, 0.3f)), Is.LessThan(k_Eps));
        }

        [Test]
        public void Giver_RimTopLocalY_IsArchHeight()
        {
            float expected = BoardLayout.GiverWidth(s_Metrics) * 1530f / 1052f;

            Assert.That(GiverArchShape.Instance.RimTopLocalY(1, s_Metrics), Is.EqualTo(expected).Within(k_Eps));
        }

        [Test]
        public void Giver_RimTopLocalY_GrowsOneSlotHeightPerSlot()
        {
            float one = GiverArchShape.Instance.RimTopLocalY(1, s_Metrics);
            float three = GiverArchShape.Instance.RimTopLocalY(3, s_Metrics);

            Assert.That(three - one, Is.EqualTo(2f * s_Metrics.SlotHeight).Within(k_Eps));
        }

        [Test]
        public void Giver_SixSlots_ArchAndBoundsGrowWithTheSlots()
        {
            float four = GiverArchShape.Instance.RimTopLocalY(4, s_Metrics);
            float six = GiverArchShape.Instance.RimTopLocalY(6, s_Metrics);
            Rect fourBounds = GiverArchShape.Instance.BoundsRect(Vector2.zero, 4, s_Metrics);
            Rect sixBounds = GiverArchShape.Instance.BoundsRect(Vector2.zero, 6, s_Metrics);

            Assert.That(six - four, Is.EqualTo(2f * s_Metrics.SlotHeight).Within(k_Eps));
            Assert.That(sixBounds.height - fourBounds.height, Is.EqualTo(2f * s_Metrics.SlotHeight).Within(k_Eps));
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(6)]
        public void Giver_BoundsRect_EqualsGiverBoundsForTheCapacity(int capacity)
        {
            Rect bounds = GiverArchShape.Instance.BoundsRect(new Vector2(2f, 1f), capacity, s_Metrics);

            Assert.That(bounds, Is.EqualTo(BoardLayout.GiverBounds(new Vector2(2f, 1f), capacity, s_Metrics)));
        }

        [Test]
        public void Giver_Body_IsArch()
        {
            Assert.That(GiverArchShape.Instance.Body, Is.EqualTo(TubeBody.Arch));
        }
    }
}
