using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Board
{
    // Decorative shelf. The sprite has left/right 9-slice borders and a top-center pivot. A standard shelf is
    // TubeWidth * ratio wide with the 265:125 aspect (Shelfv4); widthScale > 1 stretches only the middle, so the rounded ends
    // keep their size and the height stays that of a standard shelf.
    public sealed class ShelfView : MonoBehaviour, IPoolable
    {
        [SerializeField] private SpriteRenderer m_Sprite;

        public void Place(Vector2 boardPosition, LayoutMetrics metrics, float shelfWidthRatio, float z, float widthScale = 1f)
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

            float standardWidth = BoardLayout.ShelfWidth(metrics, shelfWidthRatio);
            float height = standardWidth * BoardLayout.k_ShelfAspect;
            float width = standardWidth * (widthScale > 0f ? widthScale : 1f);

            // Scale uniformly so a standard shelf matches the sprite's native proportions, then let the sliced size
            // add the extra width in sprite space.
            float uniform = height / spriteSize.y;
            transform.localScale = new Vector3(uniform, uniform, 1f);
            m_Sprite.drawMode = SpriteDrawMode.Sliced;
            m_Sprite.size = new Vector2(width / uniform, spriteSize.y);
        }

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
        }
    }
}
