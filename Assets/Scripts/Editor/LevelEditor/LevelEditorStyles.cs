using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The level editor's colors, sizes and cached GUIStyles. Panels and the canvas take their look from here.
    public static class LevelEditorStyles
    {
        // --- Sizes (points) ------------------------------------------------------------------------------------------
        public const float k_LabelWidth = 80f;
        public const float k_Swatch = 20f;
        public const float k_QueueChip = 26f;
        public const float k_GhostIcon = 22f;
        public const float k_BrushChip = 30f;
        public const float k_BrushCell = 46f;
        public const float k_ExtraMarkerRadius = 9f;
        public const float k_TubeLabelHeight = 16f;
        public const float k_VectorFieldWidth = 150f;
        public const float k_SelectionWidth = 3f;
        public const float k_TubeLabelPadding = 30f;
        public const float k_IndexLabelPadding = 10f;
        public const float k_BorderGrow = 4f;
        public const float k_HoverGrow = 3f;
        public const float k_MinEdgeWidth = 1.5f;
        public const float k_SwatchCorner = 4f;

        // --- Colors --------------------------------------------------------------------------------------------------
        public static readonly Color Background = new Color(0.13f, 0.13f, 0.16f);
        public static readonly Color Grid = new Color(1f, 1f, 1f, 0.035f);
        public static readonly Color Axis = new Color(1f, 1f, 1f, 0.12f);
        public static readonly Color FrameFill = new Color(0.27f, 0.25f, 0.45f);
        public static readonly Color FrameEdge = new Color(1f, 1f, 1f, 0.35f);
        public static readonly Color HudBand = new Color(0f, 0f, 0f, 0.22f);
        public static readonly Color ExtraFrame = new Color(0.3f, 0.95f, 0.6f, 0.6f);
        public static readonly Color Extra = new Color(0.3f, 0.95f, 0.6f);
        public static readonly Color TubeBase = new Color(0.1f, 0.1f, 0.14f, 0.9f);
        public static readonly Color EmptySlot = new Color(1f, 1f, 1f, 0.08f);
        public static readonly Color Selection = new Color(1f, 0.84f, 0.2f);
        public static readonly Color Hover = new Color(1f, 1f, 1f, 0.75f);
        public static readonly Color TubeHover = new Color(1f, 1f, 1f, 0.35f);
        public static readonly Color EraseHover = new Color(1f, 0.35f, 0.3f);
        public static readonly Color Cloth = new Color(0.92f, 0.9f, 0.84f, 0.55f);
        public static readonly Color ClothChipEdge = new Color(0f, 0f, 0f, 0.5f);
        public static readonly Color ShelfFallback = new Color(0.5f, 0.5f, 0.5f, 1f);
        public static readonly Color ArchFallback = new Color(0.72f, 0.52f, 0.92f, 0.32f);
        public static readonly Color SwatchNone = new Color(0.25f, 0.25f, 0.28f);
        public static readonly Color BrushChipBack = new Color(0.2f, 0.2f, 0.24f);
        public static readonly Color Warning = new Color(1f, 0.45f, 0.4f);

        private static readonly Color s_TargetGlass = new Color(0.62f, 0.72f, 0.95f, 0.28f);
        private static readonly Color s_ReserveGlass = new Color(0.45f, 0.85f, 0.85f, 0.28f);
        private static readonly Color s_GiverGlass = new Color(0.72f, 0.52f, 0.92f, 0.32f);
        private static readonly Color s_TargetEdge = new Color(0.75f, 0.82f, 1f, 0.85f);
        private static readonly Color s_ReserveEdge = new Color(0.5f, 0.95f, 0.95f, 0.9f);
        private static readonly Color s_GiverEdge = new Color(0.85f, 0.65f, 1f, 0.9f);
        private static readonly Color s_TubeLabelText = new Color(1f, 1f, 1f, 0.8f);
        private static readonly Color s_ClothLabelText = new Color(0.25f, 0.22f, 0.2f);

        private static GUIStyle s_TubeLabel;
        private static GUIStyle s_ClothLabel;
        private static GUIStyle s_ToolIcon;
        private static GUIStyle s_QuestionMark;

        public static GUIStyle TubeLabel => s_TubeLabel ??= CenteredMiniLabel(s_TubeLabelText);

        public static GUIStyle ClothLabel => s_ClothLabel ??= CenteredMiniLabel(s_ClothLabelText);

        public static GUIStyle ToolIcon => s_ToolIcon ??= new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter, fontSize = 17 };

        public static GUIStyle QuestionMark
        {
            get
            {
                if (s_QuestionMark == null)
                {
                    s_QuestionMark = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
                    s_QuestionMark.normal.textColor = Color.white;
                }

                return s_QuestionMark;
            }
        }

        public static Color Glass(TubeKind kind)
        {
            return kind switch
            {
                TubeKind.Reserve => s_ReserveGlass,
                TubeKind.Giver => s_GiverGlass,
                _ => s_TargetGlass
            };
        }

        public static Color Edge(TubeKind kind)
        {
            return kind switch
            {
                TubeKind.Reserve => s_ReserveEdge,
                TubeKind.Giver => s_GiverEdge,
                _ => s_TargetEdge
            };
        }

        private static GUIStyle CenteredMiniLabel(Color text)
        {
            var style = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
            style.normal.textColor = text;
            return style;
        }
    }
}
