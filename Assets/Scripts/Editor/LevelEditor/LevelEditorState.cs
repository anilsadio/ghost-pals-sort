using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Layout;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    public sealed class LevelEditorState
    {
        public const string k_TubesPath = "m_Tubes";
        public const string k_ShelvesPath = "m_Shelves";
        public const string k_ShelfWidthsPath = "m_ShelfWidths";
        public const string k_TubeScalePath = "m_TubeScale";
        public const string k_ExtraSpotPath = "m_ExtraTubeSpot";
        public const string k_TargetCapacityPath = "m_TargetCapacity";
        public const string k_IdPath = "m_Id";
        public const float k_SnapStep = 0.25f;
        public const int k_MinTargetCapacity = 4;
        public const int k_MaxTargetCapacity = 10;
        public const int k_MaxReserveCapacity = 3;
        public const int k_MaxGiverCapacity = 4;

        private const string k_LayoutPath = "Assets/Data/Config/BoardLayoutConfig.asset";
        private const string k_CatalogPath = "Assets/Data/Config/PalCatalog.asset";

        private static readonly Color[] s_FallbackTints =
        {
            Color.clear,
            new Color(0.9f, 0.2f, 0.2f),
            new Color(1f, 0.55f, 0.1f),
            new Color(1f, 0.9f, 0.2f),
            new Color(0.3f, 0.8f, 0.3f),
            new Color(0.1f, 0.7f, 0.7f),
            new Color(0.2f, 0.4f, 0.95f),
            new Color(0.6f, 0.3f, 0.85f),
            new Color(1f, 0.5f, 0.75f),
            new Color(0.95f, 0.95f, 0.95f),
            new Color(0.15f, 0.15f, 0.15f)
        };

        private BoardLayoutConfig m_Layout;
        private PalCatalog m_Catalog;

        public SerializedObject LevelSO;
        public int SelectedTube = -1;
        public int SelectedSlot = -1;
        public int SelectedShelf = -1;
        public bool ExtraSpotSelected;
        public BrushTool Tool = BrushTool.Paint;
        public PalColor BrushColor = PalColor.Red;
        public bool SnapEnabled = true;
        public Vector2 Pan = new Vector2(0f, 180f);
        public float Zoom = 60f;
        public int Version;
        public int ContentVersion;

        public BoardLayoutConfig Layout => m_Layout;
        public float SlotHeight { get; private set; } = 0.55f;
        public float TubeWidth { get; private set; } = 0.612f;
        public float BaseHeight { get; private set; } = 0.2f;
        public float RimHeight { get; private set; } = 0.15f;
        public float ShelfWidthRatio { get; private set; } = BoardLayoutConfig.k_DefaultShelfWidthRatio;

        public int TubeCount => LevelSO == null ? 0 : LevelSO.FindProperty(k_TubesPath).arraySize;
        public int TargetCapacity => LevelSO == null ? k_MinTargetCapacity : LevelSO.FindProperty(k_TargetCapacityPath).intValue;
        public int ShelfCount
        {
            get
            {
                SerializedProperty shelves = LevelSO?.FindProperty(k_ShelvesPath);
                return shelves == null ? 0 : shelves.arraySize;
            }
        }

        public bool HasSelectedShelf => SelectedShelf >= 0 && SelectedShelf < ShelfCount;
        public bool HasSelectedTube => SelectedTube >= 0 && SelectedTube < TubeCount;

        public SerializedProperty GetTube(int index)
        {
            return LevelSO.FindProperty(k_TubesPath).GetArrayElementAtIndex(index);
        }

        public SerializedProperty GetShelf(int index)
        {
            return LevelSO.FindProperty(k_ShelvesPath).GetArrayElementAtIndex(index);
        }

        public LayoutMetrics LayoutMetrics => BoardLayout.Metrics(TubeWidth, SlotHeight, BaseHeight, RimHeight);

        // The open level's tube size as a fraction of the shared one (LevelDefinition.m_TubeScale).
        public float LevelTubeScale
        {
            get
            {
                SerializedProperty tubeScale = LevelSO?.FindProperty(k_TubeScalePath);
                return tubeScale != null && tubeScale.floatValue > 0f ? tubeScale.floatValue : 1f;
            }
        }

        // Shelves keep their usual screen size in a level with smaller tubes, so they are wider in board space.
        public float LevelShelfWidthRatio => ShelfWidthRatio / LevelTubeScale;

        public Rect ShelfBounds(Vector2 position, int shelfIndex = -1)
        {
            return BoardLayout.ShelfBounds(position, LayoutMetrics, LevelShelfWidthRatio, ShelfWidthScale(shelfIndex));
        }

        // LevelDefinition.m_ShelfWidths entry for a shelf (1 when missing or 0).
        public float ShelfWidthScale(int shelfIndex)
        {
            SerializedProperty widths = LevelSO?.FindProperty(k_ShelfWidthsPath);
            if (widths == null || shelfIndex < 0 || shelfIndex >= widths.arraySize)
            {
                return 1f;
            }

            float value = widths.GetArrayElementAtIndex(shelfIndex).floatValue;
            return value > 0f ? value : 1f;
        }

        public float TubeHeight(int capacity)
        {
            return BaseHeight + capacity * SlotHeight + RimHeight;
        }

        public void ReloadAssets()
        {
            m_Layout = AssetDatabase.LoadAssetAtPath<BoardLayoutConfig>(k_LayoutPath);
            m_Catalog = AssetDatabase.LoadAssetAtPath<PalCatalog>(k_CatalogPath);
            if (m_Layout != null)
            {
                SlotHeight = m_Layout.SlotHeight;
                TubeWidth = m_Layout.TubeWidth;
                BaseHeight = m_Layout.TubeBaseHeight;
                RimHeight = m_Layout.TubeRimHeight;
                ShelfWidthRatio = m_Layout.ShelfWidthRatio;
            }
        }

        public Color GetTint(PalColor color)
        {
            if (m_Catalog != null && m_Catalog.TryGet(color, out PalCatalog.ColorVisual visual))
            {
                return visual.DisplayTint;
            }

            int index = (int)color;
            return index >= 0 && index < s_FallbackTints.Length ? s_FallbackTints[index] : Color.magenta;
        }

        public void SelectTube(int tubeIndex, int slot)
        {
            SelectedTube = tubeIndex;
            SelectedSlot = tubeIndex >= 0 ? slot : -1;
            ExtraSpotSelected = false;
            SelectedShelf = -1;
        }

        public void SelectShelf(int shelfIndex)
        {
            ClearSelection();
            SelectedShelf = shelfIndex;
        }

        public void ClearSelection()
        {
            SelectedTube = -1;
            SelectedSlot = -1;
            ExtraSpotSelected = false;
            SelectedShelf = -1;
        }

        public void ClampSelection()
        {
            if (SelectedShelf >= ShelfCount)
            {
                SelectedShelf = ShelfCount - 1;
            }

            if (SelectedTube >= TubeCount)
            {
                SelectedTube = TubeCount - 1;
            }

            if (!HasSelectedTube)
            {
                SelectedSlot = -1;
                return;
            }

            int entries = LevelEdits.Entries(GetTube(SelectedTube)).arraySize;
            if (SelectedSlot >= entries)
            {
                SelectedSlot = -1;
            }
        }

        public void MarkModified(bool affectsContent = true)
        {
            Version++;
            if (affectsContent)
            {
                ContentVersion++;
            }

            if (LevelSO != null && LevelSO.targetObject != null)
            {
                EditorUtility.SetDirty(LevelSO.targetObject);
            }
        }
    }
}
