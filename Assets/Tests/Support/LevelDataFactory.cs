using System;
using System.Collections.Generic;
using System.Globalization;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Tests.Support
{
    // Builds LevelData from a compact DSL.
    // Grammar: [options ' ']* tube ('|' tube)*
    // option: cap=N | extra=x,y
    // tube:   Kind Capacity ['@' Color] ['C(' Color ')'] ':' contents
    // Kind:   T (Target) | R (Reserve) | G (Giver)
    // contents (T/R): Pal* bottom to top, Pal = ['?'] Color
    // contents (G):   'queue=' Pal*  (front first); Capacity is the visible slot count
    // Colors: R O Y G T B P K W L
    public static class LevelDataFactory
    {
        private const string k_DefaultId = "test";
        private const float k_TubeSpacing = 1.5f;

        // One string per Target tube, bottom to top, all with the same capacity: FromRows(4, "RRB", "GG", "").
        // Letters as in the color list above; '?' before a letter makes that Pal a Mystery.
        public static LevelData FromRows(int capacity, params string[] rows)
        {
            if (rows == null || rows.Length == 0)
            {
                throw new FormatException("FromRows needs at least one row.");
            }

            var dsl = new System.Text.StringBuilder();
            for (int rowIndex = 0; rowIndex < rows.Length; rowIndex++)
            {
                if (rowIndex > 0)
                {
                    dsl.Append('|');
                }

                dsl.Append('T').Append(capacity.ToString(CultureInfo.InvariantCulture)).Append(':').Append(rows[rowIndex]);
            }

            return Parse(dsl.ToString());
        }

        public static LevelData Parse(string dsl)
        {
            if (string.IsNullOrWhiteSpace(dsl))
            {
                throw new FormatException("Level DSL is empty.");
            }

            string rest = dsl.Trim();
            int targetCapacity = -1;
            bool hasExtra = false;
            float extraX = 0f;
            float extraY = 0f;

            while (true)
            {
                int space = rest.IndexOf(' ');
                if (space < 0)
                {
                    break;
                }

                string token = rest.Substring(0, space);
                if (token.StartsWith("cap=", StringComparison.Ordinal))
                {
                    if (!int.TryParse(token.Substring(4), NumberStyles.Integer, CultureInfo.InvariantCulture, out targetCapacity) || targetCapacity <= 0)
                    {
                        throw new FormatException($"Invalid cap option '{token}'.");
                    }
                }
                else if (token.StartsWith("extra=", StringComparison.Ordinal))
                {
                    string[] parts = token.Substring(6).Split(',');
                    if (parts.Length != 2
                        || !float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out extraX)
                        || !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out extraY))
                    {
                        throw new FormatException($"Invalid extra option '{token}', expected extra=x,y.");
                    }

                    hasExtra = true;
                }
                else
                {
                    break;
                }

                rest = rest.Substring(space + 1).TrimStart();
            }

            string[] tubeTexts = rest.Split('|');
            var tubes = new List<TubeData>(tubeTexts.Length);
            for (int tubeIndex = 0; tubeIndex < tubeTexts.Length; tubeIndex++)
            {
                tubes.Add(ParseTube(tubeTexts[tubeIndex].Trim(), tubeIndex * k_TubeSpacing));
            }

            if (targetCapacity < 0)
            {
                targetCapacity = MostCommonTargetCapacity(tubes);
            }

            if (!hasExtra)
            {
                extraX = tubes.Count * k_TubeSpacing;
                extraY = 0f;
            }

            return new LevelData(k_DefaultId, targetCapacity, tubes, extraX, extraY);
        }

        private static int MostCommonTargetCapacity(List<TubeData> tubes)
        {
            var counts = new Dictionary<int, int>();
            int best = 0;
            int bestCount = 0;
            for (int tubeIndex = 0; tubeIndex < tubes.Count; tubeIndex++)
            {
                TubeData tube = tubes[tubeIndex];
                if (tube.Kind != TubeKind.Target)
                {
                    continue;
                }

                counts.TryGetValue(tube.Capacity, out int count);
                count++;
                counts[tube.Capacity] = count;
                if (count > bestCount)
                {
                    bestCount = count;
                    best = tube.Capacity;
                }
            }

            if (bestCount == 0)
            {
                throw new FormatException("Level has no Target tube and no cap= option, so ExtraTubeCapacity is undefined.");
            }

            return best;
        }

        private static TubeData ParseTube(string text, float x)
        {
            if (text.Length == 0)
            {
                throw new FormatException("Empty tube definition (stray '|').");
            }

            int colon = text.IndexOf(':');
            if (colon < 0)
            {
                throw new FormatException($"Tube '{text}' is missing ':'.");
            }

            string header = text.Substring(0, colon);
            string body = text.Substring(colon + 1);

            TubeKind kind = header[0] switch
            {
                'T' => TubeKind.Target,
                'R' => TubeKind.Reserve,
                'G' => TubeKind.Giver,
                _ => throw new FormatException($"Unknown tube kind '{header[0]}' in '{text}'.")
            };

            int pos = 1;
            int digitStart = pos;
            while (pos < header.Length && char.IsDigit(header[pos]))
            {
                pos++;
            }

            if (pos == digitStart)
            {
                throw new FormatException($"Tube '{text}' is missing a capacity.");
            }

            int capacity = int.Parse(header.Substring(digitStart, pos - digitStart), CultureInfo.InvariantCulture);
            if (capacity <= 0)
            {
                throw new FormatException($"Tube '{text}' has non-positive capacity.");
            }

            PalColor bound = PalColor.None;
            PalColor cover = PalColor.None;
            while (pos < header.Length)
            {
                char c = header[pos];
                if (c == '@')
                {
                    if (pos + 1 >= header.Length)
                    {
                        throw new FormatException($"Tube '{text}' has '@' without a color.");
                    }

                    bound = ParseColor(header[pos + 1], text);
                    pos += 2;
                }
                else if (c == 'C')
                {
                    if (pos + 3 >= header.Length || header[pos + 1] != '(' || header[pos + 3] != ')')
                    {
                        throw new FormatException($"Tube '{text}' has malformed cover, expected C(X).");
                    }

                    cover = ParseColor(header[pos + 2], text);
                    pos += 4;
                }
                else
                {
                    throw new FormatException($"Unexpected '{c}' in tube header of '{text}'.");
                }
            }

            if (kind == TubeKind.Giver)
            {
                if (bound != PalColor.None || cover != PalColor.None)
                {
                    throw new FormatException($"Giver '{text}' cannot be bound or covered.");
                }

                const string k_QueuePrefix = "queue=";
                if (!body.StartsWith(k_QueuePrefix, StringComparison.Ordinal))
                {
                    throw new FormatException($"Giver '{text}' must be of the form G<slots>:queue=<pals>.");
                }

                List<PalData> queue = ParsePals(body.Substring(k_QueuePrefix.Length), text);
                return new TubeData(kind, capacity, x, 0f) { GiverVisibleSlots = capacity, GiverQueue = queue };
            }

            List<PalData> contents = ParsePals(body, text);
            if (contents.Count > capacity)
            {
                throw new FormatException($"Tube '{text}' holds {contents.Count} Pals but capacity is {capacity}.");
            }

            return new TubeData(kind, capacity, x, 0f) { BoundColor = bound, CoverColor = cover, Contents = contents };
        }

        private static List<PalData> ParsePals(string body, string context)
        {
            var pals = new List<PalData>(body.Length);
            int pos = 0;
            while (pos < body.Length)
            {
                bool mystery = false;
                if (body[pos] == '?')
                {
                    mystery = true;
                    pos++;
                    if (pos >= body.Length)
                    {
                        throw new FormatException($"Dangling '?' in '{context}'.");
                    }
                }

                pals.Add(new PalData(ParseColor(body[pos], context), mystery));
                pos++;
            }

            return pals;
        }

        private static PalColor ParseColor(char letter, string context)
        {
            return letter switch
            {
                'R' => PalColor.Red,
                'O' => PalColor.Orange,
                'Y' => PalColor.Yellow,
                'G' => PalColor.Green,
                'T' => PalColor.Teal,
                'B' => PalColor.Blue,
                'P' => PalColor.Purple,
                'K' => PalColor.Pink,
                'W' => PalColor.White,
                'L' => PalColor.Black,
                _ => throw new FormatException($"Unknown color letter '{letter}' in '{context}'.")
            };
        }
    }
}
