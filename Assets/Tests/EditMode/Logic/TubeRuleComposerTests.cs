using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules.Tube;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class TubeRuleComposerTests
    {
        private static TubeData Tube(string dsl)
        {
            return LevelDataFactory.Parse(dsl).Tubes[0];
        }

        // Target

        [Test]
        public void Compose_Target_UsesOpenAccess()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("T4:RG"));

            Assert.That(rules.Access, Is.SameAs(OpenAccess.Instance));
        }

        [Test]
        public void Compose_Target_UsesAnyColorLock()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("T4:RG"));

            Assert.That(rules.Lock, Is.SameAs(AnyColorLock.Instance));
        }

        [Test]
        public void Compose_Target_UsesStaticStack()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("T4:RG"));

            Assert.That(rules.Supply, Is.SameAs(StaticStack.Instance));
        }

        // Color tube

        [Test]
        public void Compose_ColorTube_UsesOpenAccess()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("T4@R:RG"));

            Assert.That(rules.Access, Is.SameAs(OpenAccess.Instance));
        }

        [Test]
        public void Compose_ColorTube_UsesBoundColorLock()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("T4@R:RG"));

            Assert.That(rules.Lock, Is.SameAs(BoundColorLock.Instance));
        }

        [Test]
        public void Compose_ColorTube_UsesStaticStack()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("T4@R:RG"));

            Assert.That(rules.Supply, Is.SameAs(StaticStack.Instance));
        }

        // Reserve

        [Test]
        public void Compose_Reserve_UsesOpenAccess()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("cap=4 R2:R"));

            Assert.That(rules.Access, Is.SameAs(OpenAccess.Instance));
        }

        [Test]
        public void Compose_Reserve_UsesNeverLock()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("cap=4 R2:R"));

            Assert.That(rules.Lock, Is.SameAs(NeverLock.Instance));
        }

        [Test]
        public void Compose_Reserve_UsesStaticStack()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("cap=4 R2:R"));

            Assert.That(rules.Supply, Is.SameAs(StaticStack.Instance));
        }

        // Extra tube

        [Test]
        public void ComposeExtraTube_UsesOpenAccess()
        {
            TubeRules rules = TubeRuleComposer.ComposeExtraTube();

            Assert.That(rules.Access, Is.SameAs(OpenAccess.Instance));
        }

        [Test]
        public void ComposeExtraTube_UsesNeverLock()
        {
            TubeRules rules = TubeRuleComposer.ComposeExtraTube();

            Assert.That(rules.Lock, Is.SameAs(NeverLock.Instance));
        }

        [Test]
        public void ComposeExtraTube_UsesStaticStack()
        {
            TubeRules rules = TubeRuleComposer.ComposeExtraTube();

            Assert.That(rules.Supply, Is.SameAs(StaticStack.Instance));
        }

        // Giver

        [Test]
        public void Compose_Giver_UsesOpenAccess()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("cap=4 G2:queue=RGB"));

            Assert.That(rules.Access, Is.SameAs(OpenAccess.Instance));
        }

        [Test]
        public void Compose_Giver_UsesNeverLock()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("cap=4 G2:queue=RGB"));

            Assert.That(rules.Lock, Is.SameAs(NeverLock.Instance));
        }

        [Test]
        public void Compose_Giver_UsesGiverQueue()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("cap=4 G2:queue=RGB"));

            Assert.That(rules.Supply, Is.SameAs(GiverQueue.Instance));
        }

        // Covered

        [Test]
        public void Compose_CoveredTarget_UsesCoveredAccess()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("T4C(B):RG"));

            Assert.That(rules.Access, Is.SameAs(CoveredAccess.Instance));
        }

        [Test]
        public void Compose_CoveredTarget_UsesAnyColorLock()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("T4C(B):RG"));

            Assert.That(rules.Lock, Is.SameAs(AnyColorLock.Instance));
        }

        [Test]
        public void Compose_CoveredTarget_UsesStaticStack()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("T4C(B):RG"));

            Assert.That(rules.Supply, Is.SameAs(StaticStack.Instance));
        }

        [Test]
        public void Compose_CoveredColorTube_UsesCoveredAccess()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("T4@RC(B):RG"));

            Assert.That(rules.Access, Is.SameAs(CoveredAccess.Instance));
        }

        [Test]
        public void Compose_CoveredColorTube_UsesBoundColorLock()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("T4@RC(B):RG"));

            Assert.That(rules.Lock, Is.SameAs(BoundColorLock.Instance));
        }

        [Test]
        public void Compose_CoveredReserve_UsesCoveredAccess()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("cap=4 R2C(B):R"));

            Assert.That(rules.Access, Is.SameAs(CoveredAccess.Instance));
        }

        [Test]
        public void Compose_CoveredReserve_UsesNeverLock()
        {
            TubeRules rules = TubeRuleComposer.Compose(Tube("cap=4 R2C(B):R"));

            Assert.That(rules.Lock, Is.SameAs(NeverLock.Instance));
        }
    }
}
