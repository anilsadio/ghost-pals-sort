namespace GhostPalsSort.Logic.Session
{
    public interface IInputGate
    {
        bool IsBlocked { get; }

        void Block(InputBlockReason reason);
        void Unblock(InputBlockReason reason);
    }
}
