namespace GhostPalsSort.Editor.LevelEditor
{
    // The serialized field names of LevelDefinition, TubeDefinition and its entries, in one place. The level editor
    // reads and writes levels through SerializedObject, so a renamed field must be changed here only.
    public static class LevelSchema
    {
        public const string k_Id = "m_Id";
        public const string k_ExtraTubeCapacity = "m_TargetCapacity";
        public const string k_Difficulty = "m_Difficulty";
        public const string k_Tubes = "m_Tubes";
        public const string k_ExtraSpot = "m_ExtraTubeSpot";
        public const string k_Shelves = "m_Shelves";
        public const string k_ShelfWidths = "m_ShelfWidths";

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
    }
}
