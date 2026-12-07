using System.Collections.Generic;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Logic.Tests.Support;
using GhostPalsSort.Logic.Validation;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class ShelfDataTests
    {
        // Solvable three-color level used to compare solver output with and without shelves.
        private const string k_ThreeColors = "T2:RG|T2:BR|T2:GB|T2:";

        // Invalid level (color totals mismatch) so the validator has issues to compare.
        private const string k_Invalid = "T4:RRB|T4:BBB|T4:";

        private static readonly IReadOnlyList<ShelfData> s_Shelves = new List<ShelfData>
        {
            new ShelfData(1.5f, -3f),
            new ShelfData(-4f, -6.25f)
        };

        private static LevelData WithShelves(string dsl)
        {
            return LevelDataFactory.Parse(dsl) with { Shelves = s_Shelves };
        }

        private static int[] FlattenMoves(IReadOnlyList<SolverMove> moves)
        {
            var flat = new int[moves.Count * 2];
            for (int moveIndex = 0; moveIndex < moves.Count; moveIndex++)
            {
                flat[moveIndex * 2] = moves[moveIndex].From;
                flat[moveIndex * 2 + 1] = moves[moveIndex].To;
            }

            return flat;
        }

        private static List<string> DescribeIssues(ValidationReport report)
        {
            var descriptions = new List<string>(report.Issues.Count);
            for (int issueIndex = 0; issueIndex < report.Issues.Count; issueIndex++)
            {
                ValidationIssue issue = report.Issues[issueIndex];
                descriptions.Add($"{issue.Kind}:{issue.TubeIndex}:{issue.Message}");
            }

            return descriptions;
        }

        [Test]
        public void LevelData_WhenShelvesNotSet_ShelvesIsEmpty()
        {
            LevelData level = LevelDataFactory.Parse(k_ThreeColors);

            Assert.That(level.Shelves, Is.Empty);
        }

        [Test]
        public void Start_WithShelves_ExposesShelfCount()
        {
            var session = new GameSession(new RecordingEventSink());

            session.Start(WithShelves(k_ThreeColors), 0, true);

            Assert.That(session.Board.ShelfCount, Is.EqualTo(2));
        }

        [Test]
        public void Start_WithShelves_ExposesShelfXInOrder()
        {
            var session = new GameSession(new RecordingEventSink());

            session.Start(WithShelves(k_ThreeColors), 0, true);

            Assert.That((session.Board.GetShelfX(0), session.Board.GetShelfX(1)), Is.EqualTo((1.5f, -4f)));
        }

        [Test]
        public void Start_WithShelves_ExposesShelfYInOrder()
        {
            var session = new GameSession(new RecordingEventSink());

            session.Start(WithShelves(k_ThreeColors), 0, true);

            Assert.That((session.Board.GetShelfY(0), session.Board.GetShelfY(1)), Is.EqualTo((-3f, -6.25f)));
        }

        [Test]
        public void ShelfCount_BeforeStart_IsZero()
        {
            var session = new GameSession(new RecordingEventSink());

            Assert.That(session.Board.ShelfCount, Is.EqualTo(0));
        }

        [Test]
        public void Build_WithShelves_CarriesShelfCount()
        {
            BoardModel board = LevelBuilder.Build(WithShelves(k_ThreeColors));

            Assert.That(board.Shelves.Count, Is.EqualTo(2));
        }

        [Test]
        public void Clone_WithShelves_KeepsShelfCount()
        {
            BoardModel board = LevelBuilder.Build(WithShelves(k_ThreeColors));

            BoardModel copy = board.Clone();

            Assert.That(copy.Shelves.Count, Is.EqualTo(2));
        }

        [Test]
        public void Clone_WithShelves_KeepsShelfPositions()
        {
            BoardModel board = LevelBuilder.Build(WithShelves(k_ThreeColors));

            BoardModel copy = board.Clone();

            Assert.That((copy.Shelves[1].X, copy.Shelves[1].Y), Is.EqualTo((-4f, -6.25f)));
        }

        [Test]
        public void Validate_WithAndWithoutShelves_ReportsSameIssues()
        {
            List<string> without = DescribeIssues(LevelValidator.Validate(LevelDataFactory.Parse(k_Invalid)));

            List<string> with = DescribeIssues(LevelValidator.Validate(WithShelves(k_Invalid)));

            Assert.That(with, Is.EqualTo(without));
        }

        [Test]
        public void Validate_WithShelves_IsValidMatchesWithoutShelves()
        {
            bool without = LevelValidator.Validate(LevelDataFactory.Parse(k_ThreeColors)).IsValid;

            bool with = LevelValidator.Validate(WithShelves(k_ThreeColors)).IsValid;

            Assert.That(with, Is.EqualTo(without));
        }

        [Test]
        public void Solve_WithAndWithoutShelves_ReturnsSameStatus()
        {
            SolverResult without = Solver.Solve(LevelDataFactory.Parse(k_ThreeColors));

            SolverResult with = Solver.Solve(WithShelves(k_ThreeColors));

            Assert.That(with.Status, Is.EqualTo(without.Status));
        }

        [Test]
        public void Solve_WithAndWithoutShelves_ReturnsSameMoves()
        {
            SolverResult without = Solver.Solve(LevelDataFactory.Parse(k_ThreeColors));

            SolverResult with = Solver.Solve(WithShelves(k_ThreeColors));

            Assert.That(FlattenMoves(with.Moves), Is.EqualTo(FlattenMoves(without.Moves)));
        }

        [Test]
        public void Solve_WithShelves_ExploresSameNumberOfStates()
        {
            SolverResult without = Solver.Solve(LevelDataFactory.Parse(k_ThreeColors));

            SolverResult with = Solver.Solve(WithShelves(k_ThreeColors));

            Assert.That(with.ExploredStates, Is.EqualTo(without.ExploredStates));
        }
    }
}
