using System.Collections.Generic;

namespace GhostPalsSort.Logic.Validation
{
    public sealed class ValidationReport
    {
        private readonly List<ValidationIssue> m_Issues = new List<ValidationIssue>();

        public IReadOnlyList<ValidationIssue> Issues => m_Issues;
        public bool IsValid => m_Issues.Count == 0;

        internal void Add(ValidationIssueKind kind, int tubeIndex, string message)
        {
            m_Issues.Add(new ValidationIssue(kind, tubeIndex, message));
        }
    }
}
