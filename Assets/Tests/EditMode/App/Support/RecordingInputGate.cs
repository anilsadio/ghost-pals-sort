using GhostPalsSort.Logic.Session;

namespace GhostPalsSort.App.Tests.Support
{
    public sealed class RecordingInputGate : IInputGate
    {
        public InputBlockReason Reasons { get; private set; }

        public bool IsBlocked => Reasons != InputBlockReason.None;

        public void Block(InputBlockReason reason)
        {
            Reasons |= reason;
        }

        public void Unblock(InputBlockReason reason)
        {
            Reasons &= ~reason;
        }
    }
}
