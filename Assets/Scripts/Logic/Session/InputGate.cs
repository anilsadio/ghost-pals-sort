using System;

namespace GhostPalsSort.Logic.Session
{
    public sealed class InputGate : IInputGate
    {
        private InputBlockReason m_Reasons;

        public event Action<bool> BlockedChanged;

        public bool IsBlocked => m_Reasons != InputBlockReason.None;

        public void Block(InputBlockReason reason)
        {
            Apply(m_Reasons | reason);
        }

        public void Unblock(InputBlockReason reason)
        {
            Apply(m_Reasons & ~reason);
        }

        private void Apply(InputBlockReason reasons)
        {
            bool wasBlocked = IsBlocked;
            m_Reasons = reasons;
            if (wasBlocked != IsBlocked)
            {
                BlockedChanged?.Invoke(IsBlocked);
            }
        }
    }
}
