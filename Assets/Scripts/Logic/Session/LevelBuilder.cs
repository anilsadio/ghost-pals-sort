using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Rules.Tube;

namespace GhostPalsSort.Logic.Session
{
    public static class LevelBuilder
    {
        public static BoardModel Build(LevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            var board = new BoardModel(level.Tubes.Count + 1, level.TargetCapacity, level.ExtraTubeSpotX, level.ExtraTubeSpotY, level.Shelves,
                level.TubeScale);
            var colorTotals = new int[256];
            int nextPalId = 0;

            for (int tubeIndex = 0; tubeIndex < level.Tubes.Count; tubeIndex++)
            {
                TubeData data = level.Tubes[tubeIndex];
                TubeModel tube = CreateTube(tubeIndex, data);
                FillContents(tube, data, colorTotals, ref nextPalId);
                FillQueue(tube, data, colorTotals, ref nextPalId);
                FillGiverVisible(tube);
                board.AddTube(tube);
            }

            RevealTops(board);
            board.ColorCount = CountColors(colorTotals);
            board.SetColorTotals(colorTotals);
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

        private static void FillContents(TubeModel tube, TubeData data, int[] colorTotals, ref int nextPalId)
        {
            IReadOnlyList<PalData> contents = data.Contents;
            if (contents == null)
            {
                return;
            }

            for (int slot = 0; slot < contents.Count; slot++)
            {
                tube.Push(CreatePal(contents[slot], colorTotals, ref nextPalId));
            }
        }

        private static void FillQueue(TubeModel tube, TubeData data, int[] colorTotals, ref int nextPalId)
        {
            for (int index = 0; index < tube.QueueLength; index++)
            {
                tube.SetQueueAt(index, CreatePal(data.GiverQueue[index], colorTotals, ref nextPalId));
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

        private static Pal CreatePal(PalData data, int[] colorTotals, ref int nextPalId)
        {
            colorTotals[(int)data.Color]++;
            var pal = new Pal(nextPalId, data.Color, data.IsMystery);
            nextPalId++;
            return pal;
        }

        private static void RevealTops(BoardModel board)
        {
            for (int tubeIndex = 0; tubeIndex < board.TubeCount; tubeIndex++)
            {
                TubeModel tube = board.GetTube(tubeIndex);
                if (tube.IsCovered || tube.IsEmpty || !tube.Top.IsHidden)
                {
                    continue;
                }

                Pal top = tube.Top.WithRevealed();
                tube.SetAt(tube.Count - 1, top);
                MoveExecutor.RevealSameColorBelow(tube, tube.Count - 1, top.Color, null);
            }
        }

        private static int CountColors(int[] colorTotals)
        {
            int count = 0;
            for (int color = 1; color < (int)PalColor.Hidden; color++)
            {
                if (colorTotals[color] > 0)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
