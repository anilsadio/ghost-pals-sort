using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class GameSessionTapTests : GameSessionFixture
    {
        [Test]
        public void Tap_TubeWithGroup_EmitsGroupLiftedWithCount()
        {
            Start("T4:RGG|T4:BR");
            m_Sink.Clear();

            m_Session.Tap(0);

            GroupLiftedMessage message = m_Sink.Last<GroupLiftedMessage>();
            Assert.That((message.TubeId, message.Count), Is.EqualTo((0, 2)));
        }

        [Test]
        public void Tap_EmptyTubeWhileWaiting_EmitsNothing()
        {
            Start("T4:RG|T4:");
            m_Sink.Clear();

            m_Session.Tap(1);

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Tap_SameTubeAgain_EmitsGroupDroppedWithCount()
        {
            Start("T4:RGG|T4:BR");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.Tap(0);

            GroupDroppedMessage message = m_Sink.Last<GroupDroppedMessage>();
            Assert.That((message.TubeId, message.Count), Is.EqualTo((0, 2)));
        }

        [Test]
        public void Tap_SwitchToOtherGroup_EmitsDroppedThenLifted()
        {
            Start("T4:RGG|T4:BR");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.Tap(1);

            m_Sink.AssertSequence(EventKind.GroupDropped, EventKind.GroupLifted);
        }

        [Test]
        public void Tap_SwitchToOtherGroup_LiftsTargetTube()
        {
            Start("T4:RGG|T4:BR");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.Tap(1);

            Assert.That(m_Sink.Last<GroupLiftedMessage>().TubeId, Is.EqualTo(1));
        }

        [Test]
        public void Tap_OutOfRangeIdWhileWaiting_EmitsNothing()
        {
            Start("T4:RG|T4:");
            m_Sink.Clear();

            m_Session.Tap(99);

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Tap_OutOfRangeIdWhileSelected_DropsGroup()
        {
            Start("T4:RG|T4:");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.Tap(99);

            m_Sink.AssertSequence(EventKind.GroupDropped);
        }

        [Test]
        public void Tap_NegativeIdWhileSelected_DropsGroup()
        {
            Start("T4:RG|T4:");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.Tap(-1);

            m_Sink.AssertSequence(EventKind.GroupDropped);
        }

        [Test]
        public void Tap_LiftThenValidTarget_EmitsPalsMovedAndBoosterState()
        {
            Start("T4:RG|T4:|T4:");
            m_Session.Tap(0);
            m_Sink.Clear();

            m_Session.Tap(1);

            m_Sink.AssertSequence(EventKind.PalsMoved, EventKind.BoosterStateChanged);
        }

        [Test]
        public void Tap_FirstMove_EnablesUndo()
        {
            Start("T4:RG|T4:");
            Taps(0, 1);

            Assert.That(m_Sink.Last<BoosterStateChangedMessage>().CanUndo, Is.True);
        }

        [Test]
        public void Tap_SecondMove_ReportsTheNewUndoCount()
        {
            Start("T4:RGB|T4:|T4:|T4:");
            Taps(0, 1);
            m_Sink.Clear();

            Taps(0, 2);

            m_Sink.AssertSequence(EventKind.GroupLifted, EventKind.PalsMoved, EventKind.BoosterStateChanged);
        }
    }
}
