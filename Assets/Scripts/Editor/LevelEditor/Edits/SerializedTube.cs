using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // A tube of the level being edited: typed access to the serialized TubeDefinition fields.
    public readonly struct SerializedTube
    {
        private readonly SerializedProperty m_Property;

        public SerializedTube(SerializedProperty property)
        {
            m_Property = property;
        }

        public TubeKind Kind
        {
            get => (TubeKind)m_Property.FindPropertyRelative(LevelSchema.k_Kind).intValue;
            set => m_Property.FindPropertyRelative(LevelSchema.k_Kind).intValue = (int)value;
        }

        public int Capacity
        {
            get => Mathf.Max(1, m_Property.FindPropertyRelative(LevelSchema.k_Capacity).intValue);
            set => m_Property.FindPropertyRelative(LevelSchema.k_Capacity).intValue = value;
        }

        public Vector2 Position
        {
            get => PositionProperty.vector2Value;
            set => PositionProperty.vector2Value = value;
        }

        public SerializedProperty PositionProperty => m_Property.FindPropertyRelative(LevelSchema.k_Position);

        public PalColor BoundColor
        {
            get => (PalColor)m_Property.FindPropertyRelative(LevelSchema.k_BoundColor).intValue;
            set => m_Property.FindPropertyRelative(LevelSchema.k_BoundColor).intValue = (int)value;
        }

        public PalColor CoverColor
        {
            get => (PalColor)m_Property.FindPropertyRelative(LevelSchema.k_CoverColor).intValue;
            set => m_Property.FindPropertyRelative(LevelSchema.k_CoverColor).intValue = (int)value;
        }

        public int GiverVisibleSlots
        {
            set => m_Property.FindPropertyRelative(LevelSchema.k_GiverVisibleSlots).intValue = value;
        }

        public SerializedProperty Contents => m_Property.FindPropertyRelative(LevelSchema.k_Contents);

        public SerializedProperty GiverQueue => m_Property.FindPropertyRelative(LevelSchema.k_GiverQueue);

        // The Pals the tube holds: its contents (bottom to top) or, for a giver, its queue (first entry comes out first).
        public SerializedProperty Entries => Kind == TubeKind.Giver ? GiverQueue : Contents;

        public int EntryCount => Entries.arraySize;

        // How many entries the board shows in the tube's slots.
        public int ShownCount => Mathf.Min(Capacity, EntryCount);

        // A giver queue may grow without limit; the other tubes stop at their capacity.
        public bool CanAdd => Kind == TubeKind.Giver || EntryCount < Capacity;

        public SerializedEntry EntryAt(int index)
        {
            return new SerializedEntry(Entries.GetArrayElementAtIndex(index));
        }
    }
}
