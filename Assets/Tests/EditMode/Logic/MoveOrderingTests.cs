using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class MoveOrderingTests
    {
        private static int Score(BoardModel board, int src, int dst)
        {
            TubeModel source = board.GetTube(src);
            return MoveOrdering.Score(source, board.GetTube(dst), MoveRules.GetTopGroup(source), board);
        }

        private static bool LocksWhenApplied(string dsl, int src, int dst)
        {
            BoardModel board = TestBoards.Build(dsl);
            return MoveExecutor.Apply(board, src, dst, NullGameEventSink.Instance).Locked;
        }

        private static bool IsRelabel(BoardModel board, int src, int dst)
        {
            TubeModel source = board.GetTube(src);
            return MoveOrdering.IsRelabel(source, board.GetTube(dst), MoveRules.GetTopGroup(source));
        }

        [TestCase("T4@R:RRR|T4:BR", 1, 0)]
        [TestCase("T4@R:BBB|T4:B", 1, 0)]
        [TestCase("T4:?RR|T4:BRR", 1, 0)]
        [TestCase("T4:?BR|T4:BRR", 1, 0)]
        [TestCase("T4:RR|T4:BRR|T4@R:", 1, 0)]
        [TestCase("T4:GGG|T4:BG", 1, 0)]
        [TestCase("R4:GGG|T4:BG", 1, 0)]
        [TestCase("T4:YYY|T6:YY|T4:Y", 2, 0)]
        [TestCase("T4:YYYY|T6:YYYYY|T4:Y", 2, 1)]
        public void Score_FillingMove_RanksAsLockExactlyWhenTheMoveLocks(string dsl, int src, int dst)
        {
            bool rankedAsLock = Score(TestBoards.Build(dsl), src, dst) == MoveOrdering.k_ScoreLock;

            Assert.That(rankedAsLock, Is.EqualTo(LocksWhenApplied(dsl, src, dst)));
        }

        [Test]
        public void Score_FillingTubeOfIncompleteColor_IsNotLockScore()
        {
            Assert.That(Score(TestBoards.Build("T4:YYY|T6:YY|T4:Y"), 2, 0), Is.Not.EqualTo(MoveOrdering.k_ScoreLock));
        }

        [Test]
        public void Score_MoveCompletingSplitColor_IsLockScore()
        {
            Assert.That(Score(TestBoards.Build("T4:YYYY|T6:YYYYY|T4:Y"), 2, 1), Is.EqualTo(MoveOrdering.k_ScoreLock));
        }

        [Test]
        public void Score_FillingBoundTubeWithOtherColor_IsNotLockScore()
        {
            Assert.That(Score(TestBoards.Build("T4@R:BBB|T4:B"), 1, 0), Is.EqualTo(MoveOrdering.k_ScoreSameColor));
        }

        [Test]
        public void Score_FillingOverHiddenSameColorPal_IsLockScore()
        {
            Assert.That(Score(TestBoards.Build("T4:?RR|T4:BRR"), 1, 0), Is.EqualTo(MoveOrdering.k_ScoreLock));
        }

        [Test]
        public void Score_FillingOverHiddenOtherColorPal_IsNotLockScore()
        {
            Assert.That(Score(TestBoards.Build("T4:?BR|T4:BRR"), 1, 0), Is.Not.EqualTo(MoveOrdering.k_ScoreLock));
        }

        [Test]
        public void Score_MoveUncoveringHiddenPal_IsProgressScore()
        {
            Assert.That(Score(TestBoards.Build("T4:?BR|T4:"), 0, 1), Is.EqualTo(MoveOrdering.k_ScoreProgress));
        }

        [Test]
        public void Score_TakingLastGiverPal_IsProgressScore()
        {
            Assert.That(Score(TestBoards.Build("cap=4 T4:R|G1:queue=RG"), 1, 0), Is.EqualTo(MoveOrdering.k_ScoreProgress));
        }

        [Test]
        public void Score_PlainMoveIntoEmptyTube_IsEmptyScore()
        {
            Assert.That(Score(TestBoards.Build("T4:BR|T4:"), 0, 1), Is.EqualTo(MoveOrdering.k_ScoreEmpty));
        }

        [Test]
        public void IsRelabel_WholeTubeIntoEmptyEquivalentTube_ReturnsTrue()
        {
            Assert.That(IsRelabel(TestBoards.Build("T4:RR|T4:"), 0, 1), Is.True);
        }

        [Test]
        public void IsRelabel_WholeTubeIntoEmptyReserve_ReturnsFalse()
        {
            Assert.That(IsRelabel(TestBoards.Build("cap=4 T4:RR|R4:"), 0, 1), Is.False);
        }

        [Test]
        public void IsRelabel_PartOfTube_ReturnsFalse()
        {
            Assert.That(IsRelabel(TestBoards.Build("T4:BRR|T4:"), 0, 1), Is.False);
        }

        [Test]
        public void IsRelabel_MoveThatFillsDestination_ReturnsFalse()
        {
            Assert.That(IsRelabel(TestBoards.Build("T4:RRRR|T2:|T4:"), 0, 2), Is.False);
        }
    }
}
