using System;
using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The selected tube: kind, position, capacity, color tube and cover.
    public sealed class TubeInspector
    {
        private const float k_TitleWidth = 60f;
        private const float k_KindWidth = 86f;
        private const float k_SliderWidth = 220f;
        private const float k_DuplicateWidth = 84f;
        private const float k_ButtonWidth = 70f;
        private const float k_GapAfterKinds = 10f;

        private const string k_CapacityLabel = "Capacity";
        private const string k_GiverCapacityLabel = "Visible ghosts";
        private const string k_ColorTubeTooltip = "Only Pals of this color may enter; it locks when full.";
        private const string k_CoverTooltip = "A cloth hides the tube until a tube of this color locks.";

        private static readonly string[] s_KindLabels = { "🧪 Tube", "🅿️ Reserve", "🎁 Giver" };

        private readonly LevelEditorState m_State;
        private readonly LevelEditCommands m_Commands;
        private readonly Action<int, PalColor> m_SetBound;
        private readonly Action<int, PalColor> m_SetCover;
        private readonly GUIContent m_TitleContent = new();

        private int m_TitleIndex = -1;

        public TubeInspector(LevelEditorState state, LevelEditCommands commands)
        {
            m_State = state;
            m_Commands = commands;
            m_SetBound = commands.SetBoundColor;
            m_SetCover = commands.SetCoverColor;
        }

        public void Draw(int tubeIndex)
        {
            DrawHeader(tubeIndex);
            if (!m_State.HasSelectedTube)
            {
                return;
            }

            SerializedTube tube = m_State.GetTube(tubeIndex);
            DrawCapacity(tubeIndex, tube);

            DrawColorRow("Color tube", k_ColorTubeTooltip, tubeIndex, tube.BoundColor, m_SetBound);
            DrawColorRow("Covered", k_CoverTooltip, tubeIndex, tube.CoverColor, m_SetCover);
        }

        private void DrawHeader(int tubeIndex)
        {
            SerializedTube tube = m_State.GetTube(tubeIndex);
            if (m_TitleIndex != tubeIndex)
            {
                m_TitleIndex = tubeIndex;
                m_TitleContent.text = "Tube #" + tubeIndex;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(m_TitleContent, EditorStyles.miniBoldLabel, GUILayout.Width(k_TitleWidth));
                TubeKind kind = tube.Kind;
                for (int kindIndex = 0; kindIndex < s_KindLabels.Length; kindIndex++)
                {
                    bool on = (int)kind == kindIndex;
                    if (GUILayout.Toggle(on, s_KindLabels[kindIndex], EditorStyles.miniButton, GUILayout.Width(k_KindWidth)) && !on)
                    {
                        m_Commands.SetKind(tubeIndex, (TubeKind)kindIndex);
                        GUIUtility.ExitGUI();
                    }
                }

                GUILayout.Space(k_GapAfterKinds);
                EditorGUI.BeginChangeCheck();
                Vector2 typed = EditorGUILayout.Vector2Field(GUIContent.none, tube.Position, GUILayout.Width(LevelEditorStyles.k_VectorFieldWidth));
                if (EditorGUI.EndChangeCheck())
                {
                    m_Commands.MoveTube(tubeIndex, typed);
                }

                GUILayout.FlexibleSpace();
                if (GUILayout.Button("📄 Duplicate", EditorStyles.miniButtonLeft, GUILayout.Width(k_DuplicateWidth)))
                {
                    m_Commands.DuplicateTube(tubeIndex);
                    GUIUtility.ExitGUI();
                }

                if (GUILayout.Button("🧹 Empty", EditorStyles.miniButtonMid, GUILayout.Width(k_ButtonWidth)))
                {
                    m_Commands.ClearEntries(tubeIndex);
                    GUIUtility.ExitGUI();
                }

                if (GUILayout.Button("🗑️ Delete", EditorStyles.miniButtonRight, GUILayout.Width(k_ButtonWidth)))
                {
                    m_Commands.DeleteTube(tubeIndex);
                    GUIUtility.ExitGUI();
                }
            }
        }

        private void DrawCapacity(int tubeIndex, SerializedTube tube)
        {
            TubeKind kind = tube.Kind;
            int capacity = tube.Capacity;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(kind == TubeKind.Giver ? k_GiverCapacityLabel : k_CapacityLabel, GUILayout.Width(LevelEditorStyles.k_LabelWidth));
                if (kind == TubeKind.Target)
                {
                    GUILayout.Label(capacity + "  (the level's target capacity)", EditorStyles.miniLabel);
                    return;
                }

                int picked = EditorGUILayout.IntSlider(capacity, TubeCapacityRules.Min(kind), TubeCapacityRules.Max(kind), GUILayout.Width(k_SliderWidth));
                if (picked != capacity)
                {
                    m_Commands.SetCapacity(tubeIndex, picked);
                }

                GUILayout.FlexibleSpace();
            }
        }

        private void DrawColorRow(string label, string tooltip, int tubeIndex, PalColor current, Action<int, PalColor> apply)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent(label, tooltip), GUILayout.Width(LevelEditorStyles.k_LabelWidth));
                if (EditorDraw.ColorSwatch(Color.clear, current == PalColor.None, "none"))
                {
                    apply(tubeIndex, PalColor.None);
                }

                for (int colorIndex = 0; colorIndex < PalColors.Playable.Count; colorIndex++)
                {
                    PalColor color = PalColors.Playable[colorIndex];
                    if (EditorDraw.ColorSwatch(m_State.GetTint(color), current == color, color.ToString()))
                    {
                        apply(tubeIndex, color);
                    }
                }

                GUILayout.Label(tooltip, EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
            }
        }
    }
}
