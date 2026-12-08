using GhostPalsSort.Presentation.Pal;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests
{
    [TestFixture]
    public sealed class TravelRouteTests
    {
        private const float k_Eps = 0.0001f;

        // Rise 2 (y 1 -> 3), cross 2 (x 0 -> 2), drop 2 (y 3 -> 1): each leg is a third of the route.
        private static readonly TravelRoute s_OverRims =
            TravelRoute.OverRims(new Vector3(0f, 1f, 0f), new Vector3(2f, 1f, 0f), 3f, 2f, 2.5f);

        // Straight

        [Test]
        public void Straight_Halfway_IsMidpoint()
        {
            TravelRoute route = TravelRoute.Straight(Vector3.zero, new Vector3(2f, 4f, 0f));

            Vector3 position = route.Evaluate(0.5f, out bool inAir);

            Assert.That((Vector3.Distance(position, new Vector3(1f, 2f, 0f)) < k_Eps, inAir), Is.EqualTo((true, false)));
        }

        [Test]
        public void Straight_FromBehind_EasesDepthToTheEnd()
        {
            TravelRoute route = TravelRoute.Straight(new Vector3(0f, 0.5f, 0.3f), new Vector3(0f, 0.5f, 0f));

            Vector3 position = route.Evaluate(0.5f, out _);

            Assert.That(position.z, Is.EqualTo(0.15f).Within(k_Eps));
        }

        [Test]
        public void Straight_FromAirborne_KeepsStartDepthAndStaysInAir()
        {
            TravelRoute route = TravelRoute.Straight(new Vector3(0f, 0f, -0.6f), new Vector3(0f, 1f, 0f));

            Vector3 position = route.Evaluate(1f, out bool inAir);

            Assert.That((position.z, inAir), Is.EqualTo((-0.6f, true)));
        }

        [Test]
        public void Straight_ControlsDepth()
        {
            Assert.That(TravelRoute.Straight(Vector3.zero, Vector3.one).ControlsDepth, Is.True);
        }

        [Test]
        public void Straight_StartFlags_ReadTheStartDepth()
        {
            TravelRoute behind = TravelRoute.Straight(new Vector3(0f, 0f, 0.3f), Vector3.zero);
            TravelRoute airborne = TravelRoute.Straight(new Vector3(0f, 0f, -0.6f), Vector3.zero);

            Assert.That((behind.StartsBehind, behind.StartsAirborne, airborne.StartsBehind, airborne.StartsAirborne),
                Is.EqualTo((true, false, false, true)));
        }

        // Over the rims

        [TestCase(0f, 0f, 1f, false)]
        [TestCase(0.25f, 0f, 2.5f, true)]
        [TestCase(0.5f, 1f, 3f, true)]
        [TestCase(0.75f, 2f, 2.5f, false)]
        [TestCase(1f, 2f, 1f, false)]
        public void OverRims_RisesCrossesAndDrops(float progress, float expectedX, float expectedY, bool expectedInAir)
        {
            Vector3 position = s_OverRims.Evaluate(progress, out bool inAir);

            Assert.That((Vector2.Distance(position, new Vector2(expectedX, expectedY)) < k_Eps, inAir),
                Is.EqualTo((true, expectedInAir)));
        }

        [Test]
        public void OverRims_PastTheEnd_ClampsToEnd()
        {
            Vector3 position = s_OverRims.Evaluate(1.5f, out _);

            Assert.That(Vector2.Distance(position, new Vector2(2f, 1f)), Is.LessThan(k_Eps));
        }

        [Test]
        public void OverRims_LeavesDepthToTheAirborneFlag()
        {
            Assert.That(s_OverRims.ControlsDepth, Is.False);
        }

        [Test]
        public void OverRims_ZeroLengthRoute_StaysAtStart()
        {
            var start = new Vector3(1f, 2f, 0f);
            TravelRoute route = TravelRoute.OverRims(start, start, 2f, 0f, 0f);

            Vector3 position = route.Evaluate(0.5f, out _);

            Assert.That(Vector2.Distance(position, new Vector2(1f, 2f)), Is.LessThan(k_Eps));
        }
    }
}
