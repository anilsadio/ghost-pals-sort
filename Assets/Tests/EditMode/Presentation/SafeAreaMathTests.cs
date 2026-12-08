using GhostPalsSort.Presentation.Layout;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tests
{
    public sealed class SafeAreaMathTests
    {
        [Test]
        public void Normalize_SafeAreaInsideTarget_ReturnsFractions()
        {
            Rect result = SafeAreaMath.Normalize(new Rect(0f, 102f, 1284f, 2535f), new Vector2(1284f, 2778f));

            Assert.That(result.xMin, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(result.xMax, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(result.yMin, Is.EqualTo(102f / 2778f).Within(1e-5f));
            Assert.That(result.yMax, Is.EqualTo(2637f / 2778f).Within(1e-5f));
        }

        [Test]
        public void Normalize_SafeAreaLargerThanTarget_ClampsToUnitRect()
        {
            // Device Simulator case: the safe area is in device pixels while a smaller size is passed.
            Rect result = SafeAreaMath.Normalize(new Rect(0f, 102f, 1284f, 2535f), new Vector2(641f, 1364f));

            Assert.That(result.xMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(result.yMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(result.xMax, Is.LessThanOrEqualTo(1f));
            Assert.That(result.yMax, Is.LessThanOrEqualTo(1f));
        }

        [Test]
        public void Normalize_ZeroTarget_ReturnsFullRect()
        {
            Rect result = SafeAreaMath.Normalize(new Rect(0f, 0f, 100f, 100f), Vector2.zero);

            Assert.That(result, Is.EqualTo(new Rect(0f, 0f, 1f, 1f)));
        }
    }
}
