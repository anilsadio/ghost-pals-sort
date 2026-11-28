namespace GhostPalsSort.Logic.Events
{
    public readonly struct InputBlockChangedMessage
    {
        public readonly bool Blocked;

        public InputBlockChangedMessage(bool blocked)
        {
            Blocked = blocked;
        }
    }
}
