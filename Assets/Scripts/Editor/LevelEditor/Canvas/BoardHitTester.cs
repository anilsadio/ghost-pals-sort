using GhostPalsSort.Logic.Model;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // Hit tests on the canvas. Priority: tubes (the later one wins where they overlap), then the Extra spot, then
    // shelves (also later first), else nothing.
    public sealed class BoardHitTester
    {
        private const float k_TubeHitMargin = 3f;
        private const float k_SlotHitRadius = 0.33f;
        private const float k_MarkerHitFactor = 1.5f;

        private readonly IBoardGeometry m_Geometry;

        public BoardHitTester(IBoardGeometry geometry)
        {
            m_Geometry = geometry;
        }

        public BoardHit Test(Vector2 mouse)
        {
            int tubeIndex = FindTube(mouse);
            if (tubeIndex != TubeIds.k_NoTube)
            {
                return BoardHit.OnTube(tubeIndex, FindSlot(tubeIndex, mouse));
            }

            if (HitsExtraSpot(mouse))
            {
                return BoardHit.OnExtraSpot();
            }

            int shelfIndex = FindShelf(mouse);
            return shelfIndex >= 0 ? BoardHit.OnShelf(shelfIndex) : BoardHit.None;
        }

        public int FindTube(Vector2 mouse)
        {
            for (int tubeIndex = m_Geometry.TubeCount - 1; tubeIndex >= 0; tubeIndex--)
            {
                if (EditorDraw.Grow(m_Geometry.TubeRect(tubeIndex), k_TubeHitMargin).Contains(mouse))
                {
                    return tubeIndex;
                }
            }

            return TubeIds.k_NoTube;
        }

        // Only the ghost's body (or the empty slot's disc) counts as a slot; anywhere else inside the tube selects the tube.
        public int FindSlot(int tubeIndex, Vector2 mouse)
        {
            int slotCount = m_Geometry.SlotCount(tubeIndex);
            for (int slot = 0; slot < slotCount; slot++)
            {
                Rect rect = m_Geometry.SlotRect(tubeIndex, slot);
                if (Vector2.Distance(mouse, rect.center) <= rect.width * k_SlotHitRadius)
                {
                    return slot;
                }
            }

            return -1;
        }

        public int FindShelf(Vector2 mouse)
        {
            for (int shelfIndex = m_Geometry.ShelfCount - 1; shelfIndex >= 0; shelfIndex--)
            {
                if (m_Geometry.ShelfRect(shelfIndex).Contains(mouse))
                {
                    return shelfIndex;
                }
            }

            return -1;
        }

        public bool HitsExtraSpot(Vector2 mouse)
        {
            return m_Geometry.ExtraArea.Contains(mouse)
                || Vector2.Distance(m_Geometry.ExtraMarker, mouse) <= LevelEditorStyles.k_ExtraMarkerRadius * k_MarkerHitFactor;
        }
    }
}
