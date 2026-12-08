using GhostPalsSort.Editor.LevelEditor;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Validation;
using NUnit.Framework;

namespace GhostPalsSort.Editor.Tests
{
    public sealed class TubeCapacityRulesTests
    {
        [Test]
        public void Min_Target_IsValidatorMinimum()
        {
            Assert.That(TubeCapacityRules.Min(TubeKind.Target), Is.EqualTo(LevelValidator.k_MinTargetCapacity));
        }

        [Test]
        public void Max_Reserve_IsValidatorMaximum()
        {
            Assert.That(TubeCapacityRules.Max(TubeKind.Reserve), Is.EqualTo(LevelValidator.k_MaxReserveCapacity));
        }

        [Test]
        public void Max_Giver_IsValidatorMaximum()
        {
            Assert.That(TubeCapacityRules.Max(TubeKind.Giver), Is.EqualTo(4));
            Assert.That(TubeCapacityRules.Max(TubeKind.Giver), Is.EqualTo(LevelValidator.k_MaxGiverSlots));
        }

        [Test]
        public void ForNewTube_Giver_StartsAtOneSlot()
        {
            Assert.That(TubeCapacityRules.ForNewTube(TubeKind.Giver, 6), Is.EqualTo(1));
        }

        [Test]
        public void Clamp_AboveMax_ReturnsMax()
        {
            Assert.That(TubeCapacityRules.Clamp(TubeKind.Reserve, 99), Is.EqualTo(LevelValidator.k_MaxReserveCapacity));
        }

        [Test]
        public void Clamp_BelowMin_ReturnsMin()
        {
            Assert.That(TubeCapacityRules.Clamp(TubeKind.Target, 1), Is.EqualTo(LevelValidator.k_MinTargetCapacity));
        }

        [Test]
        public void ForNewTube_Target_UsesLevelTargetCapacity()
        {
            Assert.That(TubeCapacityRules.ForNewTube(TubeKind.Target, 6), Is.EqualTo(6));
        }

        [Test]
        public void ForNewTube_Reserve_StartsAtOneSlot()
        {
            Assert.That(TubeCapacityRules.ForNewTube(TubeKind.Reserve, 6), Is.EqualTo(1));
        }

        [Test]
        public void ForKindChange_ToTarget_FollowsLevelCapacity()
        {
            Assert.That(TubeCapacityRules.ForKindChange(TubeKind.Reserve, TubeKind.Target, 2, 7, 0), Is.EqualTo(7));
        }

        [TestCase(TubeKind.Target, 6)]
        [TestCase(TubeKind.Reserve, 3)]
        public void ForKindChange_ToGiver_ShowsOneGhost(TubeKind previous, int capacity)
        {
            Assert.That(TubeCapacityRules.ForKindChange(previous, TubeKind.Giver, capacity, 6, 0), Is.EqualTo(LevelValidator.k_MinGiverSlots));
        }

        [Test]
        public void ForKindChange_GiverToReserve_KeepsQueueWithinReserveMax()
        {
            Assert.That(TubeCapacityRules.ForKindChange(TubeKind.Giver, TubeKind.Reserve, 1, 4, 2), Is.EqualTo(2));
        }

        [Test]
        public void ForKindChange_GiverToReserveWithLongQueue_ClampsToReserveMax()
        {
            Assert.That(TubeCapacityRules.ForKindChange(TubeKind.Giver, TubeKind.Reserve, 1, 4, 9), Is.EqualTo(LevelValidator.k_MaxReserveCapacity));
        }
    }
}
