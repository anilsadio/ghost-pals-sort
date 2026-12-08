using GhostPalsSort.Logic.Model;
using UnityEditor;

namespace GhostPalsSort.Editor.LevelEditor
{
    // One Pal of a tube (a contents entry or a giver queue entry) with typed access to its serialized fields.
    public readonly struct SerializedEntry
    {
        private readonly SerializedProperty m_Property;

        public SerializedEntry(SerializedProperty property)
        {
            m_Property = property;
        }

        public PalColor Color
        {
            get => (PalColor)m_Property.FindPropertyRelative(LevelSchema.k_EntryColor).intValue;
            set => m_Property.FindPropertyRelative(LevelSchema.k_EntryColor).intValue = (int)value;
        }

        public bool IsMystery
        {
            get => m_Property.FindPropertyRelative(LevelSchema.k_EntryMystery).boolValue;
            set => m_Property.FindPropertyRelative(LevelSchema.k_EntryMystery).boolValue = value;
        }
    }
}
