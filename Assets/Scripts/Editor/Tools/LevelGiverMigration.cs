using System.Collections.Generic;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Logic.Validation;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.Tools
{
    // Converts multi-slot Pal Givers to the one-slot arch giver. Old visible Pals (the queue front, bottom first) are
    // taken top first by the player, so the new queue is those Pals reversed, followed by the rest of the old queue.
    public static class LevelGiverMigration
    {
        private const string k_LevelsFolder = "Assets/Data/Levels";

        public static List<T> BuildArchQueue<T>(IReadOnlyList<T> visibleBottomFirst, IReadOnlyList<T> queue)
        {
            var result = new List<T>(visibleBottomFirst.Count + queue.Count);
            for (int index = visibleBottomFirst.Count - 1; index >= 0; index--)
            {
                result.Add(visibleBottomFirst[index]);
            }

            result.AddRange(queue);
            return result;
        }

        [MenuItem("GhostPalsSort/Migrate Givers To Arch")]
        public static void MigrateAll()
        {
            string[] guids = AssetDatabase.FindAssets("t:LevelDefinition", new[] { k_LevelsFolder });
            int migrated = 0;
            for (int guidIndex = 0; guidIndex < guids.Length; guidIndex++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[guidIndex]);
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
                if (level != null && Migrate(level))
                {
                    migrated++;
                    Report(level);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Giver migration: {migrated} of {guids.Length} levels migrated.");
        }

        private static bool Migrate(LevelDefinition level)
        {
            var serialized = new SerializedObject(level);
            SerializedProperty tubes = serialized.FindProperty("m_Tubes");
            bool changed = false;
            for (int tubeIndex = 0; tubeIndex < tubes.arraySize; tubeIndex++)
            {
                SerializedProperty tube = tubes.GetArrayElementAtIndex(tubeIndex);
                if (tube.FindPropertyRelative("m_Kind").intValue != (int)TubeKind.Giver)
                {
                    continue;
                }

                SerializedProperty slots = tube.FindPropertyRelative("m_GiverVisibleSlots");
                SerializedProperty capacity = tube.FindPropertyRelative("m_Capacity");
                if (slots.intValue <= 1 && capacity.intValue <= 1)
                {
                    continue;
                }

                MigrateTube(level, tube, slots, capacity);
                changed = true;
            }

            if (changed)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(level);
            }

            return changed;
        }

        private static void MigrateTube(LevelDefinition level, SerializedProperty tube, SerializedProperty slots, SerializedProperty capacity)
        {
            SerializedProperty contents = tube.FindPropertyRelative("m_Contents");
            SerializedProperty queueProperty = tube.FindPropertyRelative("m_GiverQueue");

            // LevelBuilder fills the visible slots from the queue front (first dequeued = bottom); Contents is empty for givers.
            var all = new List<(int Color, bool Mystery)>();
            ReadPals(contents, all);
            int contentsCount = all.Count;
            ReadPals(queueProperty, all);

            int visibleCount = Mathf.Min(Mathf.Max(slots.intValue, 1), all.Count);
            var visible = all.GetRange(0, visibleCount);
            var rest = all.GetRange(visibleCount, all.Count - visibleCount);
            List<(int Color, bool Mystery)> arch = BuildArchQueue(visible, rest);
            if (contentsCount > 0)
            {
                Debug.LogWarning($"{level.name}: giver had {contentsCount} Contents entries; folded into the queue.");
            }

            contents.arraySize = 0;
            WritePals(queueProperty, arch);
            slots.intValue = 1;
            capacity.intValue = 1;
        }

        private static void ReadPals(SerializedProperty list, List<(int Color, bool Mystery)> into)
        {
            for (int palIndex = 0; palIndex < list.arraySize; palIndex++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(palIndex);
                into.Add((entry.FindPropertyRelative("m_Color").intValue, entry.FindPropertyRelative("m_IsMystery").boolValue));
            }
        }

        private static void WritePals(SerializedProperty list, List<(int Color, bool Mystery)> pals)
        {
            list.arraySize = pals.Count;
            for (int palIndex = 0; palIndex < pals.Count; palIndex++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(palIndex);
                entry.FindPropertyRelative("m_Color").intValue = pals[palIndex].Color;
                entry.FindPropertyRelative("m_IsMystery").boolValue = pals[palIndex].Mystery;
            }
        }

        private static void Report(LevelDefinition level)
        {
            LevelData data = LevelDataConverter.Convert(level);
            ValidationReport report = LevelValidator.Validate(data);
            for (int issueIndex = 0; issueIndex < report.Issues.Count; issueIndex++)
            {
                Debug.LogWarning($"{level.name}: validation: {report.Issues[issueIndex].Message}");
            }

            SolverResult result = Solver.Solve(data, Solver.DefaultMaxStates);
            string line = $"{level.name}: migrated giver, validator {(report.IsValid ? "ok" : "FAILED")}, solver {result.Status} ({result.ExploredStates} states)";
            if (result.Status == SolverStatus.Solvable && report.IsValid)
            {
                Debug.Log(line);
            }
            else
            {
                Debug.LogWarning(line);
            }
        }
    }
}
