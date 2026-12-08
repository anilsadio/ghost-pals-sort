using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Logic.Validation;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.Tools
{
    // Menu entry: validates and solves every roster level, writes docs/LEVELS.md.
    internal static class LevelReportWriter
    {
        private const string k_SequencePath = "Assets/Data/Levels/LevelSequence.asset";
        private const string k_OutputPath = "docs/LEVELS.md";

        [MenuItem("GhostPalsSort/Levels/Write Level Report")]
        public static void Write()
        {
            var sequence = AssetDatabase.LoadAssetAtPath<LevelSequence>(k_SequencePath);
            if (sequence == null)
            {
                UnityEngine.Debug.LogError($"Level report: no LevelSequence at {k_SequencePath}");
                return;
            }

            var rows = new List<LevelReportRow>(sequence.Count);
            var clock = new Stopwatch();
            try
            {
                for (int levelIndex = 0; levelIndex < sequence.Count; levelIndex++)
                {
                    EditorUtility.DisplayProgressBar("Level report", $"Level {levelIndex + 1}/{sequence.Count}", (float)levelIndex / sequence.Count);
                    LevelDefinition definition = sequence.Get(levelIndex);
                    LevelData data = LevelDataConverter.Convert(definition);
                    bool valid = LevelValidator.Validate(data).IsValid;
                    clock.Restart();
                    SolverResult result = Solver.Solve(data, Solver.DefaultMaxStates);
                    clock.Stop();
                    UnityEngine.Debug.Log($"Level report: {levelIndex + 1} {definition.name} {result.Status} {clock.ElapsedMilliseconds} ms");
                    rows.Add(Describe(levelIndex + 1, definition.name, data, valid, result));
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, k_OutputPath);
            File.WriteAllText(path, LevelReportFormatter.Format(rows, Solver.DefaultMaxStates));
            UnityEngine.Debug.Log($"Level report written: {k_OutputPath} ({rows.Count} levels)");
        }

        internal static LevelReportRow Describe(int number, string name, LevelData data, bool valid, SolverResult result)
        {
            var colors = new HashSet<PalColor>();
            int pals = 0;
            bool mystery = false;
            bool covered = false;
            bool giver = false;
            bool bound = false;
            bool reserve = false;
            for (int tubeIndex = 0; tubeIndex < data.Tubes.Count; tubeIndex++)
            {
                TubeData tube = data.Tubes[tubeIndex];
                giver |= tube.Kind == TubeKind.Giver;
                reserve |= tube.Kind == TubeKind.Reserve;
                covered |= tube.CoverColor != PalColor.None;
                bound |= tube.BoundColor != PalColor.None;
                pals += Tally(tube.Contents, colors, ref mystery);
                pals += Tally(tube.GiverQueue, colors, ref mystery);
            }

            var obstacles = new List<string>();
            if (mystery) { obstacles.Add("Mystery"); }
            if (covered) { obstacles.Add("Covered"); }
            if (giver) { obstacles.Add("Giver"); }
            if (bound) { obstacles.Add("Color"); }
            if (reserve) { obstacles.Add("Reserve"); }

            int moves = result.Status == SolverStatus.Solvable ? result.Moves.Count : 0;
            return new LevelReportRow(number, name, data.Tubes.Count, colors.Count, pals,
                obstacles.Count == 0 ? "-" : string.Join(", ", obstacles), data.Difficulty.ToString(), valid,
                result.Status.ToString(), moves, result.ExploredStates);
        }

        private static int Tally(IReadOnlyList<PalData> pals, HashSet<PalColor> colors, ref bool mystery)
        {
            for (int palIndex = 0; palIndex < pals.Count; palIndex++)
            {
                colors.Add(pals[palIndex].Color);
                mystery |= pals[palIndex].IsMystery;
            }

            return pals.Count;
        }
    }
}
