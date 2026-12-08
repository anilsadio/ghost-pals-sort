using GhostPalsSort.Presentation.Pal;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests
{
    [TestFixture]
    public sealed class TravelRouteTests
    {
        private const float k_Eps = 0.0001f;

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

        // Arc: start (0, 1), end (2, 1), source rim 2, target rim 2.5, peak 3.

        private const float k_ExitRim = 2f;
        private const float k_EnterRim = 2.5f;
        private const float k_Apex = 3f;

        private static TravelRoute CreateArc()
        {
            return TravelRoute.Arc(new Vector3(0f, 1f, 0f), new Vector3(2f, 1f, 0f), k_Apex, k_ExitRim, k_EnterRim);
        }

        [Test]
        public void Arc_StartsAndEndsAtTheEndpoints()
        {
            TravelRoute route = CreateArc();

            Vector3 start = route.Evaluate(0f, out _);
            Vector3 end = route.Evaluate(1f, out _);

            Assert.That((Vector2.Distance(start, new Vector2(0f, 1f)) < k_Eps, Vector2.Distance(end, new Vector2(2f, 1f)) < k_Eps),
                Is.EqualTo((true, true)));
        }

        [Test]
        public void Arc_LeavesStraightUpAndDropsStraightDown()
        {
            TravelRoute route = CreateArc();

            Vector3 early = route.Evaluate(0.03f, out _);
            Vector3 late = route.Evaluate(0.97f, out _);

            Assert.That((Mathf.Abs(early.x) < 0.02f, Mathf.Abs(late.x - 2f) < 0.02f, early.y > 1.1f, late.y > 1.1f),
                Is.EqualTo((true, true, true, true)));
        }

        [Test]
        public void Arc_PeaksAtTheApexBetweenTheTubes()
        {
            TravelRoute route = CreateArc();

            Vector3 highest = route.Evaluate(0f, out _);
            bool highestInAir = false;
            for (int step = 0; step <= 400; step++)
            {
                Vector3 position = route.Evaluate(step / 400f, out bool inAir);
                if (position.y > highest.y)
                {
                    highest = position;
                    highestInAir = inAir;
                }
            }

            Assert.That((Mathf.Abs(highest.y - k_Apex) < 0.01f, highest.x > 0.5f && highest.x < 1.5f, highestInAir),
                Is.EqualTo((true, true, true)));
        }

        [TestCase(0f)]
        [TestCase(0.3f)]
        public void Arc_BelowTheMouth_MovesOnlyStraightUpOrDown(float mouthClearance)
        {
            // Source rim 2, target rim 2.5: below rim + clearance the Pal stays over its own tube's centre.
            TravelRoute route = TravelRoute.Arc(new Vector3(0f, 1f, 0f), new Vector3(2f, 1f, 0f), k_Apex, k_ExitRim,
                k_EnterRim, null, mouthClearance);

            bool sideways = false;
            for (int step = 0; step <= 400; step++)
            {
                Vector3 position = route.Evaluate(step / 400f, out _);
                bool belowExit = position.y < k_ExitRim + mouthClearance - k_Eps;
                bool belowEnter = position.y < k_EnterRim + mouthClearance - k_Eps;
                bool overSource = Mathf.Abs(position.x) < k_Eps;
                bool overTarget = Mathf.Abs(position.x - 2f) < k_Eps;
                if ((belowExit && !overSource && !overTarget) || (belowEnter && position.x > 1f && !overTarget))
                {
                    sideways = true;
                }
            }

            Assert.That(sideways, Is.False);
        }

        [TestCase(1f, -3f)]
        [TestCase(-3f, 1f)]
        public void Arc_UnevenEnds_HighestPointIsTheApex(float startY, float endY)
        {
            TravelRoute route = TravelRoute.Arc(new Vector3(0f, startY, 0f), new Vector3(2f, endY, 0f), k_Apex, 0f, 0f);

            float highest = float.MinValue;
            for (int step = 0; step <= 200; step++)
            {
                highest = Mathf.Max(highest, route.Evaluate(step / 200f, out _).y);
            }

            Assert.That(highest, Is.EqualTo(k_Apex).Within(0.01f));
        }

        [Test]
        public void Arc_ApexBelowTheEnds_StillRisesToTheHigherEnd()
        {
            TravelRoute route = TravelRoute.Arc(new Vector3(0f, 2f, 0f), new Vector3(2f, 1f, 0f), 0.5f, 0f, 0f);

            float highest = float.MinValue;
            for (int step = 0; step <= 20; step++)
            {
                highest = Mathf.Max(highest, route.Evaluate(step / 20f, out _).y);
            }

            Assert.That(highest, Is.GreaterThanOrEqualTo(2f - k_Eps));
        }

        [Test]
        public void Arc_InAir_OnlyAboveTheRims()
        {
            TravelRoute route = CreateArc();

            route.Evaluate(0f, out bool atStart);
            route.Evaluate(0.5f, out bool atMiddle);
            route.Evaluate(1f, out bool atEnd);

            Assert.That((atStart, atMiddle, atEnd), Is.EqualTo((false, true, false)));
        }

        [Test]
        public void Arc_SecondHalf_UsesTheEnterRim()
        {
            TravelRoute route = CreateArc();

            for (int step = 11; step <= 20; step++)
            {
                Vector3 position = route.Evaluate(step / 20f, out bool inAir);
                Assert.That(inAir, Is.EqualTo(position.y > k_EnterRim));
            }
        }

        [Test]
        public void Arc_EqualProgressSteps_CoverEqualDistances()
        {
            TravelRoute route = CreateArc();
            const int steps = 40;
            var distances = new float[steps];
            Vector3 previous = route.Evaluate(0f, out _);
            for (int step = 1; step <= steps; step++)
            {
                Vector3 position = route.Evaluate((float)step / steps, out _);
                distances[step - 1] = Vector2.Distance(previous, position);
                previous = position;
            }

            float min = Mathf.Min(distances);
            float max = Mathf.Max(distances);
            Assert.That(min, Is.GreaterThan(max * 0.9f));
        }

        [Test]
        public void Arc_PastTheEnd_ClampsToEnd()
        {
            Vector3 position = CreateArc().Evaluate(1.5f, out _);

            Assert.That(Vector2.Distance(position, new Vector2(2f, 1f)), Is.LessThan(k_Eps));
        }

        [Test]
        public void Arc_LeavesDepthToTheAirborneFlag()
        {
            TravelRoute route = CreateArc();

            Assert.That((route.IsArc, route.ControlsDepth), Is.EqualTo((true, false)));
        }

        [Test]
        public void Arc_ZeroLengthRoute_StaysAtStart()
        {
            var start = new Vector3(1f, 2f, 0f);
            TravelRoute route = TravelRoute.Arc(start, start, 2f, 0f, 0f);

            Vector3 position = route.Evaluate(0.5f, out _);

            Assert.That(Vector2.Distance(position, new Vector2(1f, 2f)), Is.LessThan(k_Eps));
        }

        [Test]
        public void Arc_ReusesTheGivenLengthBuffer()
        {
            var buffer = new float[TravelRoute.k_ArcSamples + 1];

            TravelRoute.Arc(Vector3.zero, new Vector3(2f, 0f, 0f), 1f, 0f, 0f, buffer);

            Assert.That(buffer[TravelRoute.k_ArcSamples], Is.GreaterThan(2f));
        }

        [TestCase(3f, 1f, 5f, 3f)]
        [TestCase(6f, 1f, 5f, 5f)]
        [TestCase(6f, 4f, 2f, 4f)]
        public void ClampApex_StaysUnderTheCeilingButAboveTheFloor(float apex, float floor, float ceiling, float expected)
        {
            Assert.That(TravelRoute.ClampApex(apex, floor, ceiling), Is.EqualTo(expected));
        }
    }
}
