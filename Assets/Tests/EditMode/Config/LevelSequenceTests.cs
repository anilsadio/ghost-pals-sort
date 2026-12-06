using System.Collections;
using System.Text;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Logic.Validation;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace GhostPalsSort.Config.Tests
{
    // Editor-only assembly (see the asmdef): AssetDatabase is always available here.
    [TestFixture]
    public sealed class LevelSequenceTests
    {
        private const string k_SequencePath = "Assets/Data/Levels/LevelSequence.asset";
        private const int k_MinLevels = 15;
        private const int k_MaxLevels = 100;
        private const int k_SolverBudget = 2000000;

        public static IEnumerable LevelIndices()
        {
            var sequence = AssetDatabase.LoadAssetAtPath<LevelSequence>(k_SequencePath);
            int count = sequence == null ? 0 : sequence.Count;
            for (int levelIndex = 0; levelIndex < count; levelIndex++)
            {
                yield return new TestCaseData(levelIndex).SetName($"Level_{levelIndex + 1:000}");
            }
        }

        private static LevelSequence LoadSequence()
        {
            var sequence = AssetDatabase.LoadAssetAtPath<LevelSequence>(k_SequencePath);
            Assert.That(sequence, Is.Not.Null, "Missing " + k_SequencePath);
            return sequence;
        }

        [Test]
        public void Sequence_Asset_Loads()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<LevelSequence>(k_SequencePath), Is.Not.Null);
        }

        [Test]
        public void Sequence_LevelCount_IsBetween15And100()
        {
            LevelSequence sequence = LoadSequence();

            Assert.That(sequence.Count, Is.InRange(k_MinLevels, k_MaxLevels));
        }

        [TestCaseSource(nameof(LevelIndices))]
        public void Level_Converts_WithoutThrowing(int levelIndex)
        {
            LevelDefinition definition = LoadSequence().Get(levelIndex);

            Assert.That(definition, Is.Not.Null);
            Assert.DoesNotThrow(() => LevelDataConverter.Convert(definition));
        }

        [TestCaseSource(nameof(LevelIndices))]
        public void Level_PassesValidator(int levelIndex)
        {
            LevelData level = LevelDataConverter.Convert(LoadSequence().Get(levelIndex));

            ValidationReport report = LevelValidator.Validate(level);

            Assert.That(report.IsValid, Is.True, DescribeIssues(level.Id, report));
        }

        [TestCaseSource(nameof(LevelIndices))]
        public void Level_IsSolvableWithinBudget(int levelIndex)
        {
            LevelData level = LevelDataConverter.Convert(LoadSequence().Get(levelIndex));

            SolverResult result = Solver.Solve(level, k_SolverBudget);

            Assert.That(result.Status, Is.EqualTo(SolverStatus.Solvable), $"{level.Id} explored {result.ExploredStates} states");
        }

        private static string DescribeIssues(string levelId, ValidationReport report)
        {
            var builder = new StringBuilder();
            builder.Append(levelId).Append(" has validation issues:");
            for (int index = 0; index < report.Issues.Count; index++)
            {
                ValidationIssue issue = report.Issues[index];
                builder.Append("\n  ").Append(issue.Kind).Append(" (tube ").Append(issue.TubeIndex).Append("): ").Append(issue.Message);
            }

            return builder.ToString();
        }
    }
}
