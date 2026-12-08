using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Layout;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The board's parts in canvas space for the level being edited: the level and layout give board rects (through
    // each tube's ITubeShape), the current CanvasTransform maps them to the screen.
    public sealed class CanvasBoardGeometry : IBoardGeometry
    {
        private const float k_GlassSlotWidthFraction = 0.86f;
        private const float k_GlassSlotHeightFraction = 0.98f;
        private const float k_ArchSlotWidthFraction = 0.7f;
        private const float k_ArchSlotHeightFraction = 0.5f;
        private const float k_ArchSlotBottomFraction = 0.12f;

        private readonly LevelEditorState m_State;

        private CanvasTransform m_Transform;

        public CanvasBoardGeometry(LevelEditorState state)
        {
            m_State = state;
        }

        public CanvasTransform Transform => m_Transform;

        public int TubeCount => m_State.TubeCount;

        public int ShelfCount => m_State.ShelfCount;

        public Rect ExtraArea => m_Transform.ToCanvas(
            StandardTubeShape.Instance.BoundsRect(m_State.ExtraSpotProperty.vector2Value, m_State.ExtraTubeCapacity, m_State.LayoutMetrics));

        public Vector2 ExtraMarker => m_Transform.ToCanvas(m_State.ExtraSpotProperty.vector2Value);

        public void Update(CanvasTransform transform)
        {
            m_Transform = transform;
        }

        public static ITubeShape ShapeOf(SerializedTube tube)
        {
            return TubeShapes.For(tube.Kind);
        }

        public Rect TubeRect(int tubeIndex)
        {
            SerializedTube tube = m_State.GetTube(tubeIndex);
            return m_Transform.ToCanvas(ShapeOf(tube).BoundsRect(tube.Position, tube.Capacity, m_State.LayoutMetrics));
        }

        public int SlotCount(int tubeIndex)
        {
            return m_State.GetTube(tubeIndex).Capacity;
        }

        public Rect SlotRect(int tubeIndex, int slot)
        {
            SerializedTube tube = m_State.GetTube(tubeIndex);
            ITubeShape shape = ShapeOf(tube);
            LayoutMetrics metrics = m_State.LayoutMetrics;
            if (shape.Body == TubeBody.Arch)
            {
                return ArchSlotRect(TubeRect(tubeIndex), slot, metrics.SlotHeight * m_Transform.Zoom);
            }

            Vector2 center = m_Transform.ToCanvas(tube.Position + (Vector2)shape.SlotLocalPosition(slot, metrics));
            float size = Mathf.Min(metrics.TubeWidth * k_GlassSlotWidthFraction, metrics.SlotHeight * k_GlassSlotHeightFraction) * m_Transform.Zoom;
            return new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size);
        }

        public Rect ShelfRect(int shelfIndex)
        {
            return m_Transform.ToCanvas(m_State.ShelfBounds(m_State.GetShelf(shelfIndex).vector2Value, m_State.GetShelfWidth(shelfIndex)));
        }

        // Where a giver's Pal stands: slot 0 on the arch's bottom plate (sized from the one-slot arch), each further
        // slot one slot height higher.
        private static Rect ArchSlotRect(Rect arch, int slot, float slotHeight)
        {
            float oneSlotHeight = arch.width * BoardLayout.k_GiverAspect;
            // Stacked slots are one slot height apart: never draw a Pal taller than that, so they do not overlap.
            float size = Mathf.Min(Mathf.Min(arch.width * k_ArchSlotWidthFraction, oneSlotHeight * k_ArchSlotHeightFraction),
                slotHeight * k_GlassSlotHeightFraction);
            float bottom = arch.yMax - oneSlotHeight * k_ArchSlotBottomFraction - slot * slotHeight;
            return new Rect(arch.center.x - size * 0.5f, bottom - size, size, size);
        }
    }
}
