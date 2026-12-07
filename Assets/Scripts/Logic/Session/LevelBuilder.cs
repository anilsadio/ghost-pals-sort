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

            var board = new BoardModel(
                tubes.Length + 1,
                CountColors(seenColors),
                level.TargetCapacity,
                level.ExtraTubeSpotX,
                level.ExtraTubeSpotY,
                level.Shelves);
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

            return new TubeModel(
                board.TubeCount,
                TubeKind.Reserve,
                board.TargetCapacity,
                board.ExtraTubeSpotX,
                board.ExtraTubeSpotY,
                PalColor.None,
                PalColor.None,
                0,
                0,
                TubeRuleComposer.ComposeExtraTube());
        }

        private static TubeModel CreateTube(int id, TubeData data)
        {
            int queueLength = data.GiverQueue == null ? 0 : data.GiverQueue.Count;
            return new TubeModel(
                id,
                data.Kind,
                data.Capacity,
                data.X,
                data.Y,
                data.BoundColor,
                data.CoverColor,
                data.GiverVisibleSlots,
                queueLength,
                TubeRuleComposer.Compose(data));
        }

        private static void FillContents(TubeModel tube, TubeData data, bool[] seenColors, ref int nextPalId)
        {
            IReadOnlyList<PalData> contents = data.Contents;
            if (contents == null)
            {
                return;
            }

            for (int slot = 0; slot < contents.Count; slot++)
            {
                tube.Push(CreatePal(contents[slot], seenColors, ref nextPalId));
            }
        }

        private static void FillQueue(TubeModel tube, TubeData data, bool[] seenColors, ref int nextPalId)
        {
            for (int index = 0; index < tube.QueueLength; index++)
            {
                tube.SetQueueAt(index, CreatePal(data.GiverQueue[index], seenColors, ref nextPalId));
            }
        }

        private static void FillGiverVisible(TubeModel tube)
        {
            int visibleCount = Math.Min(tube.VisibleSlots, tube.QueueLength);
            for (int index = 0; index < visibleCount; index++)
            {
                tube.Push(tube.DequeueGiverPal().WithRevealed());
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
