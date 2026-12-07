using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // What is selected on the board: a tube (kind, capacity, color tube, cover, giver queue) and the ghost inside it.
    public sealed class SelectionPanel
    {
        private const float k_Swatch = 20f;
        private const float k_QueueChip = 26f;
        private const int k_ColorCount = 10;

        private static readonly string[] s_KindLabels = { "🧪 Tube", "🅿️ Reserve", "🎁 Giver" };

        private readonly LevelEditorState m_State;

        public SelectionPanel(LevelEditorState state)
        {
            m_State = state;
        }

        // Either the selected ghost's states or the selected tube's states, never both.
        public void Draw()
        {
            GUILayout.Label("🧩 States", EditorStyles.boldLabel);
            if (m_State.ExtraSpotSelected)
            {
                DrawExtraSpot();
                return;
            }

            if (m_State.HasSelectedShelf)
            {
                DrawShelf();
                return;
            }

            if (!m_State.HasSelectedTube)
            {
                GUILayout.Label("👆 Click a ghost to edit the ghost, or click inside a tube next to the ghosts to edit the tube "
                    + "(the 👆 brush selects without painting).", EditorStyles.wordWrappedMiniLabel);
                return;
            }

            int tubeIndex = m_State.SelectedTube;
            SerializedProperty tube = m_State.GetTube(tubeIndex);
            if (m_State.SelectedSlot >= 0 && m_State.SelectedSlot < LevelEdits.Entries(tube).arraySize)
            {
                DrawGhost(tubeIndex, tube);
                return;
            }

            DrawTubeHeader(tubeIndex, tube);
            if (!m_State.HasSelectedTube)
            {
                return;
            }

            tube = m_State.GetTube(tubeIndex);
            DrawCapacity(tubeIndex, tube);
            DrawColorRow("Color tube", "Only Pals of this color may enter; it locks when full.", tubeIndex, LevelEdits.k_BoundColor, tube);
            DrawColorRow("Covered", "A cloth hides the tube until a tube of this color locks.", tubeIndex, LevelEdits.k_CoverColor, tube);
            if (LevelEdits.Kind(tube) == TubeKind.Giver)
            {
                DrawQueue(tubeIndex, tube);
            }
        }

        private void DrawExtraSpot()
        {
            GUILayout.Label("➕ Extra tube spot: where the booster tube appears. Drag the green diamond to move it.", EditorStyles.wordWrappedMiniLabel);
            SerializedProperty spot = m_State.LevelSO.FindProperty(LevelEditorState.k_ExtraSpotPath);
            EditorGUI.BeginChangeCheck();
            Vector2 value = EditorGUILayout.Vector2Field("Position", spot.vector2Value);
            if (EditorGUI.EndChangeCheck())
            {
                LevelEdits.SetPosition(m_State, spot, value);
            }
        }

        private void DrawShelf()
        {
            int shelfIndex = m_State.SelectedShelf;
            SerializedProperty shelf = m_State.GetShelf(shelfIndex);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Shelf #" + shelfIndex, EditorStyles.miniBoldLabel, GUILayout.Width(60f));
                EditorGUI.BeginChangeCheck();
                Vector2 typed = EditorGUILayout.Vector2Field(GUIContent.none, LevelEdits.ShelfPosition(shelf), GUILayout.Width(150f));
                if (EditorGUI.EndChangeCheck())
                {
                    LevelEdits.MoveShelf(m_State, shelfIndex, typed);
                }

                GUILayout.FlexibleSpace();
                if (GUILayout.Button("🗑️ Remove", EditorStyles.miniButton, GUILayout.Width(80f)))
                {
                    LevelEdits.RemoveShelf(m_State, shelfIndex);
                    GUIUtility.ExitGUI();
                }
            }

            GUILayout.Label("Decoration under the tubes: the top-center sits at this position. Drag it on the board to move.",
                EditorStyles.wordWrappedMiniLabel);
        }

        private void DrawTubeHeader(int tubeIndex, SerializedProperty tube)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Tube #" + tubeIndex, EditorStyles.miniBoldLabel, GUILayout.Width(60f));
                TubeKind kind = LevelEdits.Kind(tube);
                for (int kindIndex = 0; kindIndex < s_KindLabels.Length; kindIndex++)
                {
                    bool on = (int)kind == kindIndex;
                    if (GUILayout.Toggle(on, s_KindLabels[kindIndex], EditorStyles.miniButton, GUILayout.Width(86f)) && !on)
                    {
                        LevelEdits.SetKind(m_State, tubeIndex, (TubeKind)kindIndex);
                        GUIUtility.ExitGUI();
                    }
                }

                GUILayout.Space(10f);
                Vector2 position = LevelEdits.Position(tube);
                EditorGUI.BeginChangeCheck();
                Vector2 typed = EditorGUILayout.Vector2Field(GUIContent.none, position, GUILayout.Width(150f));
                if (EditorGUI.EndChangeCheck())
                {
                    LevelEdits.SetPosition(m_State, tube.FindPropertyRelative(LevelEdits.k_Position), typed);
                }

                GUILayout.FlexibleSpace();
                if (GUILayout.Button("📄 Duplicate", EditorStyles.miniButtonLeft, GUILayout.Width(84f)))
                {
                    LevelEdits.DuplicateTube(m_State, tubeIndex);
                    GUIUtility.ExitGUI();
                }

                if (GUILayout.Button("🧹 Empty", EditorStyles.miniButtonMid, GUILayout.Width(70f)))
                {
                    LevelEdits.ClearEntries(m_State, tubeIndex);
                    GUIUtility.ExitGUI();
                }

                if (GUILayout.Button("🗑️ Delete", EditorStyles.miniButtonRight, GUILayout.Width(70f)))
                {
                    LevelEdits.DeleteTube(m_State, tubeIndex);
                    GUIUtility.ExitGUI();
                }
            }
        }

        private void DrawCapacity(int tubeIndex, SerializedProperty tube)
        {
            TubeKind kind = LevelEdits.Kind(tube);
            int capacity = LevelEdits.Capacity(tube);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Capacity", GUILayout.Width(80f));
                if (kind == TubeKind.Target)
                {
                    GUILayout.Label(capacity + "  (the level's target capacity)", EditorStyles.miniLabel);
                    return;
                }

                int min = LevelEdits.MinCapacity(kind);
                int max = LevelEdits.MaxCapacity(kind);
                int picked = EditorGUILayout.IntSlider(capacity, min, max, GUILayout.Width(220f));
                if (picked != capacity)
                {
                    LevelEdits.SetCapacity(m_State, tubeIndex, picked);
                }

                if (kind == TubeKind.Giver)
                {
                    GUILayout.Label("slots shown at once", EditorStyles.miniLabel);
                }

                GUILayout.FlexibleSpace();
            }
        }

        private void DrawColorRow(string label, string tooltip, int tubeIndex, string field, SerializedProperty tube)
        {
            var current = (PalColor)tube.FindPropertyRelative(field).intValue;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent(label, tooltip), GUILayout.Width(80f));
                if (ColorSwatch(Color.clear, current == PalColor.None, "none"))
                {
                    LevelEdits.SetColorField(m_State, tubeIndex, field, PalColor.None);
                }

                for (int colorValue = 1; colorValue <= k_ColorCount; colorValue++)
                {
                    var color = (PalColor)colorValue;
                    if (ColorSwatch(m_State.GetTint(color), current == color, color.ToString()))
                    {
                        LevelEdits.SetColorField(m_State, tubeIndex, field, color);
                    }
                }

                GUILayout.Label(tooltip, EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
            }
        }

        private static bool ColorSwatch(Color color, bool selected, string tooltip)
        {
            Rect rect = GUILayoutUtility.GetRect(k_Swatch + 4f, k_Swatch, GUILayout.Width(k_Swatch + 4f), GUILayout.Height(k_Swatch));
            var chip = new Rect(rect.x + 2f, rect.y, k_Swatch, k_Swatch);
            if (Event.current.type == EventType.Repaint)
            {
                bool none = color.a <= 0f;
                GUI.DrawTexture(chip, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, none ? new Color(0.25f, 0.25f, 0.28f) : color, 0f, 4f);
                if (none)
                {
                    GUI.Label(chip, "∅", EditorStyles.centeredGreyMiniLabel);
                }

                if (selected)
                {
                    GUI.DrawTexture(new Rect(chip.x - 2f, chip.y - 2f, chip.width + 4f, chip.height + 4f), Texture2D.whiteTexture,
                        ScaleMode.StretchToFill, true, 0f, Color.white, 2f, 5f);
                }
            }

            GUI.Label(chip, new GUIContent(string.Empty, tooltip));
            Event current = Event.current;
            if (!selected && current.type == EventType.MouseDown && current.button == 0 && chip.Contains(current.mousePosition))
            {
                current.Use();
                return true;
            }

            return false;
        }

        // The whole giver queue, first out on the left. Click a ghost with the brush; right-click removes it; '+' adds.
        private void DrawQueue(int tubeIndex, SerializedProperty tube)
        {
            SerializedProperty queue = tube.FindPropertyRelative(LevelEdits.k_GiverQueue);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent("Queue (" + queue.arraySize + ")", "First ghost comes out first."), GUILayout.Width(80f));
                for (int entryIndex = 0; entryIndex < queue.arraySize; entryIndex++)
                {
                    Rect rect = GUILayoutUtility.GetRect(k_QueueChip, k_QueueChip, GUILayout.Width(k_QueueChip), GUILayout.Height(k_QueueChip));
                    SerializedProperty entry = queue.GetArrayElementAtIndex(entryIndex);
                    Color tint = m_State.GetTint(LevelEdits.EntryColor(entry));
                    if (LevelEdits.EntryMystery(entry))
                    {
                        GhostGlyph.DrawMystery(rect, tint);
                    }
                    else
                    {
                        GhostGlyph.Draw(rect, tint);
                    }

                    if (entryIndex == m_State.SelectedSlot && Event.current.type == EventType.Repaint)
                    {
                        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 0.84f, 0.2f), 2f, 6f);
                    }

                    if (HandleEntryClick(rect, tubeIndex, entryIndex))
                    {
                        GUIUtility.ExitGUI();
                    }
                }

                if (GUILayout.Button(new GUIContent("➕", "Add a " + m_State.BrushColor + " ghost at the end of the queue."), GUILayout.Width(k_QueueChip), GUILayout.Height(k_QueueChip)))
                {
                    m_State.SelectedSlot = LevelEdits.AddEntry(m_State, tubeIndex, m_State.BrushColor);
                    GUIUtility.ExitGUI();
                }

                GUILayout.FlexibleSpace();
            }
        }

        private bool HandleEntryClick(Rect rect, int tubeIndex, int entryIndex)
        {
            Event current = Event.current;
            if (current.type != EventType.MouseDown || !rect.Contains(current.mousePosition))
            {
                return false;
            }

            current.Use();
            if (current.button == 1)
            {
                LevelEdits.RemoveEntry(m_State, tubeIndex, entryIndex);
                m_State.SelectedSlot = -1;
                return true;
            }

            m_State.SelectedSlot = LevelEdits.ApplyBrushToEntry(m_State, tubeIndex, entryIndex);
            return true;
        }

        private void DrawGhost(int tubeIndex, SerializedProperty tube)
        {
            SerializedProperty entries = LevelEdits.Entries(tube);
            int slot = m_State.SelectedSlot;
            if (slot < 0 || slot >= entries.arraySize)
            {
                return;
            }

            SerializedProperty entry = entries.GetArrayElementAtIndex(slot);
            PalColor color = LevelEdits.EntryColor(entry);
            bool mystery = LevelEdits.EntryMystery(entry);
            bool giver = LevelEdits.Kind(tube) == TubeKind.Giver;
            string where = giver ? $"queue position {slot + 1} · giver #{tubeIndex}" : $"slot {slot + 1} from the bottom · tube #{tubeIndex}";
            using (new EditorGUILayout.HorizontalScope())
            {
                Rect icon = GUILayoutUtility.GetRect(22f, 22f, GUILayout.Width(22f), GUILayout.Height(22f));
                if (mystery)
                {
                    GhostGlyph.DrawMystery(icon, m_State.GetTint(color));
                }
                else
                {
                    GhostGlyph.Draw(icon, m_State.GetTint(color));
                }

                GUILayout.Label($"👻 {color} ghost · {where}", EditorStyles.miniBoldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("🧪 Select its tube", EditorStyles.miniButtonLeft, GUILayout.Width(120f)))
                {
                    m_State.SelectTube(tubeIndex, -1);
                    GUIUtility.ExitGUI();
                }

                if (GUILayout.Button("🗑️ Remove ghost", EditorStyles.miniButtonRight, GUILayout.Width(110f)))
                {
                    LevelEdits.RemoveEntry(m_State, tubeIndex, slot);
                    m_State.SelectTube(tubeIndex, -1);
                    GUIUtility.ExitGUI();
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Color", GUILayout.Width(80f));
                for (int colorValue = 1; colorValue <= k_ColorCount; colorValue++)
                {
                    var swatch = (PalColor)colorValue;
                    if (ColorSwatch(m_State.GetTint(swatch), swatch == color, swatch.ToString()))
                    {
                        entry.FindPropertyRelative(LevelEdits.k_EntryColor).intValue = colorValue;
                        LevelEdits.Commit(m_State);
                        GUIUtility.ExitGUI();
                    }
                }

                GUILayout.FlexibleSpace();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (EditorGUILayout.ToggleLeft("❓ Mystery", mystery, GUILayout.Width(110f)) != mystery)
                {
                    LevelEdits.SetMystery(m_State, tubeIndex, slot, !mystery);
                    GUIUtility.ExitGUI();
                }

                GUILayout.Label("❓ mystery: hidden (grey) until it reaches the top of its tube, then shows its color.", EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
            }
        }
    }
}
