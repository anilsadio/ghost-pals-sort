using System;
using System.Collections.Generic;
using System.Threading;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class SolverTests
    {
        private const string k_Sorted = "T2:RR|T2:BB";
        private const string k_TwoColors = "T2:RB|T2:BR|T2:";
        private const string k_ThreeColors = "T2:RG|T2:BR|T2:GB|T2:";
        private const string k_Reserve = "T2:RB|T2:BR|R1:";
        private const string k_ColorTube = "T2@R:|T2:RB|T2:BR";
        private const string k_Giver = "T2:RB|T2:|T2:|G2:queue=GBRG";
        private const string k_Covered = "T2:B|T2:B|T2C(B):RG|T2:G|T2:R";
        private const string k_Mystery = "T2:?RB|T2:BR|T2:";
        private const string k_Unsolvable = "T2:RB|T2:BR";

        // Yellow (10) fills a 6-tube and a 4-tube; blue fills a 4-tube; one 4-tube is spare.
        private const string k_SplitColor = "cap=4 T4:YYBB|T6:YYYYYB|T4:YYYB|T4:";

        // Red can never fill a capacity-4 tube (only 3 Pals), so the whole state space is searched.
        private const string k_LargeUnsolvable = "T4:RBRB|T4:BRB|T4:|T4:|T4:";

        private static SolverResult Solve(string dsl, int maxStates = Solver.DefaultMaxStates, CancellationToken token = default)
        {
            return Solver.Solve(LevelDataFactory.Parse(dsl), maxStates, token);
        }

        private static bool Replay(string dsl, IReadOnlyList<SolverMove> moves)
        {
            var session = new GameSession(new RecordingEventSink(), new FakeInventoryService());
            session.Start(LevelDataFactory.Parse(dsl), 0, true);
            for (int moveIndex = 0; moveIndex < moves.Count; moveIndex++)
            {
                session.Tap(moves[moveIndex].From);
                session.Tap(moves[moveIndex].To);
            }

            return session.IsFinished;
        }

        [Test]
        public void Solve_AlreadySortedLevel_IsUnsolvableBecauseTubesOnlyLockThroughMoves()
        {
            SolverResult result = Solve(k_Sorted);

            Assert.That(result.Status, Is.EqualTo(SolverStatus.Unsolvable));
        }

        [Test]
        public void Solve_AlreadySortedLevel_ReturnsNoMoves()
        {
            SolverResult result = Solve(k_Sorted);

            Assert.That(result.Moves.Count, Is.EqualTo(0));
        }

        [TestCase(k_TwoColors)]
        [TestCase(k_ThreeColors)]
        [TestCase(k_Reserve)]
        [TestCase(k_ColorTube)]
        [TestCase(k_Giver)]
        [TestCase(k_Covered)]
        [TestCase(k_Mystery)]
        [TestCase(k_SplitColor)]
        public void Solve_SolvableFixture_ReportsSolvable(string dsl)
        {
            SolverResult result = Solve(dsl);

            Assert.That(result.Status, Is.EqualTo(SolverStatus.Solvable));
        }

        [TestCase(k_TwoColors)]
        [TestCase(k_ThreeColors)]
        [TestCase(k_Reserve)]
        [TestCase(k_ColorTube)]
        [TestCase(k_Giver)]
        [TestCase(k_Covered)]
        [TestCase(k_Mystery)]
        [TestCase(k_SplitColor)]
        public void Solve_SolvableFixture_MovesReplayToFinishedSession(string dsl)
        {
            SolverResult result = Solve(dsl);

            Assert.That(Replay(dsl, result.Moves), Is.True);
        }

        [Test]
        public void Validate_SplitColorFixture_IsValid()
        {
            Assert.That(Validation.LevelValidator.Validate(LevelDataFactory.Parse(k_SplitColor)).IsValid, Is.True);
        }

        [Test]
        public void Solve_FullMixedTubesWithNoSpace_IsUnsolvable()
        {
            SolverResult result = Solve(k_Unsolvable);

            Assert.That(result.Status, Is.EqualTo(SolverStatus.Unsolvable));
        }

        [Test]
        public void Solve_FullMixedTubesWithNoSpace_ReturnsNoMoves()
        {
            SolverResult result = Solve(k_Unsolvable);

            Assert.That(result.Moves.Count, Is.EqualTo(0));
        }

        [Test]
        public void Solve_TinyBudgetOnNonTrivialLevel_IsUnknown()
        {
            SolverResult result = Solve(k_TwoColors, 1);

            Assert.That(result.Status, Is.EqualTo(SolverStatus.Unknown));
        }

        [Test]
        public void Solve_CancelledToken_IsUnknown()
        {
            using var source = new CancellationTokenSource();
            source.Cancel();

            SolverResult result = Solve(k_LargeUnsolvable, Solver.DefaultMaxStates, source.Token);

            Assert.That(result.Status, Is.EqualTo(SolverStatus.Unknown));
        }

        [Test]
        public void Solve_SameLevelTwice_ReturnsSameMoveCount()
        {
            SolverResult first = Solve(k_ThreeColors);
            SolverResult second = Solve(k_ThreeColors);

            Assert.That(second.Moves.Count, Is.EqualTo(first.Moves.Count));
        }

        [Test]
        public void Solve_SameLevelTwice_ReturnsSameMovesInOrder()
        {
            SolverResult first = Solve(k_ThreeColors);
            SolverResult second = Solve(k_ThreeColors);

            bool identical = first.Moves.Count == second.Moves.Count;
            for (int moveIndex = 0; identical && moveIndex < first.Moves.Count; moveIndex++)
            {
                identical = first.Moves[moveIndex].From == second.Moves[moveIndex].From
                    && first.Moves[moveIndex].To == second.Moves[moveIndex].To;
            }

            Assert.That(identical, Is.True);
        }

        [Test]
        public void Solve_NonTrivialLevel_ExploresMoreThanOneState()
        {
            SolverResult result = Solve(k_ThreeColors);

            Assert.That(result.ExploredStates, Is.GreaterThan(1));
        }

        [Test]
        public void Solve_FullUniformTubeAndEmptyTube_IsSolvableInOneMove()
        {
            const string dsl = "T4:RRRR|T4:";

            SolverResult result = Solve(dsl);

            Assert.That(result.Status, Is.EqualTo(SolverStatus.Solvable));
            Assert.That(result.Moves.Count, Is.EqualTo(1));
            Assert.That(Replay(dsl, result.Moves), Is.True);
        }

        [Test]
        public void Solve_CoveredTubeWithWholeGroupMove_IsSolvableAndReplays()
        {
            const string dsl = "T2:B|T2:B|T2C(B):RR|T2:";

            SolverResult result = Solve(dsl);

            Assert.That(result.Status, Is.EqualTo(SolverStatus.Solvable));
            Assert.That(Replay(dsl, result.Moves), Is.True);
        }

        [Test]
        public void Solve_NullLevel_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Solver.Solve(null));
        }
    }
}
