using System.Collections.Generic;
using System.Text;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.Tools
{
    public static class SampleLevelsMenu
    {
        private const string k_LevelsFolder = "Assets/Data/Levels";
        private const string k_SequencePath = k_LevelsFolder + "/LevelSequence.asset";

        [MenuItem("GhostPalsSort/Rebuild Sample Levels")]
        public static void Rebuild()
        {
            Debug.Log(RebuildAll());
        }

        public static string RebuildAll()
        {
            var summary = new StringBuilder();
            summary.AppendLine("name | colors | tubes | status | moves | states");
            var written = new List<LevelDefinition>(SampleLevels.Specs.Length);

            for (int levelIndex = 0; levelIndex < SampleLevels.Specs.Length; levelIndex++)
            {
                string name = $"Level_{levelIndex + 1:000}";
                string id = $"level_{levelIndex + 1:000}";
                LevelWriteResult result = LevelAssetWriter.Write($"{k_LevelsFolder}/{name}.asset", id, SampleLevels.Specs[levelIndex]);
                AppendRow(summary, name, result);
                if (result.Success)
                {
                    written.Add(result.Definition);
                }
            }

            AssetDatabase.SaveAssets();
            WriteSequence(written);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            summary.Append("sequence: ").Append(written.Count).Append(" of ").Append(SampleLevels.Specs.Length).Append(" levels");
            return summary.ToString();
        }

        private static void AppendRow(StringBuilder summary, string name, LevelWriteResult result)
        {
            if (result.Level == null)
            {
                summary.Append(name).Append(" | - | - | ").AppendLine(result.Message);
                return;
            }

            summary.Append(name)
                .Append(" | ").Append(CountColors(result.Level))
                .Append(" | ").Append(result.Level.Tubes.Count)
                .Append(" | ").Append(result.Success ? result.Solution.Status.ToString() : result.Message);
            if (result.Solution != null)
            {
                summary.Append(" | ").Append(result.Solution.Moves.Count).Append(" | ").Append(result.Solution.ExploredStates);
            }

            summary.AppendLine();
        }

        private static int CountColors(LevelData level)
        {
            var seen = new bool[256];
            for (int tubeIndex = 0; tubeIndex < level.Tubes.Count; tubeIndex++)
            {
                MarkColors(seen, level.Tubes[tubeIndex].Contents);
                MarkColors(seen, level.Tubes[tubeIndex].GiverQueue);
            }

            int count = 0;
            for (int color = 1; color < (int)PalColor.Hidden; color++)
            {
                if (seen[color])
                {
                    count++;
                }
            }

            return count;
        }

        private static void MarkColors(bool[] seen, IReadOnlyList<PalData> pals)
        {
            for (int palIndex = 0; pals != null && palIndex < pals.Count; palIndex++)
            {
                seen[(int)pals[palIndex].Color] = true;
            }
        }

        private static void WriteSequence(List<LevelDefinition> levels)
        {
            var sequence = AssetDatabase.LoadAssetAtPath<LevelSequence>(k_SequencePath);
            if (sequence == null)
            {
                sequence = ScriptableObject.CreateInstance<LevelSequence>();
                AssetDatabase.CreateAsset(sequence, k_SequencePath);
            }

            var serialized = new SerializedObject(sequence);
            SerializedProperty list = serialized.FindProperty("m_Levels");
            list.arraySize = levels.Count;
            for (int levelIndex = 0; levelIndex < levels.Count; levelIndex++)
            {
                list.GetArrayElementAtIndex(levelIndex).objectReferenceValue = levels[levelIndex];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sequence);
        }
    }
}
