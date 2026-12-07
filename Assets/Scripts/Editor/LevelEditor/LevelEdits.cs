using System.Collections.Generic;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Validation;
using GhostPalsSort.Presentation.Layout;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // Every change the level editor makes to a level goes through here, on the level's SerializedObject (so Undo works).
    public static class LevelEdits
    {
        public const string k_Kind = "m_Kind";
        public const string k_Capacity = "m_Capacity";
        public const string k_Position = "m_Position";
        public const string k_BoundColor = "m_BoundColor";
        public const string k_CoverColor = "m_CoverColor";
        public const string k_Contents = "m_Contents";
        public const string k_GiverVisibleSlots = "m_GiverVisibleSlots";
        public const string k_GiverQueue = "m_GiverQueue";
        public const string k_EntryColor = "m_Color";
        public const string k_EntryMystery = "m_IsMystery";

        private const float k_NewTubeGap = 0.3f;

        public static TubeKind Kind(SerializedProperty tube)
        {
            return (TubeKind)tube.FindPropertyRelative(k_Kind).intValue;
        }

        public static int Capacity(SerializedProperty tube)
        {
            return Mathf.Max(1, tube.FindPropertyRelative(k_Capacity).intValue);
        }

        public static Vector2 Position(SerializedProperty tube)
        {
            return tube.FindPropertyRelative(k_Position).vector2Value;
        }

        // The Pals a tube holds: its contents (bottom to top) or, for a giver, its queue (first entry comes out first).
        public static SerializedProperty Entries(SerializedProperty tube)
        {
            return tube.FindPropertyRelative(Kind(tube) == TubeKind.Giver ? k_GiverQueue : k_Contents);
        }

        // How many entries the board shows in the tube's slots.
        public static int ShownCount(SerializedProperty tube)
        {
            return Mathf.Min(Capacity(tube), Entries(tube).arraySize);
        }

        public static bool CanAdd(SerializedProperty tube)
        {
            return Kind(tube) == TubeKind.Giver || Entries(tube).arraySize < Capacity(tube);
        }

        public static PalColor EntryColor(SerializedProperty entry)
        {
            return (PalColor)entry.FindPropertyRelative(k_EntryColor).intValue;
        }

        public static bool EntryMystery(SerializedProperty entry)
        {
            return entry.FindPropertyRelative(k_EntryMystery).boolValue;
        }

        public static int MinCapacity(TubeKind kind)
        {
            return kind == TubeKind.Target ? LevelValidator.k_MinTargetCapacity : 1;
        }

        public static int MaxCapacity(TubeKind kind)
        {
            return kind switch
            {
                TubeKind.Target => LevelValidator.k_MaxTargetCapacity,
                TubeKind.Reserve => LevelValidator.k_MaxReserveCapacity,
                _ => 1
            };
        }

        // A click on a board slot with the current brush. Returns the entry to select afterwards, or -1.
        public static int ApplyBrushToSlot(LevelEditorState state, int tubeIndex, int slot)
        {
            SerializedProperty tube = state.GetTube(tubeIndex);
            int entryIndex = slot < ShownCount(tube) ? slot : Entries(tube).arraySize;
            return ApplyBrushToEntry(state, tubeIndex, entryIndex);
        }

        // The current brush on one entry of a tube; an index past the last entry means "add on top".
        public static int ApplyBrushToEntry(LevelEditorState state, int tubeIndex, int entryIndex)
        {
            SerializedProperty tube = state.GetTube(tubeIndex);
            SerializedProperty entries = Entries(tube);
            bool exists = entryIndex >= 0 && entryIndex < entries.arraySize;
            switch (state.Tool)
            {
                case BrushTool.Paint when exists:
                    SerializedProperty entry = entries.GetArrayElementAtIndex(entryIndex);
                    if (EntryColor(entry) != state.BrushColor)
                    {
                        entry.FindPropertyRelative(k_EntryColor).intValue = (int)state.BrushColor;
                        Commit(state);
                    }

                    return entryIndex;
                case BrushTool.Paint when CanAdd(tube):
                    return AddEntry(state, tubeIndex, state.BrushColor);
                case BrushTool.Erase when exists:
                    RemoveEntry(state, tubeIndex, entryIndex);
                    return -1;
                case BrushTool.Select when exists:
                    return entryIndex;
                default:
                    return -1;
            }
        }

        public static int AddEntry(LevelEditorState state, int tubeIndex, PalColor color)
        {
            SerializedProperty entries = Entries(state.GetTube(tubeIndex));
            int index = entries.arraySize;
            entries.arraySize = index + 1;
            SerializedProperty entry = entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative(k_EntryColor).intValue = (int)color;
            entry.FindPropertyRelative(k_EntryMystery).boolValue = false;
            Commit(state);
            return index;
        }

        public static void RemoveEntry(LevelEditorState state, int tubeIndex, int entryIndex)
        {
            SerializedProperty entries = Entries(state.GetTube(tubeIndex));
            if (entryIndex < 0 || entryIndex >= entries.arraySize)
            {
                return;
            }

            entries.DeleteArrayElementAtIndex(entryIndex);
            Commit(state);
        }

        public static void SetMystery(LevelEditorState state, int tubeIndex, int entryIndex, bool mystery)
        {
            SerializedProperty entries = Entries(state.GetTube(tubeIndex));
            entries.GetArrayElementAtIndex(entryIndex).FindPropertyRelative(k_EntryMystery).boolValue = mystery;
            Commit(state);
        }

        public static void SetEntryColor(LevelEditorState state, int tubeIndex, int entryIndex, PalColor color)
        {
            Entries(state.GetTube(tubeIndex)).GetArrayElementAtIndex(entryIndex).FindPropertyRelative(k_EntryColor).intValue = (int)color;
            Commit(state);
        }

        public static void ClearEntries(LevelEditorState state, int tubeIndex)
        {
            Entries(state.GetTube(tubeIndex)).arraySize = 0;
            state.SelectedSlot = -1;
            Commit(state);
        }

        public static void AddTube(LevelEditorState state, TubeKind kind)
        {
            SerializedProperty tubes = state.LevelSO.FindProperty(LevelEditorState.k_TubesPath);
            float x = 0f;
            for (int tubeIndex = 0; tubeIndex < tubes.arraySize; tubeIndex++)
            {
                float tubeX = Position(tubes.GetArrayElementAtIndex(tubeIndex)).x;
                x = tubeIndex == 0 ? tubeX : Mathf.Max(x, tubeX);
            }

            if (tubes.arraySize > 0)
            {
                x += state.TubeWidth + k_NewTubeGap;
            }

            int newIndex = tubes.arraySize;
            tubes.arraySize = newIndex + 1;
            SerializedProperty tube = tubes.GetArrayElementAtIndex(newIndex);
            tube.FindPropertyRelative(k_Kind).intValue = (int)kind;
            tube.FindPropertyRelative(k_Capacity).intValue = DefaultCapacity(state, kind);
            tube.FindPropertyRelative(k_GiverVisibleSlots).intValue = DefaultCapacity(state, kind);
            tube.FindPropertyRelative(k_Position).vector2Value = SnapIfNeeded(state, new Vector2(x, 0f));
            tube.FindPropertyRelative(k_BoundColor).intValue = (int)PalColor.None;
            tube.FindPropertyRelative(k_CoverColor).intValue = (int)PalColor.None;
            tube.FindPropertyRelative(k_Contents).arraySize = 0;
            tube.FindPropertyRelative(k_GiverQueue).arraySize = 0;
            state.SelectTube(newIndex, -1);
            Commit(state);
        }

        public static void DuplicateTube(LevelEditorState state, int tubeIndex)
        {
            SerializedProperty tubes = state.LevelSO.FindProperty(LevelEditorState.k_TubesPath);
            tubes.InsertArrayElementAtIndex(tubeIndex);
            SerializedProperty position = tubes.GetArrayElementAtIndex(tubeIndex + 1).FindPropertyRelative(k_Position);
            position.vector2Value = SnapIfNeeded(state, position.vector2Value + new Vector2(state.TubeWidth + k_NewTubeGap, 0f));
            state.SelectTube(tubeIndex + 1, -1);
            Commit(state);
        }

        public static Vector2 ShelfPosition(SerializedProperty shelf)
        {
            return shelf.vector2Value;
        }

        public static void AddShelf(LevelEditorState state, Vector2 position)
        {
            SerializedProperty shelves = state.LevelSO.FindProperty(LevelEditorState.k_ShelvesPath);
            int newIndex = shelves.arraySize;
            if (newIndex >= BoardLayout.k_MaxShelves)
            {
                return;
            }

            shelves.arraySize = newIndex + 1;
            shelves.GetArrayElementAtIndex(newIndex).vector2Value = SnapIfNeeded(state, position);
            state.SelectShelf(newIndex);
            Commit(state);
        }

        public static void MoveShelf(LevelEditorState state, int shelfIndex, Vector2 position)
        {
            SetPosition(state, state.GetShelf(shelfIndex), position);
        }

        public static void RemoveShelf(LevelEditorState state, int shelfIndex)
        {
            SerializedProperty shelves = state.LevelSO.FindProperty(LevelEditorState.k_ShelvesPath);
            if (shelfIndex < 0 || shelfIndex >= shelves.arraySize)
            {
                return;
            }

            shelves.DeleteArrayElementAtIndex(shelfIndex);
            state.ClearSelection();
            Commit(state);
        }

        public static void DeleteTube(LevelEditorState state, int tubeIndex)
        {
            SerializedProperty tubes = state.LevelSO.FindProperty(LevelEditorState.k_TubesPath);
            tubes.DeleteArrayElementAtIndex(tubeIndex);
            state.SelectTube(Mathf.Min(tubeIndex, tubes.arraySize - 1), -1);
            Commit(state);
        }

        public static void SetKind(LevelEditorState state, int tubeIndex, TubeKind kind)
        {
            SerializedProperty tube = state.GetTube(tubeIndex);
            TubeKind previous = Kind(tube);
            if (kind == previous)
            {
                return;
            }

            int capacity = kind == TubeKind.Target ? state.TargetCapacity : Capacity(tube);
            if (previous == TubeKind.Giver && kind != TubeKind.Target)
            {
                capacity = Mathf.Max(capacity, tube.FindPropertyRelative(k_GiverQueue).arraySize);
            }

            capacity = Mathf.Clamp(capacity, MinCapacity(kind), MaxCapacity(kind));
            MoveEntriesForKindChange(tube, previous, kind, capacity);
            tube.FindPropertyRelative(k_Kind).intValue = (int)kind;
            ApplyCapacity(tube, capacity);
            state.SelectedSlot = -1;
            Commit(state);
        }

        // The Pals move along: contents join the front of a giver's queue, and a queue fills the contents up to the
        // new capacity. Whatever does not fit stays in the queue, so no Pal is dropped.
        public static void MoveEntriesForKindChange(SerializedProperty tube, TubeKind previous, TubeKind kind, int capacity)
        {
            SerializedProperty contents = tube.FindPropertyRelative(k_Contents);
            SerializedProperty queue = tube.FindPropertyRelative(k_GiverQueue);
            var contentsEntries = new List<EntryData>();
            var queueEntries = new List<EntryData>();
            ReadEntries(contents, contentsEntries);
            ReadEntries(queue, queueEntries);
            if (kind == TubeKind.Giver && previous != TubeKind.Giver)
            {
                contentsEntries.AddRange(queueEntries);
                WriteEntries(queue, contentsEntries, 0);
                contents.arraySize = 0;
            }
            else if (previous == TubeKind.Giver && kind != TubeKind.Giver)
            {
                int moved = Mathf.Min(queueEntries.Count, capacity);
                WriteEntries(contents, queueEntries.GetRange(0, moved), 0);
                WriteEntries(queue, queueEntries, moved);
            }
        }

        public static void SetCapacity(LevelEditorState state, int tubeIndex, int capacity)
        {
            ApplyCapacity(state.GetTube(tubeIndex), capacity);
            state.ClampSelection();
            Commit(state);
        }

        // Target tubes always use the level's target capacity, so changing it resizes them too.
        public static void SetTargetCapacity(LevelEditorState state, int capacity)
        {
            state.LevelSO.FindProperty(LevelEditorState.k_TargetCapacityPath).intValue = capacity;
            for (int tubeIndex = 0; tubeIndex < state.TubeCount; tubeIndex++)
            {
                SerializedProperty tube = state.GetTube(tubeIndex);
                if (Kind(tube) == TubeKind.Target)
                {
                    ApplyCapacity(tube, capacity);
                }
            }

            state.ClampSelection();
            Commit(state);
        }

        public static void SetColorField(LevelEditorState state, int tubeIndex, string field, PalColor color)
        {
            state.GetTube(tubeIndex).FindPropertyRelative(field).intValue = (int)color;
            Commit(state);
        }

        public static void SetPosition(LevelEditorState state, SerializedProperty property, Vector2 position)
        {
            if (property.vector2Value == position)
            {
                return;
            }

            property.vector2Value = position;
            Commit(state, false);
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

        // Pals of each color in the level (contents and giver queues; a mystery Pal counts as its true color).
        public static void Tally(LevelEditorState state, int[] counts)
        {
            System.Array.Clear(counts, 0, counts.Length);
            for (int tubeIndex = 0; tubeIndex < state.TubeCount; tubeIndex++)
            {
                SerializedProperty tube = state.GetTube(tubeIndex);
                CountEntries(tube.FindPropertyRelative(k_Contents), counts);
                CountEntries(tube.FindPropertyRelative(k_GiverQueue), counts);
            }
        }

        public static void Commit(LevelEditorState state, bool affectsContent = true)
        {
            state.LevelSO.ApplyModifiedProperties();
            state.MarkModified(affectsContent);
        }

        private static int DefaultCapacity(LevelEditorState state, TubeKind kind)
        {
            return kind == TubeKind.Target
                ? Mathf.Clamp(state.TargetCapacity, LevelValidator.k_MinTargetCapacity, LevelValidator.k_MaxTargetCapacity)
                : 1;
        }

        private static void ApplyCapacity(SerializedProperty tube, int capacity)
        {
            TubeKind kind = Kind(tube);
            capacity = Mathf.Clamp(capacity, MinCapacity(kind), MaxCapacity(kind));
            tube.FindPropertyRelative(k_Capacity).intValue = capacity;
            if (kind == TubeKind.Giver)
            {
                // A giver shows exactly as many slots as it holds (validator rule).
                tube.FindPropertyRelative(k_GiverVisibleSlots).intValue = capacity;
                return;
            }

            SerializedProperty contents = tube.FindPropertyRelative(k_Contents);
            contents.arraySize = Mathf.Min(contents.arraySize, capacity);
        }

        private static void ReadEntries(SerializedProperty entries, List<EntryData> into)
        {
            for (int entryIndex = 0; entryIndex < entries.arraySize; entryIndex++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(entryIndex);
                into.Add(new EntryData(entry.FindPropertyRelative(k_EntryColor).intValue, entry.FindPropertyRelative(k_EntryMystery).boolValue));
            }
        }

        private static void WriteEntries(SerializedProperty entries, List<EntryData> source, int start)
        {
            entries.arraySize = source.Count - start;
            for (int entryIndex = 0; entryIndex < entries.arraySize; entryIndex++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(entryIndex);
                entry.FindPropertyRelative(k_EntryColor).intValue = source[start + entryIndex].Color;
                entry.FindPropertyRelative(k_EntryMystery).boolValue = source[start + entryIndex].Mystery;
            }
        }

        private readonly struct EntryData
        {
            public readonly int Color;
            public readonly bool Mystery;

            public EntryData(int color, bool mystery)
            {
                Color = color;
                Mystery = mystery;
            }
        }

        private static void CountEntries(SerializedProperty entries, int[] counts)
        {
            for (int entryIndex = 0; entryIndex < entries.arraySize; entryIndex++)
            {
                int color = entries.GetArrayElementAtIndex(entryIndex).FindPropertyRelative(k_EntryColor).intValue;
                if (color > 0 && color < counts.Length)
                {
                    counts[color]++;
                }
            }
        }
    }
}
