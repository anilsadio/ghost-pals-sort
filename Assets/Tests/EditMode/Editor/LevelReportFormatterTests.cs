using GhostPalsSort.Editor.Tools;
using NUnit.Framework;

namespace GhostPalsSort.Editor.Tests
{
    public sealed class LevelReportFormatterTests
    {
        private static LevelReportRow[] Rows() => new[]
        {
            new LevelReportRow(1, "Level_001", 3, 2, 8, "-", "Normal", true, "Solvable", 4, 12),
            new LevelReportRow(2, "Level_002", 5, 3, 12, "Mystery, Giver", "Hard", false, "Unknown", 0, 900)
        };

        [Test]
        public void Format_ContainsChartAndTableRows()
        {
            string text = LevelReportFormatter.Format(Rows(), 100);

            Assert.That(text, Does.Contain("xychart-beta"));
            Assert.That(text, Does.Contain("x-axis \"Level\" [1, 2]"));
            Assert.That(text, Does.Contain("bar [12, 900]"));
            Assert.That(text, Does.Contain("line [4, 0]"));
            Assert.That(text, Does.Contain("| 2 | Level_002 | 5 | 3 | 12 | Mystery, Giver | Hard | **NO** | Unknown | 0 | 900 |"));
        }

        [Test]
        public void Format_SummarizesFailures()
        {
            Assert.That(LevelReportFormatter.Format(Rows(), 100), Does.Contain("**2 levels**, 1 failed validation, 1 not proven solvable."));
        }

        [Test]
        public void Format_IsDeterministic()
        {
            Assert.That(LevelReportFormatter.Format(Rows(), 100), Is.EqualTo(LevelReportFormatter.Format(Rows(), 100)));
        }

        [Test]
        public void Format_NoRows_HasNoChart()
        {
            Assert.That(LevelReportFormatter.Format(new LevelReportRow[0], 100), Does.Not.Contain("xychart-beta"));
        }
    }
}
