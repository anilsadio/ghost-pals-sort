namespace GhostPalsSort.Logic.Validation
{
    public readonly struct ValidationIssue
    {
        public readonly ValidationIssueKind Kind;
        public readonly int TubeIndex;
        public readonly string Message;

        public ValidationIssue(ValidationIssueKind kind, int tubeIndex, string message)
        {
            Kind = kind;
            TubeIndex = tubeIndex;
            Message = message;
        }
    }
}
