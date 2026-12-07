// Disabled on branch leveldesign: it needs tall tubes, shelf widths, per-level TubeScale and PalColor.Brown,
// which were reverted here until the developer adds them to development. The working version is on branch
// leveldesignpreundo. Add the scripting define GHOSTPALS_LEVEL_FLOW_GENERATOR to compile it again.
#if GHOSTPALS_LEVEL_FLOW_GENERATOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Logic.Validation;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.Tools
{
    // Builds levels 11-100 from the plan in docs/LevelFlow_100.md. Each spec fixes the layout and obstacle counts;
    // the Pals are shuffled with a fixed seed and every candidate must pass the validator and the solver.
    // Spec: number;difficulty(N/H/V);rows;colors;tallStart;hidden;curtains;coloredTubes;givers
    // rows (top row first, '/' between rows): N tube, T tall tube (capacity 11), | tall tube passing through,
    // G giver window inside a row (no shelf under it), . blank. Each row is centred on x = 0.
    // givers: slots x queue @ anchor, comma separated. Givers are windows in the wall, so they need no shelf:
    // T above the board, TL / TR above the top corners, L / R in the side walls between the rows,
    // SR beside the top row's shelf, B below the board, G the next G cell of the rows.
    public static class LevelFlowGenerator
    {
        public const string Folder = "Assets/Data/Levels/Flow";
        private const string k_SequencePath = "Assets/Data/Levels/LevelSequence.asset";
        private const int k_KeptLevels = 10;
        private const int k_TargetCapacity = 4;
        private const int k_TallCapacity = 11;
        private const float k_Spacing = 0.95f;
        private const float k_RowPitch = 3.85f;
        private const float k_BottomRowY = -2f;
        private const float k_ShelfOffset = 0.25f;
        private const float k_TubeWidth = 0.9f;
        private const float k_ShelfMargin = 0.1f;
        private const float k_StandardShelfWidth = 1.4127489f;
        private const int k_MaxAttempts = 300;
        private const int k_MaxStates = 150000;

        public static readonly string[] Specs =
        {
            "11;N;|NNNN|/TNNNNT;6;3;6;0;0;",
            "12;N;NNNNN|/NNNNNT;8;3;10;0;0;",
            "13;H;NN|NN/NNTNN;7;3;15;0;0;",
            "14;N;NNNNNN/NNNNN;9;0;10;0;0;",
            "15;N;NN||NN/NNTTNN;6;3;8;0;0;",
            "16;N;NNNNN/NNNN;7;0;6;0;0;",
            "17;N;NNNNN/NNNNN;8;0;0;0;0;",
            "18;H;NNNNN/NNNNN;9;0;15;0;0;",
            "19;N;NNNNNN;4;0;0;3;0;",
            "20;N;NNNN/NNNN;6;0;0;4;0;",
            "21;N;NNNNN/NNNN;7;0;0;2;0;",
            "22;H;NNNNN/NNNNN;8;0;6;4;0;",
            "23;N;NNNNN/NNNNN;8;0;0;5;0;",
            "24;N;NNNNNN/NNNNN;9;0;0;3;0;",
            "25;N;NNNNN/NNNNN;8;0;0;4;0;",
            "26;H;NNNNN|/NNNNNT;8;3;6;4;0;",
            "27;N;NNNNN/NNNNN;8;0;6;0;0;",
            "28;N;NN|NN/NNTNN;7;3;0;0;0;",
            "29;H;NNNNN/NNNNN;8;0;0;6;0;",
            "30;V;NNNNNN/NNNNN;9;0;10;5;0;",
            "31;N;NNNNN;4;0;0;0;0;1x4@T",
            "32;N;NNNNN/NNGNN;8;0;0;0;0;1x4@G",
            "33;H;NNNN/NNNN;7;0;8;0;0;1x4@R",
            "34;N;NNGNN/NNNNN;9;0;0;0;0;2x8@G",
            "35;N;NNN|NN/NNNTNN;8;3;0;0;0;1x4@L",
            "36;H;NNNNNN/NNGNN;10;0;0;6;0;2x8@G",
            "37;V;NNNN/NN|NN/NNTNN;10;3;16;0;0;",
            "38;N;NNNNN/NNNNN;8;0;12;0;0;",
            "39;N;NNNNNN/NNNNN;9;0;0;0;0;",
            "40;N;NNNNN/NNNNN;10;0;6;0;0;2x8@L",
            "41;N;NNNNN/NNNNN;8;0;6;3;0;",
            "42;H;NNNNNN/NNNNNN;10;0;18;4;0;",
            "43;N;NNN/NNNNN/NNNNN;11;0;0;8;0;",
            "44;N;NNNN/NNNN;8;0;0;0;0;1x4@TL,1x4@TR",
            "45;V;NNNNN/|NNNN/TNNNN;10;3;15;0;0;",
            "46;N;NNNNNN/NNNNN;9;0;12;0;0;",
            "47;N;NNNNNN/NNNNNN;10;0;0;0;0;",
            "48;N;NNNNN/NNNNN;10;0;6;0;0;2x8@B",
            "49;N;NNNNN/NNNN|/NNNNT;10;3;0;5;0;",
            "50;N;NNNNNN/NNNNN;9;0;18;0;0;",
            "51;H;NNNNN/NNNNN;9;0;27;0;0;",
            "52;V;NNNNNN/NNNNNN;10;0;6;6;0;",
            "53;N;NNNNNN;4;0;0;0;1;",
            "54;N;NNN|NN/NNNTNN;9;3;0;0;1;",
            "55;N;NNNNNN/NNNNNN;10;0;0;0;2;",
            "56;H;NNNNNN/NNNNN;9;0;18;0;2;",
            "57;N;NNNNN/NNNNN;9;0;12;0;1;",
            "58;N;NNNNNN/NNNNNN;10;0;18;0;2;",
            "59;H;NNNNNN/NNGNN;10;0;24;0;0;2x8@G",
            "60;V;NNNNN/NNNNN/NNN;11;0;12;0;0;",
            "61;N;NNNNNN/NNNNNN;10;0;12;0;0;",
            "62;N;NNNN|/NNNNT;7;3;0;0;0;",
            "63;N;NNNN/NNNN;8;0;0;0;0;1x4@L,1x4@R",
            "64;H;NNGNN/NNGNN;8;0;12;0;0;2x8@G,1x4@G",
            "65;N;NNNNNN/NNNNN;9;0;6;4;0;",
            "66;N;NNNN/NNN|/NNNT;9;3;0;0;0;2x8@R",
            "67;V;NNNNNN/NNNNN;11;0;10;4;0;1x4@TL,2x8@TR",
            "68;N;NN||NN/NNTTNN;6;3;12;0;0;",
            "69;N;NNNNNN/NNNNN;9;0;0;0;0;",
            "70;N;NNNGNN/NNNNN;9;0;6;0;0;1x4@G",
            "71;N;NNNNNN/NNNNN;10;0;12;0;0;",
            "72;N;NNNNN/NNNNN;8;0;6;0;0;",
            "73;N;NNNNNN/NNNNN;9;0;6;3;0;",
            "74;H;NNN/NN|NN/NNTNN;8;3;0;6;0;",
            "75;V;NNNNNN/|N|N|/TNTNT;10;7;8;4;0;",
            "76;N;NNNNNN/NNNNN;9;0;12;0;0;",
            "77;N;NNNNN|/NNNNNT;9;3;0;0;0;",
            "78;N;NNNNN/NNNNN;9;0;8;0;0;",
            "79;H;NNNNNN/NNNNNN;11;0;12;0;2;2x8@L",
            "80;N;NNNNN/NNNNN/NNN;11;0;12;5;0;",
            "81;N;NNNNNN/NNNNNN;11;0;0;0;0;4x8@T",
            "82;V;NNNNN/NNNN|/NNNNT;11;3;0;6;0;1x4@R",
            "83;N;NNNNN/NNNNN;8;0;12;0;0;",
            "84;N;NNNNNN/NNNNNN;10;0;0;0;0;",
            "85;N;NNNNNN/NNNNNN;10;0;8;0;0;",
            "86;H;NNNN/N|NN|N/NTNNTN;10;3;16;0;0;",
            "87;N;NNNNN|/NNNNNT;8;3;8;0;0;",
            "88;N;NNNNNN/NNNN;9;0;12;0;0;",
            "89;H;NNNNNN/NNNNNN;11;0;10;4;0;2x8@B",
            "90;V;NNNNNN/N|NN|/NTNNT;10;3;12;4;2;",
            "91;N;NNNNNN/NNNNN;9;0;9;0;0;",
            "92;N;NNNNN/NNNNN;8;0;0;0;0;",
            "93;N;NNGNN/NNNNN;8;0;6;2;1;1x4@G",
            "94;H;NNNGNN/NNNNNN;10;0;12;4;2;1x4@G",
            "95;N;GNNNNG/NNNNNN;10;0;0;0;0;1x4@G,1x4@G,1x4@B",
            "96;N;NNNNNN/NNNNNN;10;0;0;6;0;",
            "97;N;NNNNN/NNNN|/NNNNT;10;3;15;0;0;",
            "98;N;NNNNN/NNNNN;10;0;0;0;3;3x8@R",
            "99;H;NNNNNN/NNGNN;9;0;12;5;1;2x8@G",
            "100;V;NNNNNN/NN|NN|/NNTNNT;11;2;16;4;2;1x4@L,2x8@R",
        };

        private sealed class Cell
        {
            public char Kind;
            public int Row;
            public int Column;
            public float X;
            public float Y;
        }

        private sealed class Candidate
        {
            public LevelData Level;
            public SolverResult Solution;
        }

        [MenuItem("GhostPalsSort/Generate Level Flow 11-100")]
        public static void GenerateAllMenu()
        {
            Debug.Log(Generate(11, 100));
            Debug.Log(WriteSequence());
        }

        public static string Generate(int from, int to)
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/Data/Levels", "Flow");
            }

            var report = new StringBuilder();
            for (int specIndex = 0; specIndex < Specs.Length; specIndex++)
            {
                string[] parts = Specs[specIndex].Split(';');
                int number = int.Parse(parts[0], CultureInfo.InvariantCulture);
                if (number < from || number > to)
                {
                    continue;
                }

                report.AppendLine(GenerateOne(parts));
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        private static string GenerateOne(string[] parts)
        {
            int number = int.Parse(parts[0], CultureInfo.InvariantCulture);
            char difficulty = parts[1][0];
            int wanted = difficulty == 'N' ? 3 : difficulty == 'H' ? 6 : 8;
            var candidates = new List<Candidate>();
            int attempts = 0;
            string lastFailure = "";
            for (int attempt = 0; attempt < k_MaxAttempts && candidates.Count < wanted; attempt++)
            {
                attempts++;
                var random = new System.Random(number * 7919 + attempt * 104729);
                LevelData level = Build(parts, random, out string buildError);
                if (level == null)
                {
                    lastFailure = buildError;
                    continue;
                }

                ValidationReport validation = LevelValidator.Validate(level);
                if (!validation.IsValid)
                {
                    lastFailure = "invalid: " + validation.Issues[0].Message;
                    continue;
                }

                SolverResult solution = Solver.Solve(level, k_MaxStates);
                if (solution.Status != SolverStatus.Solvable)
                {
                    lastFailure = "solver " + solution.Status;
                    continue;
                }

                candidates.Add(new Candidate { Level = level, Solution = solution });
            }

            if (candidates.Count == 0)
            {
                return $"L{number:000} FAILED after {attempts} attempts ({lastFailure})";
            }

            // Normal levels take the candidate the solver found easiest; Hard and Very Hard the one it found hardest.
            Candidate pick = candidates[0];
            for (int index = 1; index < candidates.Count; index++)
            {
                bool harder = candidates[index].Solution.ExploredStates > pick.Solution.ExploredStates;
                if (difficulty == 'N' ? !harder : harder)
                {
                    pick = candidates[index];
                }
            }

            string path = $"{Folder}/Level_{number:000}.asset";
            Write(path, pick.Level);
            return $"L{number:000} {parts[1]} ok tubes={CountTargets(pick.Level)} moves={pick.Solution.Moves.Count} states={pick.Solution.ExploredStates} candidates={candidates.Count}/{attempts}";
        }

        private static int CountTargets(LevelData level)
        {
            int count = 0;
            for (int index = 0; index < level.Tubes.Count; index++)
            {
                if (level.Tubes[index].Kind == TubeKind.Target)
                {
                    count++;
                }
            }

            return count;
        }

        private static LevelData Build(string[] parts, System.Random random, out string error)
        {
            error = null;
            int number = int.Parse(parts[0], CultureInfo.InvariantCulture);
            string[] rows = parts[2].Split('/');
            int colorCount = int.Parse(parts[3], CultureInfo.InvariantCulture);
            int tallStart = int.Parse(parts[4], CultureInfo.InvariantCulture);
            int hidden = int.Parse(parts[5], CultureInfo.InvariantCulture);
            int curtains = int.Parse(parts[6], CultureInfo.InvariantCulture);
            int bound = int.Parse(parts[7], CultureInfo.InvariantCulture);
            List<int[]> givers = ParseGivers(parts.Length > 8 ? parts[8] : "");

            var cells = new List<Cell>();
            var windowCells = new List<Cell>();
            var shelves = new List<ShelfData>();
            float extraX;
            float extraY;
            for (int row = 0; row < rows.Length; row++)
            {
                string text = rows[row];
                float y = k_BottomRowY + (rows.Length - 1 - row) * k_RowPitch;
                int runStart = -1;
                for (int column = 0; column <= text.Length; column++)
                {
                    char kind = column < text.Length ? text[column] : '.';
                    float x = (column - (text.Length - 1) * 0.5f) * k_Spacing;
                    if (kind == 'G')
                    {
                        windowCells.Add(new Cell { Kind = 'G', Row = row, Column = column, X = x, Y = y + k_WindowRaise });
                    }

                    bool solid = kind == 'N' || kind == 'T';
                    if (solid)
                    {
                        cells.Add(new Cell { Kind = kind, Row = row, Column = column, X = x, Y = y });
                        if (runStart < 0)
                        {
                            runStart = column;
                        }
                    }
                    else if (runStart >= 0)
                    {
                        shelves.Add(Shelf(text.Length, runStart, column - 1, y));
                        runStart = -1;
                    }
                }

            }

            PlaceGivers(rows, givers, windowCells, cells, out extraX, out extraY);

            // Colors: the first ten are the classic set; Brown only joins when a level needs 11.
            var palette = new List<PalColor>();
            for (int value = 1; value <= 10; value++)
            {
                palette.Add((PalColor)value);
            }

            Shuffle(palette, random);
            var colors = palette.GetRange(0, Math.Min(colorCount, 10));
            if (colorCount == 11)
            {
                colors.Add(PalColor.Brown);
                Shuffle(colors, random);
            }

            var tallCells = cells.FindAll(c => c.Kind == 'T');
            var giverCells = cells.FindAll(c => c.Kind == 'G');
            var normalCells = cells.FindAll(c => c.Kind == 'N');
            if (giverCells.Count != givers.Count)
            {
                error = "giver count mismatch";
                return null;
            }

            var pool = new List<PalColor>();
            for (int index = 0; index < colors.Count; index++)
            {
                int total = index < tallCells.Count ? k_TallCapacity : k_TargetCapacity;
                int keep = index < tallCells.Count ? total - tallStart : total;
                for (int count = 0; count < keep; count++)
                {
                    pool.Add(colors[index]);
                }
            }

            Shuffle(pool, random);
            var giverQueues = new List<List<PalData>>();
            for (int giver = 0; giver < givers.Count; giver++)
            {
                var queue = new List<PalData>();
                for (int count = 0; count < givers[giver][1]; count++)
                {
                    queue.Add(new PalData(pool[pool.Count - 1], false));
                    pool.RemoveAt(pool.Count - 1);
                }

                giverQueues.Add(queue);
            }

            int filled = (pool.Count + k_TargetCapacity - 1) / k_TargetCapacity;
            int empties = normalCells.Count - filled;
            if (empties < 0)
            {
                error = "not enough tubes";
                return null;
            }

            // Empty tubes go to the right end, bottom row first.
            var emptyOrder = new List<Cell>(normalCells);
            emptyOrder.Sort((a, b) => a.Row != b.Row ? b.Row.CompareTo(a.Row) : b.Column.CompareTo(a.Column));
            var isEmpty = new HashSet<Cell>(emptyOrder.GetRange(0, empties));
            var fillCells = normalCells.FindAll(c => !isEmpty.Contains(c));

            List<List<PalColor>> contents = null;
            for (int shuffle = 0; shuffle < 60 && contents == null; shuffle++)
            {
                Shuffle(pool, random);
                contents = Deal(pool, fillCells.Count);
            }

            if (contents == null)
            {
                error = "no clean shuffle";
                return null;
            }

            var colorByCell = new Dictionary<Cell, List<PalColor>>();
            for (int index = 0; index < fillCells.Count; index++)
            {
                colorByCell[fillCells[index]] = contents[index];
            }

            var normalColors = colors.GetRange(tallCells.Count, colors.Count - tallCells.Count);
            // Curtains go on filled tubes first (on some attempts anywhere, so empty tubes can be covered too).
            // Curtains open in a chain: each curtain's color has no Pal under a curtain that is still closed.
            var covered = new Dictionary<Cell, PalColor>();
            var coverChoices = new List<Cell>(fillCells);
            Shuffle(coverChoices, random);
            var coverEmpties = normalCells.FindAll(c => isEmpty.Contains(c));
            Shuffle(coverEmpties, random);
            coverChoices.AddRange(coverEmpties);
            if (random.Next(3) == 0)
            {
                Shuffle(coverChoices, random);
            }

            var closed = coverChoices.GetRange(0, Math.Min(curtains, coverChoices.Count));
            while (closed.Count > 0)
            {
                var blocked = new HashSet<PalColor>();
                foreach (Cell cell in closed)
                {
                    if (colorByCell.TryGetValue(cell, out List<PalColor> under))
                    {
                        blocked.UnionWith(under);
                    }
                }

                var available = colors.FindAll(c => !blocked.Contains(c));
                if (available.Count == 0 && !FreeOneColor(colors, closed, colorByCell, covered, random, out available))
                {
                    error = "no free curtain color";
                    return null;
                }

                int pickIndex = random.Next(closed.Count);
                Cell next = closed[pickIndex];
                closed.RemoveAt(pickIndex);
                covered[next] = available[random.Next(available.Count)];
            }

            var boundByCell = new Dictionary<Cell, PalColor>();
            var boundChoices = normalCells.FindAll(c => !covered.ContainsKey(c));
            Shuffle(boundChoices, random);
            var boundColors = new List<PalColor>(normalColors);
            Shuffle(boundColors, random);
            for (int index = 0; index < bound && index < boundChoices.Count && index < boundColors.Count; index++)
            {
                boundByCell[boundChoices[index]] = boundColors[index];
            }

            // Hidden Pals sit just under the visible top Pal, top rows first.
            var hiddenByCell = new Dictionary<Cell, int>();
            var hideChoices = fillCells.FindAll(c => !covered.ContainsKey(c) && colorByCell[c].Count >= 2);
            Shuffle(hideChoices, random);
            hideChoices.Sort((a, b) => a.Row.CompareTo(b.Row));
            int perTube = hideChoices.Count == 0 ? 0 : Math.Min(3, Math.Max(1, (hidden + hideChoices.Count - 1) / hideChoices.Count));
            int remaining = hidden;
            for (int index = 0; index < hideChoices.Count && remaining > 0; index++)
            {
                int count = Math.Min(Math.Min(perTube, colorByCell[hideChoices[index]].Count - 1), remaining);
                hiddenByCell[hideChoices[index]] = count;
                remaining -= count;
            }

            for (int pass = 0; pass < 3 && remaining > 0; pass++)
            {
                for (int index = 0; index < hideChoices.Count && remaining > 0; index++)
                {
                    Cell cell = hideChoices[index];
                    int current = hiddenByCell.TryGetValue(cell, out int value) ? value : 0;
                    if (current < Math.Min(3, colorByCell[cell].Count - 1))
                    {
                        hiddenByCell[cell] = current + 1;
                        remaining--;
                    }
                }
            }

            var tubes = new List<TubeData>(cells.Count);
            int tallIndex = 0;
            int giverIndex = 0;
            for (int index = 0; index < cells.Count; index++)
            {
                Cell cell = cells[index];
                switch (cell.Kind)
                {
                    case 'T':
                    {
                        var pals = new List<PalData>();
                        for (int count = 0; count < tallStart; count++)
                        {
                            pals.Add(new PalData(colors[tallIndex], false));
                        }

                        tallIndex++;
                        tubes.Add(new TubeData(TubeKind.Target, k_TallCapacity, cell.X, cell.Y, PalColor.None, PalColor.None, pals, 0, new List<PalData>()));
                        break;
                    }
                    case 'G':
                    {
                        int slots = givers[giverIndex][0];
                        tubes.Add(new TubeData(TubeKind.Giver, slots, cell.X, cell.Y, PalColor.None, PalColor.None, new List<PalData>(), slots, giverQueues[giverIndex]));
                        giverIndex++;
                        break;
                    }
                    default:
                    {
                        var pals = new List<PalData>();
                        if (colorByCell.TryGetValue(cell, out List<PalColor> stack))
                        {
                            int hide = hiddenByCell.TryGetValue(cell, out int value) ? value : 0;
                            for (int slot = 0; slot < stack.Count; slot++)
                            {
                                bool mystery = slot < stack.Count - 1 && slot >= stack.Count - 1 - hide;
                                pals.Add(new PalData(stack[slot], mystery));
                            }
                        }

                        PalColor cover = covered.TryGetValue(cell, out PalColor coverColor) ? coverColor : PalColor.None;
                        PalColor boundColor = boundByCell.TryGetValue(cell, out PalColor b) ? b : PalColor.None;
                        tubes.Add(new TubeData(TubeKind.Target, k_TargetCapacity, cell.X, cell.Y, boundColor, cover, pals, 0, new List<PalData>()));
                        break;
                    }
                }
            }

            // Curtain swaps can rebuild a finished tube; a level must not start with a sorted tube.
            foreach (List<PalColor> stack in colorByCell.Values)
            {
                if (stack.Count == k_TargetCapacity && stack.TrueForAll(c => c == stack[0]))
                {
                    error = "starts with a sorted tube";
                    return null;
                }
            }

            return new LevelData($"level_{number:000}", k_TargetCapacity, tubes, extraX, extraY) { Shelves = shelves, TubeScale = 1f };
        }

        // Moves every Pal of one color out from under the closed curtains (swapping with Pals in open tubes), so
        // that color can lock first and open a curtain.
        private static bool FreeOneColor(List<PalColor> colors, List<Cell> closed, Dictionary<Cell, List<PalColor>> colorByCell,
            Dictionary<Cell, PalColor> covered, System.Random random, out List<PalColor> available)
        {
            available = new List<PalColor>();
            var closedSet = new HashSet<Cell>(closed);
            var open = new List<Cell>();
            foreach (KeyValuePair<Cell, List<PalColor>> pair in colorByCell)
            {
                if (!closedSet.Contains(pair.Key) && !covered.ContainsKey(pair.Key))
                {
                    open.Add(pair.Key);
                }
            }

            if (open.Count == 0)
            {
                return false;
            }

            PalColor best = PalColor.None;
            int bestCount = int.MaxValue;
            foreach (PalColor color in colors)
            {
                int count = 0;
                foreach (Cell cell in closed)
                {
                    if (colorByCell.TryGetValue(cell, out List<PalColor> under))
                    {
                        count += under.FindAll(c => c == color).Count;
                    }
                }

                if (count < bestCount)
                {
                    best = color;
                    bestCount = count;
                }
            }

            foreach (Cell cell in closed)
            {
                if (!colorByCell.TryGetValue(cell, out List<PalColor> under))
                {
                    continue;
                }

                for (int slot = 0; slot < under.Count; slot++)
                {
                    if (under[slot] != best)
                    {
                        continue;
                    }

                    bool swapped = false;
                    for (int tries = 0; tries < 40 && !swapped; tries++)
                    {
                        List<PalColor> other = colorByCell[open[random.Next(open.Count)]];
                        int otherSlot = random.Next(other.Count);
                        if (other[otherSlot] != best)
                        {
                            (under[slot], other[otherSlot]) = (other[otherSlot], under[slot]);
                            swapped = true;
                        }
                    }

                    if (!swapped)
                    {
                        return false;
                    }
                }
            }

            available.Add(best);
            return true;
        }

        private static ShelfData Shelf(int rowLength, int first, int last, float rowY)
        {
            float firstX = (first - (rowLength - 1) * 0.5f) * k_Spacing;
            float lastX = (last - (rowLength - 1) * 0.5f) * k_Spacing;
            float width = lastX - firstX + k_TubeWidth + 2f * k_ShelfMargin;
            return new ShelfData((firstX + lastX) * 0.5f, rowY + k_ShelfOffset, width / k_StandardShelfWidth);
        }

        // Deals the pool into tubes of 4 (the last one takes the rest) and rejects deals that start with a complete
        // tube or a run of 3 same-colored Pals.
        private static List<List<PalColor>> Deal(List<PalColor> pool, int tubeCount)
        {
            var result = new List<List<PalColor>>(tubeCount);
            for (int tube = 0; tube < tubeCount; tube++)
            {
                int start = tube * k_TargetCapacity;
                int count = Math.Min(k_TargetCapacity, pool.Count - start);
                var stack = pool.GetRange(start, count);
                int run = 1;
                for (int slot = 1; slot < stack.Count; slot++)
                {
                    run = stack[slot] == stack[slot - 1] ? run + 1 : 1;
                    if (run >= 3)
                    {
                        return null;
                    }
                }

                result.Add(stack);
            }

            return result;
        }

        private static List<int[]> ParseGivers(string text)
        {
            var result = new List<int[]>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return result;
            }

            foreach (string item in text.Split(','))
            {
                string[] at = item.Split('@');
                string[] pair = at[0].Split('x');
                result.Add(new[] { int.Parse(pair[0], CultureInfo.InvariantCulture), int.Parse(pair[1], CultureInfo.InvariantCulture), AnchorCode(at.Length > 1 ? at[1] : "G") });
            }

            return result;
        }

        private const int k_AnchorG = 0;
        private const int k_AnchorT = 1;
        private const int k_AnchorTL = 2;
        private const int k_AnchorTR = 3;
        private const int k_AnchorL = 4;
        private const int k_AnchorR = 5;
        private const int k_AnchorSR = 6;
        private const int k_AnchorB = 7;
        private const float k_WindowRaise = 0.5f;
        private const float k_AboveBoard = 3.75f;
        private const float k_BelowBoard = 3.2f;
        private const float k_WallGap = 1.1f;

        private static int AnchorCode(string anchor)
        {
            switch (anchor)
            {
                case "T": return k_AnchorT;
                case "TL": return k_AnchorTL;
                case "TR": return k_AnchorTR;
                case "L": return k_AnchorL;
                case "R": return k_AnchorR;
                case "SR": return k_AnchorSR;
                case "B": return k_AnchorB;
                default: return k_AnchorG;
            }
        }

        // Puts each giver window at its anchor and appends it to the cells (in giver order), then picks the extra
        // tube spot on a side no giver uses: right of the bottom row, else left, else below, else above.
        private static void PlaceGivers(string[] rows, List<int[]> givers, List<Cell> windowCells, List<Cell> cells, out float extraX, out float extraY)
        {
            float topY = k_BottomRowY + (rows.Length - 1) * k_RowPitch;
            float topHalf = Math.Max((rows[0].Length - 1) * 0.5f * k_Spacing, k_Spacing);
            float bottomHalf = (rows[rows.Length - 1].Length - 1) * 0.5f * k_Spacing;
            float maxHalf = 0f;
            foreach (string row in rows)
            {
                maxHalf = Math.Max(maxHalf, (row.Length - 1) * 0.5f * k_Spacing);
            }

            float wallY = rows.Length > 1 ? k_BottomRowY + k_RowPitch * 0.5f : k_BottomRowY;
            var used = new bool[8];
            int windowIndex = 0;
            foreach (int[] giver in givers)
            {
                int anchor = giver[2];
                used[anchor] = true;
                Cell cell;
                switch (anchor)
                {
                    case k_AnchorT: cell = new Cell { X = 0f, Y = topY + k_AboveBoard }; break;
                    case k_AnchorTL: cell = new Cell { X = -topHalf, Y = topY + k_AboveBoard }; break;
                    case k_AnchorTR: cell = new Cell { X = topHalf, Y = topY + k_AboveBoard }; break;
                    case k_AnchorL: cell = new Cell { X = -(maxHalf + k_WallGap), Y = wallY }; break;
                    case k_AnchorR: cell = new Cell { X = maxHalf + k_WallGap, Y = wallY }; break;
                    case k_AnchorSR: cell = new Cell { X = topHalf + k_WallGap, Y = topY }; break;
                    case k_AnchorB: cell = new Cell { X = 0f, Y = k_BottomRowY - k_BelowBoard }; break;
                    default: cell = windowCells[windowIndex++]; break;
                }

                cell.Kind = 'G';
                cell.Row = -1;
                cells.Add(cell);
            }

            if (!used[k_AnchorR])
            {
                extraX = bottomHalf + k_Spacing;
                extraY = k_BottomRowY;
            }
            else if (!used[k_AnchorL])
            {
                extraX = -(bottomHalf + k_Spacing);
                extraY = k_BottomRowY;
            }
            else if (!used[k_AnchorB])
            {
                extraX = 0f;
                extraY = k_BottomRowY - k_BelowBoard;
            }
            else
            {
                extraX = 0f;
                extraY = topY + k_AboveBoard;
            }
        }

        private static void Shuffle<T>(List<T> list, System.Random random)
        {
            for (int index = list.Count - 1; index > 0; index--)
            {
                int other = random.Next(index + 1);
                (list[index], list[other]) = (list[other], list[index]);
            }
        }

        private static void Write(string path, LevelData level)
        {
            var definition = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<LevelDefinition>();
                AssetDatabase.CreateAsset(definition, path);
            }

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("m_Id").stringValue = level.Id;
            serialized.FindProperty("m_TargetCapacity").intValue = level.TargetCapacity;
            serialized.FindProperty("m_ExtraTubeSpot").vector2Value = new Vector2(level.ExtraTubeSpotX, level.ExtraTubeSpotY);
            serialized.FindProperty("m_TubeScale").floatValue = level.TubeScale;
            SerializedProperty shelves = serialized.FindProperty("m_Shelves");
            SerializedProperty widths = serialized.FindProperty("m_ShelfWidths");
            shelves.arraySize = level.Shelves.Count;
            widths.arraySize = level.Shelves.Count;
            for (int index = 0; index < level.Shelves.Count; index++)
            {
                shelves.GetArrayElementAtIndex(index).vector2Value = new Vector2(level.Shelves[index].X, level.Shelves[index].Y);
                widths.GetArrayElementAtIndex(index).floatValue = level.Shelves[index].WidthScale;
            }

            SerializedProperty tubes = serialized.FindProperty("m_Tubes");
            tubes.arraySize = level.Tubes.Count;
            for (int index = 0; index < level.Tubes.Count; index++)
            {
                TubeData data = level.Tubes[index];
                SerializedProperty tube = tubes.GetArrayElementAtIndex(index);
                tube.FindPropertyRelative("m_Kind").intValue = (int)data.Kind;
                tube.FindPropertyRelative("m_Capacity").intValue = data.Capacity;
                tube.FindPropertyRelative("m_Position").vector2Value = new Vector2(data.X, data.Y);
                tube.FindPropertyRelative("m_BoundColor").intValue = (int)data.BoundColor;
                tube.FindPropertyRelative("m_CoverColor").intValue = (int)data.CoverColor;
                tube.FindPropertyRelative("m_GiverVisibleSlots").intValue = data.GiverVisibleSlots;
                WritePals(tube.FindPropertyRelative("m_Contents"), data.Contents);
                WritePals(tube.FindPropertyRelative("m_GiverQueue"), data.GiverQueue);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }

        private static void WritePals(SerializedProperty list, IReadOnlyList<PalData> pals)
        {
            list.arraySize = pals.Count;
            for (int index = 0; index < pals.Count; index++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("m_Color").intValue = (int)pals[index].Color;
                entry.FindPropertyRelative("m_IsMystery").boolValue = pals[index].IsMystery;
            }
        }

        // Keeps the first ten levels of the sequence and appends Flow/Level_011..100 after them.
        public static string WriteSequence()
        {
            var sequence = AssetDatabase.LoadAssetAtPath<LevelSequence>(k_SequencePath);
            var serialized = new SerializedObject(sequence);
            SerializedProperty list = serialized.FindProperty("m_Levels");
            var levels = new List<UnityEngine.Object>();
            for (int index = 0; index < k_KeptLevels && index < list.arraySize; index++)
            {
                levels.Add(list.GetArrayElementAtIndex(index).objectReferenceValue);
            }

            var missing = new List<int>();
            for (int number = k_KeptLevels + 1; number <= 100; number++)
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{Folder}/Level_{number:000}.asset");
                if (level == null)
                {
                    missing.Add(number);
                    continue;
                }

                levels.Add(level);
            }

            list.arraySize = levels.Count;
            for (int index = 0; index < levels.Count; index++)
            {
                list.GetArrayElementAtIndex(index).objectReferenceValue = levels[index];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sequence);
            AssetDatabase.SaveAssets();
            return $"sequence: {levels.Count} levels, missing: {string.Join(",", missing)}";
        }
    }
}
#endif
