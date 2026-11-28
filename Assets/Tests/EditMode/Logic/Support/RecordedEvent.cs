namespace GhostPalsSort.Logic.Tests.Support
{
    public readonly struct RecordedEvent
    {
        public readonly EventKind Kind;
        public readonly object Payload;

        public RecordedEvent(EventKind kind, object payload)
        {
            Kind = kind;
            Payload = payload;
        }
    }
}
