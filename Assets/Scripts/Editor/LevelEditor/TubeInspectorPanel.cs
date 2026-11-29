using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    public sealed class TubeInspectorPanel
    {
        private const string k_Kind = "m_Kind";
        private const string k_Capacity = "m_Capacity";
        private const string k_Position = "m_Position";
        private const string k_BoundColor = "m_BoundColor";
        private const string k_CoverColor = "m_CoverColor";
        private const string k_Contents = "m_Contents";
        private const string k_GiverVisibleSlots = "m_GiverVisibleSlots";
        private const string k_GiverQueue = "m_GiverQueue";
        private const string k_EntryColor = "m_Color";
        private const string k_EntryMystery = "m_IsMystery";
        private const float k_NewTubeGap = 0.3f;
        private const float k_SwatchSize = 26f;

        private static readonly string[] s_ColorNames =
        {
            "None", "Red", "Orange", "Yellow", "Green", "Teal", "Blue", "Purple", "Pink", "White", "Black"
        };

        private static readonly string[] s_PalOnlyNames =
        {
            "Red", "Orange", "Yellow", "Green", "Teal", "Blue", "Purple", "Pink", "White", "Black"
        };

        private readonly LevelEditorState m_State;
        private Vector2 m_Scroll;

        public TubeInspectorPanel(LevelEditorState state)
        {
            m_State = state;
        }

        public static int MinCapacity(TubeKind kind)
        {
            return kind == TubeKind.Target ? LevelEditorState.k_MinTargetCapacity : 1;
        }

        public static int MaxCapacity(TubeKind kind)
        {
            return kind switch
            {
                TubeKind.Target => LevelEditorState.k_MaxTargetCapacity,
                TubeKind.Reserve => LevelEditorState.k_MaxReserveCapacity,
                _ => LevelEditorState.k_MaxGiverCapacity
            };
        }

        public static void PaintSlot(LevelEditorState state, int tubeIndex, int slot, PalColor color, bool mystery)
        {
            SerializedProperty tube = state.GetTube(tubeIndex);
            SerializedProperty contents = tube.FindPropertyRelative(k_Contents);
            if (color == PalColor.None)
            {
                contents.arraySize = Mathf.Min(contents.arraySize, slot);
            }
            else
            {
                int oldSize = contents.arraySize;
                contents.arraySize = Mathf.Max(oldSize, slot + 1);
                for (int entryIndex = oldSize; entryIndex <= slot; entryIndex++)
                {
                    SetEntry(contents.GetArrayElementAtIndex(entryIndex), color, mystery);
                }

                SetEntry(contents.GetArrayElementAtIndex(slot), color, mystery);
            }

            Commit(state);
        }

        public static void AddTube(LevelEditorState state)
        {
            SerializedProperty tubes = state.LevelSO.FindProperty(LevelEditorState.k_TubesPath);
            float x = 0f;
            for (int tubeIndex = 0; tubeIndex < tubes.arraySize; tubeIndex++)
            {
                float tubeX = tubes.GetArrayElementAtIndex(tubeIndex).FindPropertyRelative(k_Position).vector2Value.x;
                x = tubeIndex == 0 ? tubeX : Mathf.Max(x, tubeX);
            }

            if (tubes.arraySize > 0)
            {
                x += state.TubeWidth + k_NewTubeGap;
            }

            int newIndex = tubes.arraySize;
            tubes.arraySize = newIndex + 1;
            SerializedProperty tube = tubes.GetArrayElementAtIndex(newIndex);
            tube.FindPropertyRelative(k_Kind).intValue = (int)TubeKind.Target;
            tube.FindPropertyRelative(k_Capacity).intValue = Mathf.Clamp(state.TargetCapacity, LevelEditorState.k_MinTargetCapacity, LevelEditorState.k_MaxTargetCapacity);
            tube.FindPropertyRelative(k_Position).vector2Value = SnapIfNeeded(state, new Vector2(x, 0f));
            tube.FindPropertyRelative(k_BoundColor).intValue = (int)PalColor.None;
            tube.FindPropertyRelative(k_CoverColor).intValue = (int)PalColor.None;
            tube.FindPropertyRelative(k_Contents).arraySize = 0;
            tube.FindPropertyRelative(k_GiverVisibleSlots).intValue = 1;
            tube.FindPropertyRelative(k_GiverQueue).arraySize = 0;
            state.SelectedTube = newIndex;
            state.ExtraSpotSelected = false;
            Commit(state);
        }

        public static void DuplicateTube(LevelEditorState state, int tubeIndex)
        {
            SerializedProperty tubes = state.LevelSO.FindProperty(LevelEditorState.k_TubesPath);
            tubes.InsertArrayElementAtIndex(tubeIndex);
            SerializedProperty copy = tubes.GetArrayElementAtIndex(tubeIndex + 1);
            SerializedProperty position = copy.FindPropertyRelative(k_Position);
            position.vector2Value = SnapIfNeeded(state, position.vector2Value + new Vector2(state.TubeWidth + k_NewTubeGap, 0f));
            state.SelectedTube = tubeIndex + 1;
            Commit(state);
        }

        public static void DeleteTube(LevelEditorState state, int tubeIndex)
        {
            SerializedProperty tubes = state.LevelSO.FindProperty(LevelEditorState.k_TubesPath);
            tubes.DeleteArrayElementAtIndex(tubeIndex);
            state.SelectedTube = Mathf.Min(tubeIndex, tubes.arraySize - 1);
            Commit(state);
        }

        public static Vector2 SnapIfNeeded(LevelEditorState state, Vector2 position)
        {
            if (!state.SnapEnabled)
            {
                return position;
            }

            float step = LevelEditorState.k_SnapStep;
            return new Vector2(Mathf.Round(position.x / step) * step, Mathf.Round(position.y / step) * step);
        }

        public void Draw(float width)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(width));
            m_Scroll = EditorGUILayout.BeginScrollView(m_Scroll);
            DrawLevelSettings();
            EditorGUILayout.Space();
            DrawBrush();
            EditorGUILayout.Space();
            DrawTubeButtons();
            DrawSelectedTube();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private static void Commit(LevelEditorState state, bool affectsContent = true)
        {
            state.LevelSO.ApplyModifiedProperties();
            state.MarkModified(affectsContent);
        }

        private static void SetEntry(SerializedProperty entry, PalColor color, bool mystery)
        {
            entry.FindPropertyRelative(k_EntryColor).intValue = (int)color;
            entry.FindPropertyRelative(k_EntryMystery).boolValue = mystery;
        }

        private void DrawLevelSettings()
        {
            EditorGUILayout.LabelField("Level", EditorStyles.boldLabel);
            SerializedObject so = m_State.LevelSO;
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(so.FindProperty(LevelEditorState.k_IdPath), new GUIContent("Id"));
            SerializedProperty target = so.FindProperty(LevelEditorState.k_TargetCapacityPath);
            target.intValue = EditorGUILayout.IntSlider("Target Capacity", target.intValue, LevelEditorState.k_MinTargetCapacity, LevelEditorState.k_MaxTargetCapacity);
            if (EditorGUI.EndChangeCheck())
            {
                Commit(m_State);
            }

            SerializedProperty extra = so.FindProperty(LevelEditorState.k_ExtraSpotPath);
            EditorGUI.BeginChangeCheck();
            extra.vector2Value = EditorGUILayout.Vector2Field("Extra Tube Spot", extra.vector2Value);
            if (EditorGUI.EndChangeCheck())
            {
                Commit(m_State, false);
            }
        }

        private void DrawBrush()
        {
            EditorGUILayout.LabelField("Brush", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            for (int colorValue = 1; colorValue <= s_PalOnlyNames.Length; colorValue++)
            {
                var color = (PalColor)colorValue;
                bool selected = !m_State.BrushErase && m_State.BrushColor == color;
                if (DrawSwatch(m_State.GetTint(color), selected, s_ColorNames[colorValue]))
                {
                    m_State.BrushColor = color;
                    m_State.BrushErase = false;
                }
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(m_State.BrushErase ? "Eraser" : m_State.BrushColor.ToString(), EditorStyles.miniLabel);

            m_State.BrushErase = EditorGUILayout.ToggleLeft(new GUIContent("Eraser", "Painting clears the slot and every slot above it."), m_State.BrushErase);
            using (new EditorGUI.DisabledScope(m_State.BrushErase))
            {
                m_State.BrushMystery = EditorGUILayout.ToggleLeft(new GUIContent("Mystery", "Painted Pals start hidden (?) until they reach the top."), m_State.BrushMystery);
            }

            EditorGUILayout.HelpBox("Click a slot of the selected tube to paint it. Painting slot k fills up to k; the eraser clears k and above.", MessageType.None);
        }

        private static bool DrawSwatch(Color color, bool selected, string tooltip)
        {
            Rect rect = GUILayoutUtility.GetRect(k_SwatchSize, k_SwatchSize, GUILayout.Width(k_SwatchSize), GUILayout.Height(k_SwatchSize));
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(rect, selected ? Color.white : new Color(0.1f, 0.1f, 0.1f));
                EditorGUI.DrawRect(new RectOffset(2, 2, 2, 2).Remove(rect), color);
            }

            return GUI.Button(rect, new GUIContent(string.Empty, tooltip), GUIStyle.none);
        }

        private void DrawTubeButtons()
        {
            EditorGUILayout.LabelField($"Tubes ({m_State.TubeCount})", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add"))
            {
                AddTube(m_State);
            }

            bool hasSelection = m_State.SelectedTube >= 0 && m_State.SelectedTube < m_State.TubeCount;
            using (new EditorGUI.DisabledScope(!hasSelection))
            {
                if (GUILayout.Button("Duplicate"))
                {
                    DuplicateTube(m_State, m_State.SelectedTube);
                }

                if (GUILayout.Button("Delete"))
                {
                    DeleteTube(m_State, m_State.SelectedTube);
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawSelectedTube()
        {
            if (m_State.SelectedTube < 0 || m_State.SelectedTube >= m_State.TubeCount)
            {
                EditorGUILayout.HelpBox("Select a tube on the canvas.", MessageType.None);
                return;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Tube {m_State.SelectedTube}", EditorStyles.boldLabel);
            SerializedProperty tube = m_State.GetTube(m_State.SelectedTube);
            SerializedProperty position = tube.FindPropertyRelative(k_Position);
            EditorGUI.BeginChangeCheck();
            position.vector2Value = EditorGUILayout.Vector2Field("Position", position.vector2Value);
            if (EditorGUI.EndChangeCheck())
            {
                Commit(m_State, false);
            }

            EditorGUI.BeginChangeCheck();
            DrawTubeFields(tube);
            if (EditorGUI.EndChangeCheck())
            {
                Commit(m_State);
            }
        }

        private void DrawTubeFields(SerializedProperty tube)
        {
            SerializedProperty kindProperty = tube.FindPropertyRelative(k_Kind);
            var previousKind = (TubeKind)kindProperty.intValue;
            var kind = (TubeKind)EditorGUILayout.EnumPopup("Kind", previousKind);
            kindProperty.intValue = (int)kind;
            if (kind != previousKind)
            {
                ResetKindData(tube, kind, previousKind);
            }

            SerializedProperty capacity = tube.FindPropertyRelative(k_Capacity);
            int min = MinCapacity(kind);
            int max = MaxCapacity(kind);
            capacity.intValue = EditorGUILayout.IntSlider("Capacity", Mathf.Clamp(capacity.intValue, min, max), min, max);

            SerializedProperty contents = tube.FindPropertyRelative(k_Contents);
            contents.arraySize = Mathf.Min(contents.arraySize, capacity.intValue);
            DrawColorPopup("Bound Color (Color tube)", tube.FindPropertyRelative(k_BoundColor));
            DrawColorPopup("Cover Color (Covered)", tube.FindPropertyRelative(k_CoverColor));

            if (kind == TubeKind.Giver)
            {
                DrawGiver(tube, capacity.intValue);
                return;
            }

            if (GUILayout.Button("Clear Contents"))
            {
                contents.arraySize = 0;
            }

            EditorGUILayout.LabelField($"Contents: {contents.arraySize}/{capacity.intValue} (bottom to top)", EditorStyles.miniLabel);
        }

        private static void ResetKindData(SerializedProperty tube, TubeKind kind, TubeKind previousKind)
        {
            if (kind == TubeKind.Giver)
            {
                tube.FindPropertyRelative(k_Contents).arraySize = 0;
            }
            else if (previousKind == TubeKind.Giver)
            {
                tube.FindPropertyRelative(k_GiverQueue).arraySize = 0;
            }
        }

        private void DrawGiver(SerializedProperty tube, int capacity)
        {
            SerializedProperty visible = tube.FindPropertyRelative(k_GiverVisibleSlots);
            int maxVisible = Mathf.Min(LevelEditorState.k_MaxGiverVisibleSlots, capacity);
            visible.intValue = EditorGUILayout.IntSlider("Visible Slots", Mathf.Clamp(visible.intValue, 1, maxVisible), 1, maxVisible);

            SerializedProperty queue = tube.FindPropertyRelative(k_GiverQueue);
            EditorGUILayout.LabelField($"Queue ({queue.arraySize}), first entry comes out first", EditorStyles.boldLabel);
            for (int entryIndex = 0; entryIndex < queue.arraySize; entryIndex++)
            {
                if (DrawQueueRow(queue, entryIndex))
                {
                    break;
                }
            }

            if (GUILayout.Button("Add Queue Entry"))
            {
                int newIndex = queue.arraySize;
                queue.arraySize = newIndex + 1;
                SetEntry(queue.GetArrayElementAtIndex(newIndex), m_State.BrushColor, m_State.BrushMystery);
            }
        }

        private static bool DrawQueueRow(SerializedProperty queue, int entryIndex)
        {
            SerializedProperty entry = queue.GetArrayElementAtIndex(entryIndex);
            SerializedProperty color = entry.FindPropertyRelative(k_EntryColor);
            SerializedProperty mystery = entry.FindPropertyRelative(k_EntryMystery);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(entryIndex.ToString(), GUILayout.Width(20f));
            int popupIndex = Mathf.Clamp(color.intValue - 1, 0, s_PalOnlyNames.Length - 1);
            color.intValue = EditorGUILayout.Popup(popupIndex, s_PalOnlyNames, GUILayout.Width(80f)) + 1;
            mystery.boolValue = EditorGUILayout.ToggleLeft("?", mystery.boolValue, GUILayout.Width(30f));
            bool structural = false;
            using (new EditorGUI.DisabledScope(entryIndex == 0))
            {
                if (GUILayout.Button("Up", EditorStyles.miniButtonLeft, GUILayout.Width(32f)))
                {
                    queue.MoveArrayElement(entryIndex, entryIndex - 1);
                    structural = true;
                }
            }

            using (new EditorGUI.DisabledScope(entryIndex == queue.arraySize - 1))
            {
                if (GUILayout.Button("Dn", EditorStyles.miniButtonMid, GUILayout.Width(32f)) && !structural)
                {
                    queue.MoveArrayElement(entryIndex, entryIndex + 1);
                    structural = true;
                }
            }

            if (GUILayout.Button("X", EditorStyles.miniButtonRight, GUILayout.Width(24f)) && !structural)
            {
                queue.DeleteArrayElementAtIndex(entryIndex);
                structural = true;
            }

            EditorGUILayout.EndHorizontal();
            return structural;
        }

        private static void DrawColorPopup(string label, SerializedProperty property)
        {
            int index = Mathf.Clamp(property.intValue, 0, s_ColorNames.Length - 1);
            property.intValue = EditorGUILayout.Popup(label, index, s_ColorNames);
        }
    }
}
