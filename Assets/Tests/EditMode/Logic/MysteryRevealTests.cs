using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Rules.Tube;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class MysteryRevealTests
    {
        private RecordingEventSink m_Sink;

        [SetUp]
        public void SetUp()
        {
            m_Sink = new RecordingEventSink();
        }

        // Builds a tube directly, bypassing the builder's own reveal, so hidden tops can be set up.
        private static TubeModel Tube(PalColor coverColor, params Pal[] palsBottomFirst)
        {
            var tube = new TubeModel(3, new TubeData(TubeKind.Target, 4, 0f, 0f) { CoverColor = coverColor }, TubeRuleComposer.ComposeExtraTube());
            for (int index = 0; index < palsBottomFirst.Length; index++)
            {
                tube.Push(palsBottomFirst[index]);
            }

            return tube;
        }

        private static Pal Hidden(int palId, PalColor color)
        {
            return new Pal(palId, color, true);
        }

        private static Pal Visible(int palId, PalColor color)
        {
            return new Pal(palId, color, false);
        }

        [Test]
        public void RevealTop_HiddenTop_ReturnsTopPalId()
        {
            TubeModel tube = Tube(PalColor.None, Visible(1, PalColor.Blue), Hidden(2, PalColor.Red));

            Assert.That(MysteryReveal.RevealTop(tube, m_Sink), Is.EqualTo(2));
        }

        [Test]
        public void RevealTop_HiddenTop_RevealsTop()
        {
            TubeModel tube = Tube(PalColor.None, Visible(1, PalColor.Blue), Hidden(2, PalColor.Red));

            MysteryReveal.RevealTop(tube, m_Sink);

            Assert.That(tube.Top.IsHidden, Is.False);
        }

        [Test]
        public void RevealTop_SameColorHiddenRunBelow_RevealsWholeRun()
        {
            TubeModel tube = Tube(PalColor.None, Hidden(1, PalColor.Red), Hidden(2, PalColor.Red), Hidden(3, PalColor.Red));

            MysteryReveal.RevealTop(tube, m_Sink);

            Assert.That(m_Sink.CountOf(EventKind.PalRevealed), Is.EqualTo(3));
        }

        [Test]
        public void RevealTop_OtherColorHiddenBelow_KeepsItHidden()
        {
            TubeModel tube = Tube(PalColor.None, Hidden(1, PalColor.Blue), Hidden(2, PalColor.Red));

            MysteryReveal.RevealTop(tube, m_Sink);

            Assert.That(tube.PeekAt(0).IsHidden, Is.True);
        }

        [Test]
        public void RevealTop_VisiblePalBreaksRun_KeepsHiddenBelowIt()
        {
            TubeModel tube = Tube(PalColor.None, Hidden(1, PalColor.Red), Visible(2, PalColor.Red), Hidden(3, PalColor.Red));

            MysteryReveal.RevealTop(tube, m_Sink);

            Assert.That(tube.PeekAt(0).IsHidden, Is.True);
        }

        [Test]
        public void RevealTop_RunOfTwo_EmitsTopFirst()
        {
            TubeModel tube = Tube(PalColor.None, Hidden(1, PalColor.Red), Hidden(2, PalColor.Red));

            MysteryReveal.RevealTop(tube, m_Sink);

            Assert.That(m_Sink.OfType<PalRevealedMessage>()[0].PalId, Is.EqualTo(2));
        }

        [Test]
        public void RevealTop_Reveal_ReportsTubeAndTrueColor()
        {
            TubeModel tube = Tube(PalColor.None, Hidden(7, PalColor.Teal));

            MysteryReveal.RevealTop(tube, m_Sink);

            PalRevealedMessage message = m_Sink.Last<PalRevealedMessage>();
            Assert.That((message.TubeId, message.Color), Is.EqualTo((3, PalColor.Teal)));
        }

        [Test]
        public void RevealTop_VisibleTop_ReturnsNoPal()
        {
            TubeModel tube = Tube(PalColor.None, Hidden(1, PalColor.Red), Visible(2, PalColor.Red));

            Assert.That(MysteryReveal.RevealTop(tube, m_Sink), Is.EqualTo(MysteryReveal.k_NoPal));
        }

        [Test]
        public void RevealTop_EmptyTube_ReturnsNoPal()
        {
            TubeModel tube = Tube(PalColor.None);

            Assert.That(MysteryReveal.RevealTop(tube, m_Sink), Is.EqualTo(MysteryReveal.k_NoPal));
        }

        [Test]
        public void RevealTop_CoveredTube_LeavesTopHidden()
        {
            TubeModel tube = Tube(PalColor.Blue, Hidden(1, PalColor.Red));

            MysteryReveal.RevealTop(tube, m_Sink);

            Assert.That(tube.Top.IsHidden, Is.True);
        }

        [Test]
        public void RevealTop_NullGameEventSink_RevealsWithoutListener()
        {
            TubeModel tube = Tube(PalColor.None, Hidden(1, PalColor.Red));

            MysteryReveal.RevealTop(tube, NullGameEventSink.Instance);

            Assert.That(tube.Top.IsHidden, Is.False);
        }

        [Test]
        public void RevealAll_MixedTube_RevealsEveryHiddenPal()
        {
            TubeModel tube = Tube(PalColor.None, Hidden(1, PalColor.Blue), Visible(2, PalColor.Red), Hidden(3, PalColor.Green));

            MysteryReveal.RevealAll(tube, m_Sink);

            Assert.That((tube.PeekAt(0).IsHidden, tube.PeekAt(2).IsHidden), Is.EqualTo((false, false)));
        }

        [Test]
        public void RevealAll_MixedTube_EmitsOneEventPerHiddenPal()
        {
            TubeModel tube = Tube(PalColor.None, Hidden(1, PalColor.Blue), Visible(2, PalColor.Red), Hidden(3, PalColor.Green));

            MysteryReveal.RevealAll(tube, m_Sink);

            Assert.That(m_Sink.CountOf(EventKind.PalRevealed), Is.EqualTo(2));
        }
    }
}
