using System.Collections.Generic;

namespace GhostPalsSort.Logic.Validation
{
    public sealed class ValidationReport
    {
        private readonly List<ValidationIssue> m_Issues = new List<ValidationIssue>();
        private readonly List<ValidationIssue> m_Warnings = new List<ValidationIssue>();

        public IReadOnlyList<ValidationIssue> Issues => m_Issues;

        // Design hints that never make a level invalid (IsValid ignores them).
        public IReadOnlyList<ValidationIssue> Warnings => m_Warnings;

        public bool IsValid => m_Issues.Count == 0;

        internal void Add(ValidationIssueKind kind, int tubeIndex, string message)
        {
            m_Issues.Add(new ValidationIssue(kind, tubeIndex, message));
        }

        internal void AddWarning(ValidationIssueKind kind, int tubeIndex, string message)
        {
            m_Warnings.Add(new ValidationIssue(kind, tubeIndex, message));
        }
    }
}
