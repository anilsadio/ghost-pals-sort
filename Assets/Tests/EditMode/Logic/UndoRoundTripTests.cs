using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    // Random reversible moves through the session, then undo of every one of them, must give back the start board.
    // Only reveals may remain (a revealed Mystery stays revealed).
    [TestFixture]
    public sealed class UndoRoundTripTests
    {
        private const int k_MaxMoves = 25;

        private static readonly string[] s_Levels =
        {
            "T4:RGBR|T4:GBRG|T4:BRGB|T4:|T4:",
            "T4:?G?RBR|T4:GBRG|T4:BRGB|T4:|R2:",
            "T4:RGBR|T4C(R):GBRG|T4:BRGB|T4:|T4:",
            "T4:RGB|T4:GBR|T4:BRG|T4:|G1:queue=RGB",
            "T4@R:B|T4:RGBR|T4:GRG|T4:B|T4:"
        };

        private static IEnumerable<TestCaseData> Cases()
        {
            for (int levelIndex = 0; levelIndex < s_Levels.Length; levelIndex++)
            {
                for (int seed = 1; seed <= 4; seed++)
                {
                    yield return new TestCaseData(s_Levels[levelIndex], seed).SetName($"MovesThenUndo_Level{levelIndex}_Seed{seed}_RestoresStartBoard");
                }
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void MovesThenUndo_RandomReversibleMoves_RestoresStartBoard(string dsl, int seed)
        {
            var session = new GameSession(new RecordingEventSink(), new FakeInventoryService());
            session.Start(LevelDataFactory.Parse(dsl), 0, true);
            BoardModel start = session.CurrentBoard.Clone();
            var random = new Random(seed);

            int applied = ApplyRandomReversibleMoves(session, random);
            for (int undo = 0; undo < applied; undo++)
            {
                session.Undo();
            }

            AssertSameAllowingReveals(start, session.CurrentBoard);
        }

        private static int ApplyRandomReversibleMoves(GameSession session, Random random)
        {
            var candidates = new List<(int Src, int Dst)>();
            for (int step = 0; step < k_MaxMoves; step++)
            {
                BoardModel board = session.CurrentBoard;
                CollectValidMoves(board, candidates);
                if (candidates.Count == 0)
                {
                    return step;
                }

                (int src, int dst) = candidates[random.Next(candidates.Count)];
                if (MoveExecutor.Apply(board.Clone(), src, dst, NullGameEventSink.Instance).Irreversible)
                {
                    return step;
                }

                session.Tap(src);
                session.Tap(dst);
            }

            return k_MaxMoves;
        }

        private static void CollectValidMoves(BoardModel board, List<(int Src, int Dst)> moves)
        {
            moves.Clear();
            for (int src = 0; src < board.TubeCount; src++)
            {
                TopGroup group = MoveRules.GetTopGroup(board.GetTube(src));
                if (!group.IsValid)
                {
                    continue;
                }

                for (int dst = 0; dst < board.TubeCount; dst++)
                {
                    if (MoveRules.IsValidTarget(board.GetTube(src), board.GetTube(dst), group.Color))
                    {
                        moves.Add((src, dst));
                    }
                }
            }
        }

        private static void AssertSameAllowingReveals(BoardModel expected, BoardModel actual)
        {
            Assert.That(actual.TubeCount, Is.EqualTo(expected.TubeCount), "tube count");
            for (int tubeId = 0; tubeId < expected.TubeCount; tubeId++)
            {
                TubeModel want = expected.GetTube(tubeId);
                TubeModel got = actual.GetTube(tubeId);
                Assert.That(
                    (got.Count, got.IsLocked, got.IsCovered, got.IsClosed, got.GiverRemaining),
                    Is.EqualTo((want.Count, want.IsLocked, want.IsCovered, want.IsClosed, want.GiverRemaining)),
                    $"tube {tubeId} state");
                for (int slot = 0; slot < want.Count; slot++)
                {
                    Pal wantPal = want.PeekAt(slot);
                    Pal gotPal = got.PeekAt(slot);
                    Assert.That((gotPal.PalId, gotPal.Color), Is.EqualTo((wantPal.PalId, wantPal.Color)), $"tube {tubeId} slot {slot}");
                    Assert.That(!gotPal.IsHidden || wantPal.IsHidden, Is.True, $"tube {tubeId} slot {slot} hidden again");
                }
            }
        }
    }
}
