using System;
using System.Collections.Generic;
using System.Globalization;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Editor.Tools
{
    // Grammar: [cap=N ' '] tube ('|' tube)*
    // tube:   Kind Capacity ['@' Color] ['C(' Color ')'] ':' contents
    // Kind:   T (Target) | R (Reserve) | G (Giver)
    // contents (T/R): Pal* bottom to top, Pal = ['?'] Color
    // contents (G):   'queue=' Pal* (front first); Capacity is the visible slot count
    // Colors: R O Y G T B P K W L N (N = browN)
    public static class LevelSpecParser
    {
        private const string k_QueuePrefix = "queue=";
        private const string k_CapPrefix = "cap=";

        public static LevelData Parse(string id, string spec)
        {
            if (string.IsNullOrWhiteSpace(spec))
            {
                throw new FormatException("Level spec is empty.");
            }

            string rest = spec.Trim();
            int targetCapacity = -1;
            if (rest.StartsWith(k_CapPrefix, StringComparison.Ordinal))
            {
                int space = rest.IndexOf(' ');
                if (space < 0 || !int.TryParse(rest.Substring(k_CapPrefix.Length, space - k_CapPrefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out targetCapacity))
                {
                    throw new FormatException("Invalid cap option.");
                }

                rest = rest.Substring(space + 1).TrimStart();
            }

            string[] tubeTexts = rest.Split('|');
            var tubes = new List<TubeData>(tubeTexts.Length);
            for (int tubeIndex = 0; tubeIndex < tubeTexts.Length; tubeIndex++)
            {
                tubes.Add(ParseTube(tubeTexts[tubeIndex].Trim()));
            }

            if (targetCapacity < 0)
            {
                targetCapacity = FirstTargetCapacity(tubes);
            }

            return new LevelData(id, targetCapacity, tubes, 0f, 0f);
        }

        private static int FirstTargetCapacity(List<TubeData> tubes)
        {
            for (int tubeIndex = 0; tubeIndex < tubes.Count; tubeIndex++)
            {
                if (tubes[tubeIndex].Kind == TubeKind.Target)
                {
                    return tubes[tubeIndex].Capacity;
                }
            }

            throw new FormatException("Level has no Target tube and no cap= option.");
        }

        private static TubeData ParseTube(string text)
        {
            int colon = text.IndexOf(':');
            if (text.Length < 2 || colon < 0)
            {
                throw new FormatException($"Tube '{text}' is malformed.");
            }

            string header = text.Substring(0, colon);
            string body = text.Substring(colon + 1);
            TubeKind kind = header[0] switch
            {
                'T' => TubeKind.Target,
                'R' => TubeKind.Reserve,
                'G' => TubeKind.Giver,
                _ => throw new FormatException($"Unknown tube kind in '{text}'.")
            };

            int pos = 1;
            while (pos < header.Length && char.IsDigit(header[pos]))
            {
                pos++;
            }

            if (pos == 1)
            {
                throw new FormatException($"Tube '{text}' is missing a capacity.");
            }

            int capacity = int.Parse(header.Substring(1, pos - 1), CultureInfo.InvariantCulture);
            ParseModifiers(header, pos, text, out PalColor bound, out PalColor cover);

            if (kind == TubeKind.Giver)
            {
                if (!body.StartsWith(k_QueuePrefix, StringComparison.Ordinal))
                {
                    throw new FormatException($"Giver '{text}' must be G<slots>:queue=<pals>.");
                }

                List<PalData> queue = ParsePals(body.Substring(k_QueuePrefix.Length), text);
                return new TubeData(kind, capacity, 0f, 0f, PalColor.None, PalColor.None, new List<PalData>(), capacity, queue);
            }

            return new TubeData(kind, capacity, 0f, 0f, bound, cover, ParsePals(body, text), 0, new List<PalData>());
        }

        private static void ParseModifiers(string header, int start, string text, out PalColor bound, out PalColor cover)
        {
            bound = PalColor.None;
            cover = PalColor.None;
            int pos = start;
            while (pos < header.Length)
            {
                if (header[pos] == '@' && pos + 1 < header.Length)
                {
                    bound = ParseColor(header[pos + 1], text);
                    pos += 2;
                }
                else if (header[pos] == 'C' && pos + 3 < header.Length && header[pos + 1] == '(' && header[pos + 3] == ')')
                {
                    cover = ParseColor(header[pos + 2], text);
                    pos += 4;
                }
                else
                {
                    throw new FormatException($"Unexpected '{header[pos]}' in tube header of '{text}'.");
                }
            }
        }

        private static List<PalData> ParsePals(string body, string context)
        {
            var pals = new List<PalData>(body.Length);
            int pos = 0;
            while (pos < body.Length)
            {
                bool mystery = body[pos] == '?';
                if (mystery)
                {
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
                'N' => PalColor.Brown,
                _ => throw new FormatException($"Unknown color letter '{letter}' in '{context}'.")
            };
        }
    }
}
