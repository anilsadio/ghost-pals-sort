using System.Collections.Generic;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Layout;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // Every change the level editor makes to a level. Each command writes through the level's SerializedObject and
    // closes with one named Undo group, so one edit is one step in Edit > Undo.
    public sealed class LevelEditCommands
    {
        public const string k_MoveTubeName = "Move Tube";
        public const string k_MoveShelfName = "Move Shelf";
        public const string k_SetShelfWidthName = "Set Shelf Width";
        public const string k_MoveExtraSpotName = "Move Extra Tube Spot";

        private const float k_NewTubeGap = 0.3f;

        private readonly LevelEditorState m_State;

        public LevelEditCommands(LevelEditorState state)
        {
            m_State = state;
        }

        // The Pals move along: contents join the front of a giver's queue, and a queue fills the contents up to the
        // new capacity. Whatever does not fit stays in the queue, so no Pal is dropped.
        internal static void MoveEntriesForKindChange(SerializedTube tube, TubeKind previous, TubeKind kind, int capacity)
        {
            SerializedProperty contents = tube.Contents;
            SerializedProperty queue = tube.GiverQueue;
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

        // --- Pals ----------------------------------------------------------------------------------------------------

        public int AddEntry(int tubeIndex, PalColor color)
        {
            SerializedProperty entries = m_State.GetTube(tubeIndex).Entries;
            int index = entries.arraySize;
            entries.arraySize = index + 1;
            var entry = new SerializedEntry(entries.GetArrayElementAtIndex(index));
            entry.Color = color;
            entry.IsMystery = false;
            Commit("Add Ghost");
            return index;
        }

        public void RemoveEntry(int tubeIndex, int entryIndex)
        {
            SerializedProperty entries = m_State.GetTube(tubeIndex).Entries;
            if (entryIndex < 0 || entryIndex >= entries.arraySize)
            {
                return;
            }

            entries.DeleteArrayElementAtIndex(entryIndex);
            Commit("Remove Ghost");
        }

        public void SetEntryColor(int tubeIndex, int entryIndex, PalColor color)
        {
            m_State.GetTube(tubeIndex).EntryAt(entryIndex).Color = color;
            Commit("Recolor Ghost");
        }

        public void PaintEntry(int tubeIndex, int entryIndex, PalColor color)
        {
            SerializedEntry entry = m_State.GetTube(tubeIndex).EntryAt(entryIndex);
            if (entry.Color == color)
            {
                return;
            }

            entry.Color = color;
            Commit("Paint Ghost");
        }

        public void SetMystery(int tubeIndex, int entryIndex, bool mystery)
        {
            m_State.GetTube(tubeIndex).EntryAt(entryIndex).IsMystery = mystery;
            Commit("Toggle Mystery");
        }

        public void ClearEntries(int tubeIndex)
        {
            m_State.GetTube(tubeIndex).Entries.arraySize = 0;
            m_State.SelectSlot(-1);
            Commit("Empty Tube");
        }

        // --- Tubes ---------------------------------------------------------------------------------------------------

        public void AddTube(TubeKind kind)
        {
            SerializedProperty tubes = m_State.LevelSO.FindProperty(LevelSchema.k_Tubes);
            float x = 0f;
            for (int tubeIndex = 0; tubeIndex < tubes.arraySize; tubeIndex++)
            {
                float tubeX = new SerializedTube(tubes.GetArrayElementAtIndex(tubeIndex)).Position.x;
                x = tubeIndex == 0 ? tubeX : Mathf.Max(x, tubeX);
            }

            if (tubes.arraySize > 0)
            {
                x += m_State.TubeWidth + k_NewTubeGap;
            }

            int newIndex = tubes.arraySize;
            tubes.arraySize = newIndex + 1;
            int capacity = TubeCapacityRules.ForNewTube(kind, m_State.ExtraTubeCapacity);
            SerializedTube tube = m_State.GetTube(newIndex);
            tube.Kind = kind;
            tube.Capacity = capacity;
            tube.GiverVisibleSlots = capacity;
            tube.Position = m_State.Snap(new Vector2(x, 0f));
            tube.BoundColor = PalColor.None;
            tube.CoverColor = PalColor.None;
            tube.Contents.arraySize = 0;
            tube.GiverQueue.arraySize = 0;
            m_State.SelectTube(newIndex, -1);
            Commit("Add Tube");
        }

        public void DuplicateTube(int tubeIndex)
        {
            SerializedProperty tubes = m_State.LevelSO.FindProperty(LevelSchema.k_Tubes);
            tubes.InsertArrayElementAtIndex(tubeIndex);
            SerializedTube copy = m_State.GetTube(tubeIndex + 1);
            copy.Position = m_State.Snap(copy.Position + new Vector2(m_State.TubeWidth + k_NewTubeGap, 0f));
            m_State.SelectTube(tubeIndex + 1, -1);
            Commit("Duplicate Tube");
        }

        public void DeleteTube(int tubeIndex)
        {
            SerializedProperty tubes = m_State.LevelSO.FindProperty(LevelSchema.k_Tubes);
            tubes.DeleteArrayElementAtIndex(tubeIndex);
            m_State.SelectTube(Mathf.Min(tubeIndex, tubes.arraySize - 1), -1);
            Commit("Delete Tube");
        }

        public void SetKind(int tubeIndex, TubeKind kind)
        {
            SerializedTube tube = m_State.GetTube(tubeIndex);
            TubeKind previous = tube.Kind;
            if (kind == previous)
            {
                return;
            }

            int capacity = TubeCapacityRules.ForKindChange(previous, kind, tube.Capacity, m_State.ExtraTubeCapacity, tube.GiverQueue.arraySize);
            MoveEntriesForKindChange(tube, previous, kind, capacity);
            tube.Kind = kind;
            ApplyCapacity(tube, capacity);
            m_State.SelectSlot(-1);
            Commit("Change Tube Kind");
        }

        public void SetCapacity(int tubeIndex, int capacity)
        {
            ApplyCapacity(m_State.GetTube(tubeIndex), capacity);
            m_State.ClampSelection();
            Commit("Set Tube Capacity");
        }

        public void SetExtraTubeCapacity(int capacity)
        {
            m_State.LevelSO.FindProperty(LevelSchema.k_ExtraTubeCapacity).intValue = capacity;
            Commit("Set Extra Tube Capacity");
        }

        public void SetDifficulty(LevelDifficulty difficulty)
        {
            m_State.LevelSO.FindProperty(LevelSchema.k_Difficulty).enumValueIndex = (int)difficulty;
            Commit("Set Difficulty");
        }

        public void SetBoundColor(int tubeIndex, PalColor color)
        {
            m_State.GetTube(tubeIndex).BoundColor = color;
            Commit("Set Color Tube");
        }

        public void SetCoverColor(int tubeIndex, PalColor color)
        {
            m_State.GetTube(tubeIndex).CoverColor = color;
            Commit("Set Cover");
        }

        public void SetLevelId(string id)
        {
            m_State.LevelSO.FindProperty(LevelSchema.k_Id).stringValue = id;
            Commit("Rename Level", false);
        }

        // --- Positions -----------------------------------------------------------------------------------------------

        public void MoveTube(int tubeIndex, Vector2 position)
        {
            SetPosition(m_State.GetTube(tubeIndex).PositionProperty, position, k_MoveTubeName);
        }

        public void MoveShelf(int shelfIndex, Vector2 position)
        {
            SetPosition(m_State.GetShelf(shelfIndex), position, k_MoveShelfName);
        }

        public void MoveExtraSpot(Vector2 position)
        {
            SetPosition(m_State.ExtraSpotProperty, position, k_MoveExtraSpotName);
        }

        public void AddShelf(Vector2 position)
        {
            SerializedProperty shelves = m_State.LevelSO.FindProperty(LevelSchema.k_Shelves);
            int newIndex = shelves.arraySize;
            if (newIndex >= BoardLayout.k_MaxShelves)
            {
                return;
            }

            shelves.arraySize = newIndex + 1;
            shelves.GetArrayElementAtIndex(newIndex).vector2Value = m_State.Snap(position);
            SerializedProperty widths = FullShelfWidths(shelves.arraySize);
            widths.GetArrayElementAtIndex(newIndex).floatValue = BoardLayoutConfig.k_MinShelfWidth;
            m_State.SelectShelf(newIndex);
            Commit("Add Shelf");
        }

        // Stretches a shelf (1 = natural width, clamped to 1-4).
        public void SetShelfWidth(int shelfIndex, float widthFactor)
        {
            SerializedProperty shelves = m_State.LevelSO.FindProperty(LevelSchema.k_Shelves);
            if (shelfIndex < 0 || shelfIndex >= shelves.arraySize)
            {
                return;
            }

            float clamped = BoardLayout.ClampShelfWidth(widthFactor);
            if (Mathf.Approximately(m_State.GetShelfWidth(shelfIndex), clamped))
            {
                return;
            }

            SerializedProperty widths = FullShelfWidths(shelves.arraySize);
            widths.GetArrayElementAtIndex(shelfIndex).floatValue = clamped;
            Commit(k_SetShelfWidthName, false);
        }

        // The width list padded with natural widths to one entry per shelf (assets that predate it have none).
        private SerializedProperty FullShelfWidths(int shelfCount)
        {
            SerializedProperty widths = m_State.LevelSO.FindProperty(LevelSchema.k_ShelfWidths);
            while (widths.arraySize < shelfCount)
            {
                widths.arraySize++;
                widths.GetArrayElementAtIndex(widths.arraySize - 1).floatValue = BoardLayoutConfig.k_MinShelfWidth;
            }

            return widths;
        }

        public void RemoveShelf(int shelfIndex)
        {
            SerializedProperty shelves = m_State.LevelSO.FindProperty(LevelSchema.k_Shelves);
            if (shelfIndex < 0 || shelfIndex >= shelves.arraySize)
            {
                return;
            }

            SerializedProperty widths = FullShelfWidths(shelves.arraySize);
            shelves.DeleteArrayElementAtIndex(shelfIndex);
            widths.DeleteArrayElementAtIndex(shelfIndex);
            m_State.ClearSelection();
            Commit("Remove Shelf");
        }

        // A drag writes the position on every mouse move; wrapping it makes the whole drag one undo step.
        public int BeginDragGroup()
        {
            Undo.IncrementCurrentGroup();
            return Undo.GetCurrentGroup();
        }

        public void EndDragGroup(int group, string name)
        {
            Undo.CollapseUndoOperations(group);
            Undo.SetCurrentGroupName(name);
        }

        // --- Internals -----------------------------------------------------------------------------------------------

        private void SetPosition(SerializedProperty property, Vector2 position, string undoName)
        {
            if (property.vector2Value == position)
            {
                return;
            }

            property.vector2Value = position;
            Commit(undoName, false);
        }

        private void Commit(string undoName, bool affectsContent = true)
        {
            m_State.LevelSO.ApplyModifiedProperties();
            Undo.SetCurrentGroupName(undoName);
            m_State.MarkModified(affectsContent);
        }

        private static void ApplyCapacity(SerializedTube tube, int capacity)
        {
            TubeKind kind = tube.Kind;
            capacity = TubeCapacityRules.Clamp(kind, capacity);
            tube.Capacity = capacity;
            if (kind == TubeKind.Giver)
            {
                // A giver shows exactly as many slots as it holds (validator rule).
                tube.GiverVisibleSlots = capacity;
                return;
            }

            SerializedProperty contents = tube.Contents;
            contents.arraySize = Mathf.Min(contents.arraySize, capacity);
        }

        private static void ReadEntries(SerializedProperty entries, List<EntryData> into)
        {
            for (int entryIndex = 0; entryIndex < entries.arraySize; entryIndex++)
            {
                var entry = new SerializedEntry(entries.GetArrayElementAtIndex(entryIndex));
                into.Add(new EntryData(entry.Color, entry.IsMystery));
            }
        }

        private static void WriteEntries(SerializedProperty entries, List<EntryData> source, int start)
        {
            entries.arraySize = source.Count - start;
            for (int entryIndex = 0; entryIndex < entries.arraySize; entryIndex++)
            {
                var entry = new SerializedEntry(entries.GetArrayElementAtIndex(entryIndex));
                entry.Color = source[start + entryIndex].Color;
                entry.IsMystery = source[start + entryIndex].Mystery;
            }
        }

        private readonly struct EntryData
        {
            public readonly PalColor Color;
            public readonly bool Mystery;

            public EntryData(PalColor color, bool mystery)
            {
                Color = color;
                Mystery = mystery;
            }
        }
    }
}
