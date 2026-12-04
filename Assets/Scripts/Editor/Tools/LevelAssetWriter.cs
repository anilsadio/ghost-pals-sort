using System;
using System.Collections.Generic;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Logic.Validation;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.Tools
{
    public static class LevelAssetWriter
    {
        public static LevelWriteResult Write(string assetPath, string id, string spec, int maxStates = Solver.DefaultMaxStates)
        {
            LevelData level;
            try
            {
                level = LevelLayout.Apply(LevelSpecParser.Parse(id, spec));
            }
            catch (FormatException exception)
            {
                return Fail(assetPath, $"parse error: {exception.Message}", null, null);
            }

            ValidationReport report = LevelValidator.Validate(level);
            if (!report.IsValid)
            {
                return Fail(assetPath, "invalid: " + Describe(report), level, null);
            }

            SolverResult solution = Solver.Solve(level, maxStates);
            if (solution.Status != SolverStatus.Solvable)
            {
                return Fail(assetPath, $"solver says {solution.Status} after {solution.ExploredStates} states", level, solution);
            }

            LevelDefinition definition = CreateOrLoad(assetPath);
            Fill(definition, level);
            return new LevelWriteResult(true, "written", level, solution, definition);
        }

        private static LevelWriteResult Fail(string assetPath, string reason, LevelData level, SolverResult solution)
        {
            string message = $"Refused to write {assetPath}: {reason}";
            Debug.LogError(message);
            return new LevelWriteResult(false, message, level, solution, null);
        }

        private static string Describe(ValidationReport report)
        {
            var builder = new System.Text.StringBuilder();
            for (int index = 0; index < report.Issues.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append("; ");
                }

                builder.Append(report.Issues[index].Message);
            }

            return builder.ToString();
        }

        private static LevelDefinition CreateOrLoad(string assetPath)
        {
            var definition = AssetDatabase.LoadAssetAtPath<LevelDefinition>(assetPath);
            if (definition != null)
            {
                return definition;
            }

            definition = ScriptableObject.CreateInstance<LevelDefinition>();
            AssetDatabase.CreateAsset(definition, assetPath);
            return definition;
        }

        private static void Fill(LevelDefinition definition, LevelData level)
        {
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("m_Id").stringValue = level.Id;
            serialized.FindProperty("m_TargetCapacity").intValue = level.TargetCapacity;
            serialized.FindProperty("m_ExtraTubeSpot").vector2Value = new Vector2(level.ExtraTubeSpotX, level.ExtraTubeSpotY);

            FillShelves(serialized.FindProperty("m_Shelves"), level.Shelves);

            SerializedProperty tubes = serialized.FindProperty("m_Tubes");
            tubes.arraySize = level.Tubes.Count;
            for (int tubeIndex = 0; tubeIndex < level.Tubes.Count; tubeIndex++)
            {
                FillTube(tubes.GetArrayElementAtIndex(tubeIndex), level.Tubes[tubeIndex]);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }

        private static void FillShelves(SerializedProperty list, IReadOnlyList<ShelfData> shelves)
        {
            int count = shelves == null ? 0 : shelves.Count;
            list.arraySize = count;
            for (int shelfIndex = 0; shelfIndex < count; shelfIndex++)
            {
                list.GetArrayElementAtIndex(shelfIndex).vector2Value = new Vector2(shelves[shelfIndex].X, shelves[shelfIndex].Y);
            }
        }

        private static void FillTube(SerializedProperty tube, TubeData data)
        {
            tube.FindPropertyRelative("m_Kind").intValue = (int)data.Kind;
            tube.FindPropertyRelative("m_Capacity").intValue = data.Capacity;
            tube.FindPropertyRelative("m_Position").vector2Value = new Vector2(data.X, data.Y);
            tube.FindPropertyRelative("m_BoundColor").intValue = (int)data.BoundColor;
            tube.FindPropertyRelative("m_CoverColor").intValue = (int)data.CoverColor;
            tube.FindPropertyRelative("m_GiverVisibleSlots").intValue = data.GiverVisibleSlots;
            FillPals(tube.FindPropertyRelative("m_Contents"), data.Contents);
            FillPals(tube.FindPropertyRelative("m_GiverQueue"), data.GiverQueue);
        }

        private static void FillPals(SerializedProperty list, IReadOnlyList<PalData> pals)
        {
            int count = pals == null ? 0 : pals.Count;
            list.arraySize = count;
            for (int palIndex = 0; palIndex < count; palIndex++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(palIndex);
                entry.FindPropertyRelative("m_Color").intValue = (int)pals[palIndex].Color;
                entry.FindPropertyRelative("m_IsMystery").boolValue = pals[palIndex].IsMystery;
            }
        }
    }
}
