using System;
using System.Collections.Generic;

namespace GhostPalsSort.Logic.Model
{
    public static class PalColors
    {
        // One slot per possible PalColor value (the enum is a byte), for color-indexed lookup tables.
        public const int k_TableSize = 256;

        // Every color a level may use. A new PalColor must be added here too; IsPlayable checks this list.
        public static readonly IReadOnlyList<PalColor> Playable = Array.AsReadOnly(new[]
        {
            PalColor.Red,
            PalColor.Orange,
            PalColor.Yellow,
            PalColor.Green,
            PalColor.Teal,
            PalColor.Blue,
            PalColor.Purple,
            PalColor.Pink,
            PalColor.White,
            PalColor.Black,
            PalColor.Brown
        });

        public static bool IsPlayable(PalColor color)
        {
            for (int colorIndex = 0; colorIndex < Playable.Count; colorIndex++)
            {
                if (Playable[colorIndex] == color)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
