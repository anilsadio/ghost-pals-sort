using System;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Validation;
using GhostPalsSort.Presentation.Layout;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The level's own settings row: name, snap and fit, id, target capacity, and adding tubes and shelves.
    public sealed class LevelHeaderPanel
    {
        private const float k_ToggleWidth = 80f;
        private const float k_IdLabelWidth = 18f;
        private const float k_IdFieldWidth = 140f;
        private const float k_CapacityLabelWidth = 100f;
        private const float k_CapacitySliderWidth = 200f;
        private const float k_DifficultyLabelWidth = 62f;
        private const float k_DifficultyFieldWidth = 90f;
        private const float k_TubesLabelWidth = 64f;
        private const float k_ShelvesLabelWidth = 80f;
        private const float k_AddTubeWidth = 70f;
        private const float k_AddReserveWidth = 80f;
        private const float k_Gap = 12f;

        private readonly LevelEditorState m_State;
        private readonly LevelEditCommands m_Commands;
        private readonly IRosterQuery m_Roster;
        private readonly Action m_FitView;
        private readonly Func<Vector2> m_NewShelfPosition;

        public LevelHeaderPanel(LevelEditorState state, LevelEditCommands commands, IRosterQuery roster, Action fitView, Func<Vector2> newShelfPosition)
        {
            m_State = state;
            m_Commands = commands;
            m_Roster = roster;
            m_FitView = fitView;
            m_NewShelfPosition = newShelfPosition;
        }

        public void Draw(LevelDefinition level)
        {
            DrawTitleRow(level);
            DrawSettingsRow();
        }

        private void DrawTitleRow(LevelDefinition level)
        {
            int rosterIndex = m_Roster.IndexOf(level);
            string where = rosterIndex >= 0 ? $"(roster #{rosterIndex + 1})" : "(not in roster)";
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label($"{level.name}  {where}", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                m_State.SnapEnabled = GUILayout.Toggle(m_State.SnapEnabled, "Snap 0.25", EditorStyles.miniButtonLeft, GUILayout.Width(k_ToggleWidth));
                if (GUILayout.Button("Fit view", EditorStyles.miniButtonRight, GUILayout.Width(k_ToggleWidth)))
                {
                    m_FitView();
                }
            }
        }

        private void DrawSettingsRow()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawId();
                GUILayout.Space(k_Gap);
                DrawExtraTubeCapacity();
                GUILayout.Space(k_Gap);
                DrawDifficulty();
                GUILayout.Space(k_Gap);
                DrawTubeButtons();
                GUILayout.Space(k_Gap);
                DrawShelfButton();
                GUILayout.FlexibleSpace();
            }
        }

        private void DrawId()
        {
            SerializedProperty id = m_State.LevelSO.FindProperty(LevelSchema.k_Id);
            GUILayout.Label("Id", GUILayout.Width(k_IdLabelWidth));
            EditorGUI.BeginChangeCheck();
            string typedId = EditorGUILayout.DelayedTextField(id.stringValue, GUILayout.Width(k_IdFieldWidth));
            if (EditorGUI.EndChangeCheck())
            {
                m_Commands.SetLevelId(typedId);
            }
        }

        private void DrawExtraTubeCapacity()
        {
            GUILayout.Label(new GUIContent("Extra tube capacity", "Size of the reserve tube the Extra tube booster adds. Each tube has its own capacity."), GUILayout.Width(k_CapacityLabelWidth));
            int capacity = m_State.ExtraTubeCapacity;
            int picked = EditorGUILayout.IntSlider(capacity, LevelValidator.k_MinTargetCapacity, LevelValidator.k_MaxTargetCapacity, GUILayout.Width(k_CapacitySliderWidth));
            if (picked != capacity)
            {
                m_Commands.SetExtraTubeCapacity(picked);
            }
        }

        private void DrawDifficulty()
        {
            GUILayout.Label(new GUIContent("Difficulty", "Normal, Hard or SuperHard. Drives the HUD badge look; no gameplay effect."), GUILayout.Width(k_DifficultyLabelWidth));
            var current = (LevelDifficulty)m_State.LevelSO.FindProperty(LevelSchema.k_Difficulty).enumValueIndex;
            var picked = (LevelDifficulty)EditorGUILayout.EnumPopup(current, GUILayout.Width(k_DifficultyFieldWidth));
            if (picked != current)
            {
                m_Commands.SetDifficulty(picked);
            }
        }

        private void DrawTubeButtons()
        {
            GUILayout.Label($"Tubes ({m_State.TubeCount})", GUILayout.Width(k_TubesLabelWidth));
            if (GUILayout.Button("➕ Tube", EditorStyles.miniButtonLeft, GUILayout.Width(k_AddTubeWidth)))
            {
                m_Commands.AddTube(TubeKind.Target);
            }

            if (GUILayout.Button("➕ Reserve", EditorStyles.miniButtonMid, GUILayout.Width(k_AddReserveWidth)))
            {
                m_Commands.AddTube(TubeKind.Reserve);
            }

            if (GUILayout.Button("➕ Giver", EditorStyles.miniButtonRight, GUILayout.Width(k_AddTubeWidth)))
            {
                m_Commands.AddTube(TubeKind.Giver);
            }
        }

        private void DrawShelfButton()
        {
            GUILayout.Label($"Shelves ({m_State.ShelfCount})", GUILayout.Width(k_ShelvesLabelWidth));
            using (new EditorGUI.DisabledScope(m_State.ShelfCount >= BoardLayout.k_MaxShelves))
            {
                if (GUILayout.Button("+ Shelf", EditorStyles.miniButton, GUILayout.Width(k_AddTubeWidth)))
                {
                    m_Commands.AddShelf(m_NewShelfPosition());
                    GUIUtility.ExitGUI();
                }
            }
        }
    }
}
