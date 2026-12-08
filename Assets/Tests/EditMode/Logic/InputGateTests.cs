using GhostPalsSort.Logic.Session;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class InputGateTests
    {
        private InputGate m_Gate;

        [SetUp]
        public void SetUp()
        {
            m_Gate = new InputGate();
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
        public void Unblock_OnlyReason_UnblocksInput()
        {
            m_Gate.Block(InputBlockReason.Popup);

            m_Gate.Unblock(InputBlockReason.Popup);

            Assert.That(m_Gate.IsBlocked, Is.False);
        }

        [Test]
        public void Block_SettingsReason_BlocksUntilUnblocked()
        {
            m_Gate.Block(InputBlockReason.Settings);
            bool blockedWhileOpen = m_Gate.IsBlocked;

            m_Gate.Unblock(InputBlockReason.Settings);

            Assert.That((blockedWhileOpen, m_Gate.IsBlocked), Is.EqualTo((true, false)));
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
        public void Unblock_ReasonThatWasNeverSet_KeepsOtherReasonBlocking()
        {
            m_Gate.Block(InputBlockReason.Popup);

            m_Gate.Unblock(InputBlockReason.Refit);

            Assert.That(m_Gate.IsBlocked, Is.True);
        }
    }
}
