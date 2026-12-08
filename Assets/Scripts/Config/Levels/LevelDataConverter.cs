using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Model;
using UnityEngine;

namespace GhostPalsSort.Config.Levels
{
    public static class LevelDataConverter
    {
        public static LevelData Convert(LevelDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            IReadOnlyList<TubeDefinition> source = definition.Tubes;
            int tubeCount = source != null ? source.Count : 0;
            var tubes = new List<TubeData>(tubeCount);
            for (int tubeIndex = 0; tubeIndex < tubeCount; tubeIndex++)
            {
                tubes.Add(ConvertTube(source[tubeIndex]));
            }

            return new LevelData(
                definition.Id,
                definition.ExtraTubeCapacity,
                tubes,
                definition.ExtraTubeSpot.x,
                definition.ExtraTubeSpot.y)
            {
                Difficulty = definition.Difficulty,
                Shelves = ConvertShelves(definition.Shelves, definition.ShelfWidths)
            };
        }

        private static ShelfData[] ConvertShelves(IReadOnlyList<Vector2> source, IReadOnlyList<float> widths)
        {
            int count = source != null ? source.Count : 0;
            var shelves = new ShelfData[count];
            for (int shelfIndex = 0; shelfIndex < count; shelfIndex++)
            {
                Vector2 position = source[shelfIndex];
                float width = widths != null && shelfIndex < widths.Count ? widths[shelfIndex] : 1f;
                shelves[shelfIndex] = new ShelfData(position.x, position.y, Mathf.Clamp(width, BoardLayoutConfig.k_MinShelfWidth, BoardLayoutConfig.k_MaxShelfWidth));
            }

            return shelves;
        }

        private static TubeData ConvertTube(TubeDefinition tube)
        {
            return new TubeData(tube.Kind, tube.Capacity, tube.Position.x, tube.Position.y)
            {
                BoundColor = tube.BoundColor,
                CoverColor = tube.CoverColor,
                Contents = ConvertPals(tube.Contents),
                GiverVisibleSlots = tube.GiverVisibleSlots,
                GiverQueue = ConvertPals(tube.GiverQueue)
            };
        }

        private static List<PalData> ConvertPals(IReadOnlyList<PalEntry> entries)
        {
            int count = entries != null ? entries.Count : 0;
            var pals = new List<PalData>(count);
            for (int palIndex = 0; palIndex < count; palIndex++)
            {
                PalEntry entry = entries[palIndex];
                pals.Add(new PalData(entry.Color, entry.IsMystery));
            }

            return pals;
        }
    }
}
