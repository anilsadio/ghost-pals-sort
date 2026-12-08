using GhostPalsSort.Presentation.Layout;
using UnityEngine;

namespace GhostPalsSort.Presentation.Board
{
    // Decorative shelf. The sprite is 9-sliced horizontally (rounded ends keep their shape) with a top-center pivot.
    // Place scales the transform uniformly so the height is the natural shelf height (natural width * aspect), and
    // widens the sliced size by the width factor (1 = natural width, TubeWidth * ratio).
    public sealed class ShelfView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer m_Sprite;

        public void Place(Vector2 boardPosition, LayoutMetrics metrics, float shelfWidthRatio, float widthFactor, float z)
        {
            transform.localPosition = new Vector3(boardPosition.x, boardPosition.y, z);
            if (m_Sprite == null || m_Sprite.sprite == null)
            {
                return;
            }

            Vector2 spriteSize = m_Sprite.sprite.bounds.size;
            if (spriteSize.x <= 0f || spriteSize.y <= 0f)
            {
                return;
            }

            float naturalWidth = BoardLayout.ShelfWidth(metrics, shelfWidthRatio);
            float height = naturalWidth * BoardLayout.k_ShelfAspect;
            float scale = height / spriteSize.y;
            if (m_Sprite.drawMode != SpriteDrawMode.Sliced)
            {
                m_Sprite.drawMode = SpriteDrawMode.Sliced;
            }

            m_Sprite.size = new Vector2(naturalWidth * BoardLayout.ClampShelfWidth(widthFactor) / scale, spriteSize.y);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
