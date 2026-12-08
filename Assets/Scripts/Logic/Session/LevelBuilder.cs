using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Rules.Tube;

namespace GhostPalsSort.Logic.Session
{
    // Factory: LevelData -> a fresh BoardModel with PalIds, composed tube rules and revealed tops.
    internal static class LevelBuilder
    {
        public static BoardModel Build(LevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            var tubes = new TubeModel[level.Tubes.Count];
            var seenColors = new bool[PalColors.k_TableSize];
            int nextPalId = 0;
            for (int tubeIndex = 0; tubeIndex < tubes.Length; tubeIndex++)
            {
                TubeData data = level.Tubes[tubeIndex];
                TubeModel tube = CreateTube(tubeIndex, data);
                FillContents(tube, data, seenColors, ref nextPalId);
                FillQueue(tube, data, seenColors, ref nextPalId);
                FillGiverVisible(tube);
                MysteryReveal.RevealTop(tube, NullGameEventSink.Instance);
                tubes[tubeIndex] = tube;
            }

            var board = new BoardModel(tubes.Length + 1, CountColors(seenColors), level.TargetCapacity);
            for (int tubeIndex = 0; tubeIndex < tubes.Length; tubeIndex++)
            {
                board.AddTube(tubes[tubeIndex]);
            }

            return board;
        }

        public static TubeModel CreateExtraTube(BoardModel board)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            var data = new TubeData(TubeKind.Reserve, board.TargetCapacity, 0f, 0f);
            return new TubeModel(board.TubeCount, data, TubeRuleComposer.ComposeExtraTube());
        }

        private static TubeModel CreateTube(int id, TubeData data)
        {
            return new TubeModel(id, data, TubeRuleComposer.Compose(data));
        }

        private static void FillContents(TubeModel tube, TubeData data, bool[] seenColors, ref int nextPalId)
        {
            IReadOnlyList<PalData> contents = data.Contents;
            for (int slot = 0; slot < contents.Count; slot++)
            {
                tube.Push(CreatePal(contents[slot], seenColors, ref nextPalId));
            }
        }

        private static void FillQueue(TubeModel tube, TubeData data, bool[] seenColors, ref int nextPalId)
        {
            if (tube.Feed == null)
            {
                return;
            }

            for (int index = 0; index < tube.Feed.Length; index++)
            {
                tube.Feed.SetAt(index, CreatePal(data.GiverQueue[index], seenColors, ref nextPalId));
            }
        }

        private static void FillGiverVisible(TubeModel tube)
        {
            if (tube.Feed == null)
            {
                return;
            }

            int visibleCount = Math.Min(tube.Capacity, tube.Feed.Length);
            for (int index = 0; index < visibleCount; index++)
            {
                tube.Push(tube.Feed.Dequeue().WithRevealed());
            }
        }

        private static Pal CreatePal(PalData data, bool[] seenColors, ref int nextPalId)
        {
            seenColors[(int)data.Color] = true;
            var pal = new Pal(nextPalId, data.Color, data.IsMystery);
            nextPalId++;
            return pal;
        }

        private static int CountColors(bool[] seenColors)
        {
            int count = 0;
            for (int index = 0; index < PalColors.Playable.Count; index++)
            {
                if (seenColors[(int)PalColors.Playable[index]])
                {
                    count++;
                }
            }

            return count;
        }
    }
}
