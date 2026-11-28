using System.Collections.Generic;
using GhostPalsSort.Logic.Session;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class InputGateTests
    {
        private InputGate m_Gate;
        private List<bool> m_Changes;

        [SetUp]
        public void SetUp()
        {
            m_Gate = new InputGate();
            m_Changes = new List<bool>();
            m_Gate.BlockedChanged += blocked => m_Changes.Add(blocked);
        }

        [Test]
        public void IsBlocked_NewGate_IsFalse()
        {
            Assert.That(m_Gate.IsBlocked, Is.False);
        }

        [Test]
        public void Block_OneReason_BlocksInput()
        {
            m_Gate.Block(InputBlockReason.Popup);

            Assert.That(m_Gate.IsBlocked, Is.True);
        }

        [Test]
        public void Block_FirstReason_RaisesBlockedTrueOnce()
        {
            m_Gate.Block(InputBlockReason.Popup);

            Assert.That(m_Changes, Is.EqualTo(new[] { true }));
        }

        [Test]
        public void Block_SecondDistinctReason_DoesNotRaiseAgain()
        {
            m_Gate.Block(InputBlockReason.Popup);

            m_Gate.Block(InputBlockReason.Refit);

            Assert.That(m_Changes.Count, Is.EqualTo(1));
        }

        [Test]
        public void Block_SameReasonTwice_DoesNotRaiseAgain()
        {
            m_Gate.Block(InputBlockReason.Popup);

            m_Gate.Block(InputBlockReason.Popup);

            Assert.That(m_Changes.Count, Is.EqualTo(1));
        }

        [Test]
        public void Unblock_OnlyReason_UnblocksInput()
        {
            m_Gate.Block(InputBlockReason.Popup);

            m_Gate.Unblock(InputBlockReason.Popup);

            Assert.That(m_Gate.IsBlocked, Is.False);
        }

        [Test]
        public void Unblock_OnlyReason_RaisesBlockedFalse()
        {
            m_Gate.Block(InputBlockReason.Popup);

            m_Gate.Unblock(InputBlockReason.Popup);

            Assert.That(m_Changes, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void Unblock_OneOfTwoReasons_StaysBlocked()
        {
            m_Gate.Block(InputBlockReason.Popup);
            m_Gate.Block(InputBlockReason.WinPresenting);

            m_Gate.Unblock(InputBlockReason.Popup);

            Assert.That(m_Gate.IsBlocked, Is.True);
        }

        [Test]
        public void Unblock_OneOfTwoReasons_DoesNotRaise()
        {
            m_Gate.Block(InputBlockReason.Popup);
            m_Gate.Block(InputBlockReason.WinPresenting);

            m_Gate.Unblock(InputBlockReason.Popup);

            Assert.That(m_Changes.Count, Is.EqualTo(1));
        }

        [Test]
        public void Unblock_LastOfTwoReasons_RaisesBlockedFalse()
        {
            m_Gate.Block(InputBlockReason.Popup);
            m_Gate.Block(InputBlockReason.WinPresenting);
            m_Gate.Unblock(InputBlockReason.Popup);

            m_Gate.Unblock(InputBlockReason.WinPresenting);

            Assert.That(m_Changes, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void Unblock_WhenNotBlocked_DoesNotRaise()
        {
            m_Gate.Unblock(InputBlockReason.Popup);

            Assert.That(m_Changes, Is.Empty);
        }

        [Test]
        public void Unblock_ReasonThatWasNeverSet_KeepsOtherReasonBlocking()
        {
            m_Gate.Block(InputBlockReason.Popup);

            m_Gate.Unblock(InputBlockReason.Refit);

            Assert.That(m_Gate.IsBlocked, Is.True);
        }

        [Test]
        public void Block_AfterFullUnblock_RaisesAgain()
        {
            m_Gate.Block(InputBlockReason.Popup);
            m_Gate.Unblock(InputBlockReason.Popup);

            m_Gate.Block(InputBlockReason.Refit);

            Assert.That(m_Changes, Is.EqualTo(new[] { true, false, true }));
        }
    }
}
