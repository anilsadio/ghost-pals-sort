using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class GameSessionExtraTubeTests : GameSessionFixture
    {

        [Test]
        public void UseExtraTube_Once_AddsOneTube()
        {
            Start("T4:RG|T4:");

            m_Session.UseExtraTube();

            Assert.That(m_Session.Board.TubeCount, Is.EqualTo(3));
        }

        [Test]
        public void UseExtraTube_Once_AddsReserveWithTargetCapacity()
        {
            Start("cap=5 T4:RG|T4:");

            m_Session.UseExtraTube();

            Assert.That((m_Session.Board.GetKind(2), m_Session.Board.GetCapacity(2)), Is.EqualTo((TubeKind.Reserve, 5)));
        }

        [Test]
        public void UseExtraTube_Once_PlacesTubeAtExtraSpot()
        {
            Start("extra=7,2 T4:RG|T4:");

            m_Session.UseExtraTube();

            TubeModel tube = GetBoard().GetTube(2);
            Assert.That((tube.X, tube.Y), Is.EqualTo((7f, 2f)));
        }

        [Test]
        public void UseExtraTube_Once_EmitsExtraTubeAddedThenBoosterState()
        {
            Start("T4:RG|T4:");
            m_Sink.Clear();

            m_Session.UseExtraTube();

            m_Sink.AssertSequence(EventKind.ExtraTubeAdded, EventKind.BoosterStateChanged);
        }

        [Test]
        public void UseExtraTube_Once_ReportsNewTubeId()
        {
            Start("T4:RG|T4:");

            m_Session.UseExtraTube();

            Assert.That(m_Sink.Last<ExtraTubeAddedMessage>().TubeId, Is.EqualTo(2));
        }

        [Test]
        public void UseExtraTube_Once_DisablesExtraInBoosterState()
        {
            Start("T4:RG|T4:");

            m_Session.UseExtraTube();

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanExtraTube, Is.False);
        }

        [Test]
        public void UseExtraTube_Twice_AddsOnlyOneTube()
        {
            Start("T4:RG|T4:");

            m_Session.UseExtraTube();
            m_Session.UseExtraTube();

            Assert.That(m_Session.Board.TubeCount, Is.EqualTo(3));
        }

        [Test]
        public void UseExtraTube_SecondCall_EmitsNothing()
        {
            Start("T4:RG|T4:");
            m_Session.UseExtraTube();
            m_Sink.Clear();

            m_Session.UseExtraTube();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void UseExtraTube_WithSelection_KeepsSelection()
        {
            Start("T4:RG|T4:");
            m_Session.Tap(0);
            m_Session.UseExtraTube();
            m_Sink.Clear();

            m_Session.Tap(2);

            Assert.That(m_Sink.Kinds[0], Is.EqualTo(EventKind.PalsMoved));
        }

        [Test]
        public void UseExtraTube_WithSelection_DoesNotDropGroup()
        {
            Start("T4:RG|T4:");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.UseExtraTube();

            Assert.That(m_Sink.CountOf(EventKind.GroupDropped), Is.EqualTo(0));
        }

        [Test]
        public void UseExtraTube_WithHistory_KeepsUndoAvailable()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);

            m_Session.UseExtraTube();

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanUndo, Is.True);
        }

        [Test]
        public void UseExtraTube_WithHistory_StillAllowsUndo()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);
            m_Session.UseExtraTube();
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That(m_Sink.Last<PalsMovedMessage>().IsUndo, Is.True);
        }

        [Test]
        public void UseExtraTube_WhenStuck_EmitsMovesRestored()
        {
            Start(k_StuckAtStartLevel);
            m_Sink.Clear();

            m_Session.UseExtraTube();

            m_Sink.AssertSequence(EventKind.ExtraTubeAdded, EventKind.BoosterStateChanged, EventKind.MovesRestored);
        }

        [Test]
        public void UseExtraTube_WhenNotStuck_DoesNotEmitMovesRestored()
        {
            Start("T4:RG|T4:");
            m_Sink.Clear();

            m_Session.UseExtraTube();

            Assert.That(m_Sink.CountOf(EventKind.MovesRestored), Is.EqualTo(0));
        }

        [Test]
        public void UseExtraTube_NewTube_AcceptsPals()
        {
            Start(k_StuckAtStartLevel);
            m_Session.UseExtraTube();

            Taps(0, 2);

            Assert.That(m_Session.Board.GetCount(2), Is.EqualTo(1));
        }
    }
}
