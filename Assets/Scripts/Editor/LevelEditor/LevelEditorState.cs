using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Validation;
using GhostPalsSort.Presentation.Layout;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // What the editor window shares between its panels: the level being edited, the selection, the brush, the view
    // and the layout read from the config assets. Changes to the level go through LevelEditCommands.
    public sealed class LevelEditorState
    {
        public const float k_SnapStep = 0.25f;

        private const string k_LayoutPath = "Assets/Data/Config/BoardLayoutConfig.asset";
        private const string k_CatalogPath = "Assets/Data/Config/PalCatalog.asset";
        private const float k_DefaultPanY = 180f;
        private const float k_DefaultZoom = 60f;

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

        private PalCatalog m_Catalog;

        // The level as a SerializedObject, so every change can be undone.
        public SerializedObject LevelSO { get; set; }

        public int SelectedTube { get; private set; } = TubeIds.k_NoTube;
        public int SelectedSlot { get; private set; } = -1;
        public int SelectedShelf { get; private set; } = -1;
        public bool ExtraSpotSelected { get; private set; }

        public BrushTool Tool { get; set; } = BrushTool.Paint;
        public PalColor BrushColor { get; set; } = PalColor.Red;
        public bool SnapEnabled { get; set; } = true;
        public Vector2 Pan { get; set; } = new Vector2(0f, k_DefaultPanY);
        public float Zoom { get; set; } = k_DefaultZoom;

        // Bumped on every change; ContentVersion only when the change affects what the level plays like (not a move).
        public int Version { get; private set; }
        public int ContentVersion { get; private set; }

        public BoardLayoutConfig Layout { get; private set; }
        public float SlotHeight { get; private set; } = 0.55f;
        public float TubeWidth { get; private set; } = 0.9f;
        public float BaseHeight { get; private set; } = 0.2f;
        public float RimHeight { get; private set; } = 0.15f;
        public float ShelfWidthRatio => Layout != null ? Layout.ShelfWidthRatio : BoardLayoutConfig.k_DefaultShelfWidthRatio;

        public int TubeCount => LevelSO == null ? 0 : LevelSO.FindProperty(LevelSchema.k_Tubes).arraySize;
        public int ExtraTubeCapacity => LevelSO == null ? LevelValidator.k_MinTargetCapacity : LevelSO.FindProperty(LevelSchema.k_ExtraTubeCapacity).intValue;

        public int ShelfCount
        {
            get
            {
                SerializedProperty shelves = LevelSO?.FindProperty(LevelSchema.k_Shelves);
                return shelves == null ? 0 : shelves.arraySize;
            }
        }

        public bool HasSelectedShelf => SelectedShelf >= 0 && SelectedShelf < ShelfCount;
        public bool HasSelectedTube => SelectedTube >= 0 && SelectedTube < TubeCount;

        public SerializedProperty ExtraSpotProperty => LevelSO.FindProperty(LevelSchema.k_ExtraSpot);

        public LayoutMetrics LayoutMetrics => Layout != null
            ? Layout.ToMetrics()
            : BoardLayout.Metrics(TubeWidth, SlotHeight, BaseHeight, RimHeight);

        public SerializedTube GetTube(int index)
        {
            return new SerializedTube(LevelSO.FindProperty(LevelSchema.k_Tubes).GetArrayElementAtIndex(index));
        }

        public SerializedProperty GetShelf(int index)
        {
            return LevelSO.FindProperty(LevelSchema.k_Shelves).GetArrayElementAtIndex(index);
        }

        // The shelf's stretch factor; a missing entry in the parallel width list means the natural width.
        public float GetShelfWidth(int index)
        {
            SerializedProperty widths = LevelSO?.FindProperty(LevelSchema.k_ShelfWidths);
            if (widths == null || index < 0 || index >= widths.arraySize)
            {
                return BoardLayoutConfig.k_MinShelfWidth;
            }

            return BoardLayout.ClampShelfWidth(widths.GetArrayElementAtIndex(index).floatValue);
        }

        public Rect ShelfBounds(Vector2 position, float widthFactor = 1f)
        {
            return BoardLayout.ShelfBounds(position, LayoutMetrics, ShelfWidthRatio, widthFactor);
        }

        public Vector2 Snap(Vector2 position)
        {
            if (!SnapEnabled)
            {
                return position;
            }

            return new Vector2(Mathf.Round(position.x / k_SnapStep) * k_SnapStep, Mathf.Round(position.y / k_SnapStep) * k_SnapStep);
        }

        public void ReloadAssets()
        {
            Layout = AssetDatabase.LoadAssetAtPath<BoardLayoutConfig>(k_LayoutPath);
            m_Catalog = AssetDatabase.LoadAssetAtPath<PalCatalog>(k_CatalogPath);
            if (Layout != null)
            {
                SlotHeight = Layout.SlotHeight;
                TubeWidth = Layout.TubeWidth;
                BaseHeight = Layout.TubeBaseHeight;
                RimHeight = Layout.TubeRimHeight;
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

        // Pals of each color in the level: contents and giver queues.
        public void CountPals(LevelTally tally)
        {
            tally.Clear();
            for (int tubeIndex = 0; tubeIndex < TubeCount; tubeIndex++)
            {
                SerializedTube tube = GetTube(tubeIndex);
                CountEntries(tube.Contents, tally);
                CountEntries(tube.GiverQueue, tally);
            }
        }

        public void SelectTube(int tubeIndex, int slot)
        {
            SelectedTube = tubeIndex;
            SelectedSlot = tubeIndex >= 0 ? slot : -1;
            ExtraSpotSelected = false;
            SelectedShelf = -1;
        }

        public void SelectSlot(int slot)
        {
            SelectedSlot = slot;
        }

        public void SelectShelf(int shelfIndex)
        {
            ClearSelection();
            SelectedShelf = shelfIndex;
        }

        public void SelectExtraSpot()
        {
            ClearSelection();
            ExtraSpotSelected = true;
        }

        public void ClearSelection()
        {
            SelectedTube = TubeIds.k_NoTube;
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

            if (SelectedSlot >= GetTube(SelectedTube).EntryCount)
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

        private static void CountEntries(SerializedProperty entries, LevelTally tally)
        {
            for (int entryIndex = 0; entryIndex < entries.arraySize; entryIndex++)
            {
                tally.Add(new SerializedEntry(entries.GetArrayElementAtIndex(entryIndex)).Color);
            }
        }
    }
}
