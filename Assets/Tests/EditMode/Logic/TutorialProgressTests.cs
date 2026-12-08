using GhostPalsSort.Logic.Tutorial;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    public sealed class TutorialProgressTests
    {
        private static TutorialStep[] LevelOne()
        {
            return new[]
            {
                new TutorialStep(TutorialStepKind.TapTube, 0, "pick"),
                new TutorialStep(TutorialStepKind.TapTube, 1, "drop")
            };
        }

        [Test]
        public void NotStarted_AllowsEveryTap()
        {
            var progress = new TutorialProgress();

            Assert.That(progress.IsActive, Is.False);
            Assert.That(progress.AllowsTap(3), Is.True);
        }

        [Test]
        public void TapStep_AllowsOnlyTheHintedTube()
        {
            var progress = new TutorialProgress();
            progress.Begin(LevelOne());

            Assert.That(progress.AllowsTap(0), Is.True);
            Assert.That(progress.AllowsTap(1), Is.False);
            Assert.That(progress.AllowsTap(-1), Is.False);
        }

        [Test]
        public void DroppingTheHeldGroup_ReturnsToTheLiftStep()
        {
            var progress = new TutorialProgress();
            progress.Begin(LevelOne());
            progress.OnGroupLifted(0);

            Assert.That(progress.OnGroupDropped(), Is.True);

            Assert.That(progress.Current.Message, Is.EqualTo("pick"));
            Assert.That(progress.IsHolding, Is.False);
            Assert.That(progress.AllowsTap(0), Is.True);
            Assert.That(progress.OnGroupLifted(0), Is.True);
        }

        [Test]
        public void DropWhileNotHolding_ChangesNothing()
        {
            var progress = new TutorialProgress();
            progress.Begin(LevelOne());

            Assert.That(progress.OnGroupDropped(), Is.False);
            Assert.That(progress.Current.Message, Is.EqualTo("pick"));
        }

        [Test]
        public void LiftingTheHintedTube_AdvancesToTheDropStep()
        {
            var progress = new TutorialProgress();
            progress.Begin(LevelOne());

            Assert.That(progress.OnGroupLifted(0), Is.True);

            Assert.That(progress.Current.Message, Is.EqualTo("drop"));
            Assert.That(progress.AllowsTap(1), Is.True);
            Assert.That(progress.AllowsTap(0), Is.False);
        }

        [Test]
        public void LiftingAnotherTube_DoesNotAdvance()
        {
            var progress = new TutorialProgress();
            progress.Begin(LevelOne());

            Assert.That(progress.OnGroupLifted(2), Is.False);
            Assert.That(progress.Current.Message, Is.EqualTo("pick"));
        }

        [Test]
        public void MoveIntoTheHintedTube_EndsTheTutorial()
        {
            var progress = new TutorialProgress();
            progress.Begin(LevelOne());
            progress.OnGroupLifted(0);

            Assert.That(progress.OnPalsMoved(1), Is.True);

            Assert.That(progress.IsActive, Is.False);
            Assert.That(progress.AllowsTap(0), Is.True);
        }

        [Test]
        public void MoveBeforeTheLift_DoesNotAdvance()
        {
            var progress = new TutorialProgress();
            progress.Begin(LevelOne());

            Assert.That(progress.OnPalsMoved(0), Is.False);
            Assert.That(progress.Current.Message, Is.EqualTo("pick"));
        }

        [Test]
        public void ValidityStep_AllowsEveryTapAndNeverCompletes()
        {
            var progress = new TutorialProgress();
            progress.Begin(new[] { new TutorialStep(TutorialStepKind.ValidityMarks, 0, "same color") });

            Assert.That(progress.AllowsTap(2), Is.True);
            Assert.That(progress.OnGroupLifted(0), Is.False);
            Assert.That(progress.OnPalsMoved(1), Is.False);
            Assert.That(progress.IsActive, Is.True);
        }

        [Test]
        public void Clear_EndsTheTutorial()
        {
            var progress = new TutorialProgress();
            progress.Begin(LevelOne());

            progress.Clear();

            Assert.That(progress.IsActive, Is.False);
            Assert.That(progress.AllowsTap(5), Is.True);
        }
    }
}
